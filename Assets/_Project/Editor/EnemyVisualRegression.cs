using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class EnemyVisualRegression
{
    const string Session="M163.Run";
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly List<string> report=new List<string>();
    static IEnumerator routine;
    static int failures;static double deadline;static string legacyReport;
    static EnemySpawner spawner;static CombatEffectPool effects;static GoldManager gold;
    static EnemyVisualRegression(){EditorApplication.playModeStateChanged+=State;}
    [MenuItem("Tools/ExpeditionDefenders/Milestone 16.3/Run Visual Regression")]
    static void Run(){Guard();SessionState.SetString(Session,"visual");EditorApplication.isPlaying=true;}
    [MenuItem("Tools/ExpeditionDefenders/Milestone 16.3/Rebuild and Run Visual Regression")]
    static void RebuildRun(){EnemyVisualBuilder.Build();Run();}
    [MenuItem("Tools/ExpeditionDefenders/Milestone 16.3/Run Earlier Management Regression")]
    static void LegacyManagement(){Legacy("management",typeof(TowerManagementRegression));}
    [MenuItem("Tools/ExpeditionDefenders/Milestone 16.3/Run Earlier Combat Regression")]
    static void LegacyCombat(){Legacy("combat",typeof(TowerPolishRegression));}
    static void Guard()
    {if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save GameScene in Edit Mode before running tests.");}
    static void Legacy(string name,Type type)
    {Guard();SessionState.SetString(Session,name);type.GetMethod("Run",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);}
    static void State(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.ExitingPlayMode&&routine!=null){EditorApplication.update-=Tick;Application.logMessageReceived-=Log;routine=null;}
        if(state==PlayModeStateChange.EnteredEditMode&&legacyReport!=null)
        {
            string source=legacyReport=="management"?"Library/Milestone13Regression.txt":"Library/Part12.5Regression.txt";
            if(File.Exists(source))File.Copy(source,"Library/M16.3-Legacy-"+legacyReport+".txt",true);legacyReport=null;
        }
        if(state!=PlayModeStateChange.EnteredPlayMode)return;
        string mode=SessionState.GetString(Session,"");SessionState.SetString(Session,"");if(mode=="")return;
        if(mode!="visual")
        {
            // Reproduce the old tester-driven harness in Play Mode only. Production wave settings stay untouched.
            Object.FindFirstObjectByType<WaveManager>().enabled=false;
            var tester=Object.FindObjectsByType<EnemySpawnTester>(FindObjectsInactive.Include,FindObjectsSortMode.None).First();
            tester.enabled=true;tester.gameObject.SetActive(true);legacyReport=mode;return;
        }
        report.Clear();failures=0;deadline=EditorApplication.timeSinceStartup+180;
        Application.logMessageReceived+=Log;routine=Test();EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try{if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Visual regression timeout");if(routine.MoveNext())return;}
        catch(Exception e){Check(false,"UNEXPECTED "+e);}
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;routine=null;
        report.Add("RESULT: "+failures+" failures");File.WriteAllLines("Library/M16.3-VisualRegression.txt",report);
        Debug.Log("M16.3 visual regression finished: "+failures+" failures.");Time.timeScale=1;EditorApplication.isPlaying=false;
    }
    static void Log(string message,string trace,LogType type)
    {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)Check(false,"RUNTIME "+message+" "+trace);}
    static void Check(bool condition,string text){report.Add((condition?"PASS ":"FAIL ")+text);if(!condition)failures++;}
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,Flags).GetValue(o);
    static void Field(object o,string name,object value)=>o.GetType().GetField(name,Flags).SetValue(o,value);
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Flags).Invoke(o,args);
    static void Auto(object o,string property,object value)=>o.GetType().GetProperty(property).SetValue(o,value);
    static IEnumerable Wait(float seconds,bool real=false)
    {double end=(real?EditorApplication.timeSinceStartup:Time.timeAsDouble)+seconds;while((real?EditorApplication.timeSinceStartup:Time.timeAsDouble)<end)yield return null;}
    static EnemyData Data(string kind)=>AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Project/ScriptableObjects/Enemies/ED_"+kind+".asset");
    static EnemyMovement Spawn(string kind,int wave=1)
    {var enemy=spawner.SpawnEnemy(Data(kind),EnemyDifficulty.Calculate(Data(kind),wave));enemy.enabled=true;return enemy;}
    static void ClearEnemies(){foreach(var h in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))h.TakeDamage(100000);}
    static void Capture(string name,Vector3 focus,float size,bool useGameplayCamera=false)
    {
        var go=new GameObject("Temporary enemy review camera",typeof(Camera));var camera=go.GetComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=false;
        if(useGameplayCamera)camera.transform.SetPositionAndRotation(Camera.main.transform.position,Camera.main.transform.rotation);
        else{camera.transform.position=focus+new Vector3(7,8,13);camera.transform.LookAt(focus);}
        camera.orthographic=true;camera.orthographicSize=size;var rt=new RenderTexture(1600,1000,24);var old=RenderTexture.active;
        camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();
        File.WriteAllBytes("Library/M16.3-"+name+".png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=old;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(image);Object.DestroyImmediate(go);
    }
    static IEnumerator Test()
    {
        foreach(var x in Wait(.15f))yield return x;
        spawner=Object.FindFirstObjectByType<EnemySpawner>();effects=Object.FindFirstObjectByType<CombatEffectPool>();gold=Object.FindFirstObjectByType<GoldManager>();
        var wave=Object.FindFirstObjectByType<WaveManager>();wave.enabled=false;
        foreach(var tester in Object.FindObjectsByType<EnemySpawnTester>(FindObjectsInactive.Include,FindObjectsSortMode.None)){tester.StopAllCoroutines();tester.enabled=false;}
        foreach(var tower in Object.FindObjectsByType<TowerAttack>(FindObjectsSortMode.None))tower.enabled=false;
        ClearEnemies();
        string[] kinds={"Goblin","Wolf","Golem","Shaman"};float[] hp={100,60,300,150};float[] speed={4,6,2,3};int[] reward={10,8,15,12};int[] first={1,3,6,9};int[] weight={60,30,20,15};
        var snapshots=kinds.ToDictionary(k=>Data(k),k=>EditorJsonUtility.ToJson(Data(k)));
        var roster=Field<EnemyRoster>(wave,"enemyRoster");
        foreach(int number in new[]{1,3,6,9,20})
        {
            var random=new System.Random(12345);var second=new System.Random(12345);bool deterministic=true,eligible=true;
            for(int n=0;n<500;n++){var a=roster.SelectEnemy(number,random);deterministic&=a==roster.SelectEnemy(number,second);eligible&=a.FirstWave<=number;}
            Check(deterministic&&eligible,"Seed12345 weighted roster remains deterministic and eligible at wave"+number);
        }
        int expectedPrewarm = Mathf.Min(Field<PooledCombatEffect[]>(effects,"prewarmEffects").Where(p=>p!=null).Sum(p=>Mathf.Max(Field<int>(effects,"prewarmPerEffect"),p.MinimumPrewarm)),Field<int>(effects,"maxInstances"));
        Check(effects.TotalCount==expectedPrewarm,"All configured effect families honor per-prefab minimum prewarm within unchanged cap64");
        var lineup=new List<EnemyMovement>();
        for(int i=0;i<4;i++)
        {
            var data=Data(kinds[i]);Check(data.BaseMaxHealth==hp[i]&&data.BaseMoveSpeed==speed[i]&&data.KillReward==reward[i]&&data.FirstWave==first[i]&&data.SpawnWeight==weight[i],kinds[i]+" exact base stats, reward, availability and weight preserved");
            var e=Spawn(kinds[i]);e.enabled=false;e.transform.position=new Vector3((i-1.5f)*2.3f,0,-7);e.transform.rotation=Quaternion.identity;
            e.GetComponent<EnemyVisualAnimator>().enabled=false;e.GetComponent<EnemyVisualAnimator>().enabled=true;lineup.Add(e);
            var model=e.transform.Find("Visual/Model");var renderer=model.GetComponentsInChildren<MeshRenderer>();var bounds=new Bounds(e.transform.position,Vector3.zero);foreach(var r in renderer)bounds.Encapsulate(r.bounds);
            Check(renderer.Length<=10&&renderer.Select(r=>r.sharedMaterial).Distinct().Count()==1,kinds[i]+" model shares one palette material and at most10 animated renderers");
            int triangles=model.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3);
            report.Add(kinds[i]+" model: "+triangles+" triangles, "+renderer.Length+" renderers; bounds="+bounds.size);
            Check(e.transform.localScale==Vector3.one&&model!=null&&bounds.size.y>1.2f&&bounds.size.y<3.2f,kinds[i]+" model uses unit gameplay root and readable visual dimensions");
            Check(bounds.min.y>=-.03f&&bounds.min.y<.08f,kinds[i]+" feet align to terrain");
            var coll=e.GetComponent<CapsuleCollider>();Check(coll.enabled&&coll.isTrigger&&e.gameObject.layer==LayerMask.NameToLayer("Enemy"),kinds[i]+" Enemy-layer trigger remains targetable and nonphysical");
            Check(renderer.All(r=>r.sharedMaterial.shader.isSupported&&r.sharedMaterial.shader.name.StartsWith("Universal Render Pipeline/")),kinds[i]+" supported URP model materials");
            Check(model.GetComponentsInChildren<Collider>().Length==0&&e.GetComponentsInChildren<Animator>().All(a=>!a.applyRootMotion),kinds[i]+" visual hierarchy has no blocking colliders or root motion");
            Check(e.transform.Find("Visual").Cast<Transform>().Count(t=>t.name=="Model")==1,kinds[i]+" repeated generation leaves exactly one owned model hierarchy");
        }
        Capture("EnemyLineup",new Vector3(0,1,-7),4.7f);
        for(int i=0;i<4;i++)Capture(kinds[i],lineup[i].transform.position+Vector3.up,2.25f);
        Capture("NormalGameplayCamera",Vector3.zero,Camera.main.orthographicSize,true);
        // Actual Game view capture with a temporary inspection pose; Play Mode exit restores saved camera state.
        var cameraScripts=Camera.main.GetComponentsInParent<MonoBehaviour>().Where(c=>c.GetType().Assembly.GetName().Name=="Assembly-CSharp"&&c.GetType().Name.Contains("Camera")).ToArray();foreach(var c in cameraScripts)c.enabled=false;
        var cameraPosition=Camera.main.transform.position;var cameraRotation=Camera.main.transform.rotation;float cameraZoom=Camera.main.orthographicSize;
        Camera.main.transform.position=new Vector3(7,9,7);Camera.main.transform.LookAt(new Vector3(0,.8f,-7));Camera.main.orthographicSize=5.5f;
        ScreenCapture.CaptureScreenshot("Library/M16.3-GameView.png");foreach(var x in Wait(.12f))yield return x;
        Camera.main.transform.SetPositionAndRotation(cameraPosition,cameraRotation);Camera.main.orthographicSize=cameraZoom;foreach(var c in cameraScripts)c.enabled=true;
        ClearEnemies();foreach(var x in Wait(1.2f))yield return x;
        for(int i=0;i<4;i++)
        {
            var e=Spawn(kinds[i]);var h=e.GetComponent<EnemyHealth>();var anim=e.GetComponent<EnemyVisualAnimator>();var feedback=e.GetComponent<EnemyVisualFeedback>();
            int id=e.GetInstanceID();uint life=h.LifeVersion;float progress=e.PathProgress;Vector3 pos=e.transform.position;
            foreach(var x in Wait(.14f))yield return x;
            Check(e.PathProgress>progress&&Vector3.Distance(e.transform.position,pos)>.05f&&Field<float>(anim,"phase")>0,kinds[i]+" actual path movement advances locomotion phase");
            var legBones=Field<Transform[]>(anim,"legs");Check(legBones.Length==(kinds[i]=="Wolf"?4:2)&&legBones.Any(t=>Quaternion.Angle(t.localRotation,Quaternion.identity)>1),kinds[i]+" appropriate animated limb count and movement");
            var statuses=e.GetComponent<EnemyStatusEffects>();statuses.ApplySlow(.4f,2);
            Check(Mathf.Approximately(e.EffectiveMoveSpeed,speed[i]*.6f),kinds[i]+" Frost slow preserves40% strength");
            float phase=Field<float>(anim,"phase");pos=e.transform.position;foreach(var x in Wait(.08f))yield return x;
            float traveled=Vector3.Distance(pos,e.transform.position);float change=Mathf.Repeat(Field<float>(anim,"phase")-phase+Mathf.PI*2,Mathf.PI*2);
            Check(Mathf.Abs(change-traveled*2*Mathf.PI/Field<float>(anim,"strideLength"))<.04f,kinds[i]+" animation follows slowed displacement without double scaling");
            var renderers=e.transform.Find("Visual/Model").GetComponentsInChildren<MeshRenderer>();var shared=renderers.Select(r=>r.sharedMaterial).ToArray();
            h.TakeDamage(1);foreach(var x in Wait(.025f))yield return x;
            Check(Field<float>(feedback,"flash")>0&&renderers.Any(r=>r.HasPropertyBlock())&&renderers.Select(r=>r.sharedMaterial).SequenceEqual(shared),kinds[i]+" hit flash uses property blocks without new materials");
            phase=Field<float>(anim,"phase");float flash=Field<float>(feedback,"flash");pos=e.transform.position;Time.timeScale=0;
            foreach(var x in Wait(.15f,true))yield return x;
            Check(pos==e.transform.position&&phase==Field<float>(anim,"phase")&&flash==Field<float>(feedback,"flash")&&statuses.IsSlowed,kinds[i]+" pause freezes movement, locomotion, hit feedback and slow time");
            Time.timeScale=1;foreach(var x in Wait(.18f))yield return x;
            Check(!renderers.Any(r=>r.HasPropertyBlock())&&e.transform.Find("Visual/Model").localScale==Vector3.one,kinds[i]+" completed flash restores default material state and scale");
            Time.timeScale=2;pos=e.transform.position;phase=Field<float>(anim,"phase");foreach(var x in Wait(.08f))yield return x;
            traveled=Vector3.Distance(pos,e.transform.position);change=Mathf.Repeat(Field<float>(anim,"phase")-phase+Mathf.PI*2,Mathf.PI*2);
            Check(Mathf.Abs(change-traveled*2*Mathf.PI/Field<float>(anim,"strideLength"))<.05f,kinds[i]+" 2x time still synchronizes animation to movement");Time.timeScale=1;
            int before=gold.CurrentGold;int active=effects.ActiveCount;h.TakeDamage(100000);
            Check(!e.gameObject.activeSelf&&gold.CurrentGold==before+reward[i],kinds[i]+" death immediately pools enemy and grants exactly"+reward[i]);
            Check(effects.ActiveCount==active+1,kinds[i]+" independent death effect survives enemy deactivation");
            Check(Field<float>(anim,"phase")==0&&Field<float>(feedback,"flash")==0&&!renderers.Any(r=>r.HasPropertyBlock())&&!statuses.IsSlowed,kinds[i]+" inactive pooled state resets pose, flash, materials and status effects");
            var reused=Spawn(kinds[i]);Check(reused.GetInstanceID()==id&&reused.GetComponent<EnemyHealth>().LifeVersion!=life&&reused.GetComponent<EnemyHealth>().CurrentHealth==hp[i],kinds[i]+" returns to original prefab pool with a fresh life and full HP");
            Check(Field<float>(reused.GetComponent<EnemyVisualAnimator>(),"phase")==0&&!reused.GetComponent<EnemyStatusEffects>().IsSlowed,kinds[i]+" fresh activation restarts locomotion and clears Frost indicator");
            var staffParticles=reused.transform.Find("Visual/Model").GetComponentsInChildren<ParticleSystem>();
            Check(staffParticles.All(p=>p.main.useUnscaledTime==false&&p.main.maxParticles<=6),kinds[i]+" decorative particles are bounded and use scaled time");
            reused.GetComponent<EnemyHealth>().TakeDamage(100000);foreach(var x in Wait(1.2f))yield return x;
            Check(effects.ActiveCount==0,kinds[i]+" death effects return to their own pool after completion");
            var scaled=Spawn(kinds[i],20);var stats=EnemyDifficulty.Calculate(Data(kinds[i]),20);
            Check(scaled.GetComponent<EnemyHealth>().MaxHealth==stats.MaxHealth&&Mathf.Approximately(scaled.BaseMoveSpeed,speed[i]*1.285f)&&stats.KillReward==reward[i],kinds[i]+" wave20 difficulty scaling remains unchanged");scaled.GetComponent<EnemyHealth>().TakeDamage(100000);
        }
        foreach(var x in Wait(1.2f))yield return x;
        var escape=Spawn("Wolf");var path=Field<WaypointPath>(escape,"path");var end=path.GetWaypoint(path.Count-1);var previous=path.GetWaypoint(path.Count-2);
        escape.transform.position=Vector3.MoveTowards(end,previous,.05f);Field(escape,"waypointIndex",path.Count-1);Field(escape,"distanceTravelled",path.TotalLength-.05f);
        int escapeGold=gold.CurrentGold;float castleHP=Object.FindFirstObjectByType<CastleHealth>().CurrentHealth;
        foreach(var x in Wait(.12f))yield return x;
        Check(!escape.gameObject.activeSelf&&escape.HasReachedEnd&&Object.FindFirstObjectByType<CastleHealth>().CurrentHealth==castleHP-1&&gold.CurrentGold==escapeGold,"Castle arrival pools enemy, damages castle once and grants no kill gold");
        Check(effects.ActiveCount==0,"Escaping enemies do not play death effects");
        // Recycled target protection and visual target heights for every prefab.
        var projectiles=Object.FindFirstObjectByType<ProjectilePool>();var arrow=AssetDatabase.LoadAssetAtPath<TowerProjectile>("Assets/_Project/Prefabs/Projectiles/Projectile_Arrow.prefab");
        foreach(string kind in kinds)
        {
            var e=Spawn(kind);e.enabled=false;e.transform.position=new Vector3(0,0,-7);var h=e.GetComponent<EnemyHealth>();int hits=0;Vector3 impact=Vector3.zero;
            projectiles.TryLaunch(arrow,h,new Vector3(0,2,-10),1,18,(target,p,d)=>{hits++;impact=p;});foreach(var x in Wait(.3f))yield return x;
            Check(hits==1&&Vector3.Distance(impact,e.GetComponent<EnemyVisualFeedback>().ImpactPosition)<.001f,kind+" projectile contacts configured visual impact point");
            projectiles.TryLaunch(arrow,h,new Vector3(-15,2,-7),1,10,(target,p,d)=>hits++);h.TakeDamage(100000);var reused=Spawn(kind);foreach(var x in Wait(.08f))yield return x;
            Check(hits==1&&reused.GetComponent<EnemyHealth>().CurrentHealth==Data(kind).BaseMaxHealth,kind+" stale arrow cannot damage recycled target");reused.GetComponent<EnemyHealth>().TakeDamage(100000);
        }
        foreach(var x in Wait(1.2f))yield return x;
        // Controlled runtime-only short waves exercise the existing Start Wave button and automatic build lifecycle.
        var originalWaveData=Field<ExpeditionWaveData>(wave,"waveData");var shortData=Object.Instantiate(originalWaveData);
        Field(shortData,"waves",new[]{new WaveDefinition(2,.12f,30),new WaveDefinition(2,.12f,40),new WaveDefinition(1,.1f,50)});
        Field(wave,"waveData",shortData);Field(wave,"buildPhaseDuration",1.2f);Auto(wave,"BuildTimeRemaining",1.2f);wave.enabled=true;
        var hud=Object.FindFirstObjectByType<WaveHUD>();var start=Field<Button>(hud,"startWaveButton");foreach(var x in Wait(.05f))yield return x;
        Check(start.gameObject.activeSelf&&start.interactable&&wave.CanStartWave,"Start Wave button remains available during build phase");
        var rect=start.GetComponent<RectTransform>();var pixel=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=pixel,buttons=1});foreach(var x in Wait(.04f))yield return x;InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=pixel});
        foreach(var x in Wait(.2f))yield return x;
        Check(wave.CurrentWaveNumber==1&&wave.SpawnedThisWave==2&&wave.CurrentState==WaveState.Clearing,"Actual Start Wave click spawns weighted enemies and enters Clearing");
        int waveGold=gold.CurrentGold;ClearEnemies();foreach(var x in Wait(.08f))yield return x;
        Check(wave.CompletedWaveCount==1&&wave.IsBuildPhase&&gold.CurrentGold==waveGold+50,"Two Goblin kills plus wave reward grant50 and wave completes without waiting for death VFX");
        Check(effects.ActiveCount>0&&start.gameObject.activeSelf,"Build phase and Start button return while death particles finish independently");
        float countdown=wave.BuildTimeRemaining;Time.timeScale=0;foreach(var x in Wait(.15f,true))yield return x;
        Check(countdown==wave.BuildTimeRemaining&&!start.interactable,"Pause freezes build countdown and disables Start Wave");Time.timeScale=1;
        foreach(var x in Wait(1.4f))yield return x;
        Check(wave.CurrentWaveNumber==2&&wave.IsWaveActive,"Build countdown automatically starts the next wave");
        Object.FindFirstObjectByType<CastleHealth>().TakeDamage(100000);foreach(var x in Wait(.15f,true))yield return x;
        Check(wave.CurrentState==WaveState.Stopped&&Time.timeScale==0&&!wave.StartNextWave()&&spawner.SpawnEnemy()==null,"Defeat stops wave lifecycle, spawning and scaled visuals");
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"No missing scripts in spawned models, VFX or scene");
        foreach(var pair in snapshots)Check(EditorJsonUtility.ToJson(pair.Key)==pair.Value,"Unmodified shared EnemyData: "+pair.Key.EnemyName);
        report.Add("All short wave data, funds and model/camera inspection poses were runtime-only; saved wave assets and build duration were not changed.");
    }
}
