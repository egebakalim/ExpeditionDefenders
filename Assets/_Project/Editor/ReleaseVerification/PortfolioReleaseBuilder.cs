using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PortfolioReleaseBuilder
{
    const string Root = "Library/M31";
    static void Guard()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty || string.IsNullOrEmpty(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path))
            throw new Exception("Save the current scene in Edit Mode before release preparation.");
        Directory.CreateDirectory(Root);
    }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 31/Configure Release")]
    public static void Configure()
    {
        foreach(var item in Resources.FindObjectsOfTypeAll<ExpeditionEmblem>().Where(e=>e.gameObject.name=="Temporary icon vector").ToArray()) UnityEngine.Object.DestroyImmediate(item.gameObject);
        Guard(); var preferences=CaptureAudio();
        for(int i=0;i<preferences.keys.Length;i++){SessionState.SetBool("M31.Had."+preferences.keys[i],preferences.existed[i]);SessionState.SetFloat("M31.Value."+preferences.keys[i],preferences.values[i]);}
        ReleaseProductionAudit.RunWithBaseline("M31"); GameAudioAudit.RunWithBaseline("M31");
        PlayerSettings.productName = "Expedition Defenders"; PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true; PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        EditorUserBuildSettings.development = false; EditorUserBuildSettings.allowDebugging = false;
        EditorUserBuildSettings.buildWithDeepProfilingSupport = false;
        MakeIcon(); AssetDatabase.SaveAssets();
        File.WriteAllText(Root + "/configuration.json", JsonUtility.ToJson(new Configuration {
            unity = Application.unityVersion, company = PlayerSettings.companyName, product = PlayerSettings.productName,
            identifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone), version = PlayerSettings.bundleVersion,
            windowsModule = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64),
            macModule = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX), backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone).ToString(),
            width = PlayerSettings.defaultScreenWidth, height = PlayerSettings.defaultScreenHeight, resizable = PlayerSettings.resizableWindow,
            fullscreen = PlayerSettings.fullScreenMode.ToString(), scenes = EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray()
        }, true));
    }
    [Serializable] class Configuration { public string unity, company, product, identifier, version, backend, fullscreen; public bool windowsModule, macModule, resizable; public int width, height; public string[] scenes; }
    static string Universal()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEditor.OSXStandalone.UserBuildSettings")).FirstOrDefault(t=>t!=null);
        if(type==null) throw new Exception("Installed macOS build settings API unavailable.");
        var property = type.GetProperty("architecture", BindingFlags.Public|BindingFlags.Static);
        var values = Enum.GetNames(property.PropertyType);
        string name = values.FirstOrDefault(v=>v.IndexOf("Universal",StringComparison.OrdinalIgnoreCase)>=0 || v.IndexOf("x64ARM64",StringComparison.OrdinalIgnoreCase)>=0 || v.IndexOf("Intel64AndARM64",StringComparison.OrdinalIgnoreCase)>=0);
        if(name==null) throw new Exception("Cannot identify Universal architecture: " + string.Join(",",values));
        property.SetValue(null,Enum.Parse(property.PropertyType,name)); return name;
    }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 31/Build macOS Release")]
    public static void BuildRelease() => Build(false);
    [MenuItem("Tools/ExpeditionDefenders/Milestone 31/Build Isolated macOS Verification")]
    public static void BuildVerification() => Build(true);
    [MenuItem("Tools/ExpeditionDefenders/Milestone 31/Build Clean Capture Player")]
    public static void BuildCapture() => Build(true,true);
    public static void ConfigureBatch()
    {EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");Configure();}
    public static void BuildReleaseBatch()
    {EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");BuildRelease();}
    public static void BuildCaptureBatch()
    {EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");if(File.Exists(Root+"/original-audio.json"))RestoreOriginalAudio();BuildCapture();}
    static void Build(bool verification,bool capture=false)
    {
        Guard(); var audio=CaptureAudio(); MakeIcon(); AssetDatabase.SaveAssets(); string architecture = Universal();
        string product = PlayerSettings.productName, identifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone);
        var scenes = EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        string restore = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        const string fixtures = "Assets/_Project/Testing/ReleaseFixtures";
        string path = capture ? "Builds/Capture/ExpeditionDefenders-Capture.app" : verification ? "Builds/Verification/ExpeditionDefenders-Verification.app" : "Builds/macOS/ExpeditionDefenders.app";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        try
        {
            if(verification)
            {
                PlayerSettings.productName = "Expedition Defenders Verification"; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,identifier+".verification");
                Directory.CreateDirectory(fixtures); AssetDatabase.Refresh();
                string[] names={"GameScene","GameSceneCanyon","GameSceneFrozen"},themes={"EmeraldForest","ScorchedCanyon","FrozenHighlands"};
                var list=new System.Collections.Generic.List<string>{"Assets/_Project/Scenes/MainMenu.unity"};
                for(int i=0;i<3;i++)
                {
                    var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity"); var map=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<ExpeditionMapGenerator>());
                    map.FindProperty("useFixedSeed").boolValue=true;map.FindProperty("fixedSeed").intValue=i==0?12345:i==1?54321:28329;
                    map.FindProperty("forcedTheme").objectReferenceValue=AssetDatabase.LoadAssetAtPath<EnvironmentTheme>("Assets/_Project/ScriptableObjects/EnvironmentThemes/ET_"+themes[i]+".asset");map.ApplyModifiedPropertiesWithoutUndo();
                    string copy=fixtures+"/"+names[i]+".unity";EditorSceneManager.SaveScene(scene,copy,true);list.Add(copy);
                }
                EditorSceneManager.OpenScene(restore);scenes=list.ToArray();
            }
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = path, target = BuildTarget.StandaloneOSX,
                options = verification && !capture ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = verification ? new[]{"EXPEDITION_STANDALONE_VERIFY"} : Array.Empty<string>() });
            if(report==null) throw new Exception("Unity returned no build report; inspect Console build errors.");
            File.WriteAllText(Root + (capture ? "/capture-build.json" : verification ? "/verification-build.json" : "/mac-release-build.json"),JsonUtility.ToJson(new Result {
                result = report.summary.result.ToString(), errors = report.summary.totalErrors, warnings = report.summary.totalWarnings,
                bytes = report.summary.totalSize, seconds = report.summary.totalTime.TotalSeconds, architecture = architecture,
                backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone).ToString(), development = verification && !capture,
                path = Path.GetFullPath(path), unity = Application.unityVersion,
                messages = report.steps.SelectMany(s=>s.messages).Where(m=>m.type==LogType.Error || m.type==LogType.Exception || m.type==LogType.Warning).Select(m=>m.content).ToArray()
            },true));
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Build failed; see build report.");
        }
        finally { if(verification){EditorSceneManager.OpenScene(restore);AssetDatabase.DeleteAsset(fixtures);} PlayerSettings.productName = product; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,identifier); AssetDatabase.SaveAssets(); RestoreAudio(audio); }
    }
    [Serializable] class Result { public string result, architecture, backend, path, unity; public int errors, warnings; public ulong bytes; public double seconds; public bool development; public string[] messages; }
    static void MakeIcon()
    {
        // Reuse the project's original vector UI geometry, rasterized only for OS icon export.
        const string path = "Assets/_Project/Art/UI/ApplicationIcon.png"; const int size=1024;
        var go = EditorUtility.CreateGameObjectWithHideFlags("Temporary icon vector",HideFlags.HideAndDontSave,typeof(RectTransform),typeof(CanvasRenderer),typeof(ExpeditionEmblem));
        var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(size*.85f,size*.85f);
        var graphic=go.GetComponent<ExpeditionEmblem>(); var vh=new VertexHelper();
        typeof(ExpeditionEmblem).GetMethod("OnPopulateMesh",BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly).Invoke(graphic,new object[]{vh});
        var mesh=new Mesh(); vh.FillMesh(mesh); var vertices=mesh.vertices; var colors=mesh.colors32; var triangles=mesh.triangles;
        var pixels=Enumerable.Repeat(new Color32(13,35,32,255),size*size).ToArray();
        for(int t=0;t<triangles.Length;t+=3)
        {
            Vector2 a=vertices[triangles[t]], b=vertices[triangles[t+1]], c=vertices[triangles[t+2]]; a+=Vector2.one*size/2;b+=Vector2.one*size/2;c+=Vector2.one*size/2;
            int minX=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x,b.x,c.x)),0,size-1),maxX=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x,b.x,c.x)),0,size-1);
            int minY=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y,b.y,c.y)),0,size-1),maxY=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y,b.y,c.y)),0,size-1);
            for(int y=minY;y<=maxY;y++) for(int x=minX;x<=maxX;x++)
            { Vector2 p=new Vector2(x+.5f,y+.5f); float d1=Cross(p,a,b),d2=Cross(p,b,c),d3=Cross(p,c,a); if(!((d1<0||d2<0||d3<0)&&(d1>0||d2>0||d3>0))) pixels[y*size+x]=colors[triangles[t]]; }
        }
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false); texture.SetPixels32(pixels);texture.Apply(); File.WriteAllBytes(path,texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(mesh);UnityEngine.Object.DestroyImmediate(go);vh.Dispose();
        AssetDatabase.ImportAsset(path); var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        foreach(var target in new[]{NamedBuildTarget.Unknown,NamedBuildTarget.Standalone}) PlayerSettings.SetIcons(target,Enumerable.Repeat(icon,PlayerSettings.GetIconSizes(target,IconKind.Any).Length).ToArray(),IconKind.Any);
    }
    static readonly string[] AudioKeys={"Audio.Master","Audio.Music","Audio.SFX","Audio.UI"};
    [Serializable] class AudioBackup { public string[] keys; public bool[] existed; public float[] values; }
    static AudioBackup CaptureAudio()=>new AudioBackup{keys=AudioKeys,existed=AudioKeys.Select(PlayerPrefs.HasKey).ToArray(),values=AudioKeys.Select(k=>PlayerPrefs.GetFloat(k)).ToArray()};
    static void RestoreAudio(AudioBackup audio)
    {for(int i=0;i<audio.keys.Length;i++){if(audio.existed[i])PlayerPrefs.SetFloat(audio.keys[i],audio.values[i]);else PlayerPrefs.DeleteKey(audio.keys[i]);}PlayerPrefs.Save();}
    public static void RestoreOriginalAudio()
    {Guard();RestoreAudio(JsonUtility.FromJson<AudioBackup>(File.ReadAllText(Root+"/original-audio.json")));File.WriteAllText(Root+"/audio-restored.txt","Original M31 audio key existence/values restored through Editor PlayerPrefs API.");}
    static float Cross(Vector2 p,Vector2 a,Vector2 b)=>(p.x-b.x)*(a.y-b.y)-(a.x-b.x)*(p.y-b.y);
}
