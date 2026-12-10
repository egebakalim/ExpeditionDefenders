using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Opt-in Editor fixtures only. Never included or invoked in a normal player.
[InitializeOnLoad]
public static class ReleaseVerification
{
    public const string DirectoryPath = "Library/M29-30", Active = "M2930.Active", Isolated = "ExpeditionDefenders.IsolatedSaveDirectory";
    public const string FixtureRoot = "Assets/_Project/Editor/ReleaseVerification/Fixtures";
    public static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly string[] AudioKeys = { "Audio.Master", "Audio.Music", "Audio.SFX", "Audio.UI" };
    static double loadingSince;
    static bool waiting, viewportPrepared;
    static EditorWindow view;
    static ReleaseProbe probe;
    static ReleaseVerification() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestones 29-30/1 Measure Baseline")]
    public static void Baseline() => Begin("baseline");
    [MenuItem("Tools/ExpeditionDefenders/Milestones 29-30/2 Run Legal Expedition Strategies")]
    public static void Balance() => Begin("balance");
    [MenuItem("Tools/ExpeditionDefenders/Milestones 29-30/3 Measure Optimized")]
    public static void Optimized() => Begin("optimized");
    static void Begin(string mode)
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || (scene.name != "MainMenu" && scene.name != "GameScene")) throw new Exception("Open saved MainMenu/GameScene in Edit Mode first.");
        Directory.CreateDirectory(DirectoryPath); SessionState.SetString("M2930.Restore", scene.path);
        SessionState.SetString("M2930.BuildList", JsonUtility.ToJson(new BuildList { paths = EditorBuildSettings.scenes.Select(s => s.path).ToArray(), enabled = EditorBuildSettings.scenes.Select(s => s.enabled).ToArray() }));
        foreach (string key in AudioKeys) { SessionState.SetBool("M2930.Had." + key, PlayerPrefs.HasKey(key)); SessionState.SetFloat("M2930.Value." + key, PlayerPrefs.GetFloat(key)); }
        string root = Path.GetFullPath(DirectoryPath + "/Isolated-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        var save = ProgressionSaveData.CreateDefault(); save.unlockedTowerIds.AddRange(new[] { "arcane", "war_banner", "storm" }); File.WriteAllText(Path.Combine(root, "progression.editor.json"), JsonUtility.ToJson(save, true));
        SessionState.SetString(Isolated, root); SessionState.SetString("M2930.Mode", mode); SessionState.SetInt("M2930.Phase", 0);
        BuildFixtures(); EditorSceneManager.OpenScene(FixturePath(0));
        SessionState.SetBool(Active, true); SessionState.SetBool("M2930.Abort", false);
        File.WriteAllText(DirectoryPath + "/" + mode + "-log.txt", mode + " actual rendered macOS Editor Play Mode\n");
        EditorApplication.isPlaying = true;
    }
    [Serializable] class BuildList { public string[] paths; public bool[] enabled; }
    static void BuildFixtures()
    {
        Directory.CreateDirectory(FixtureRoot); AssetDatabase.Refresh();
        string[] themes = { "EmeraldForest", "ScorchedCanyon", "FrozenHighlands" };
        for (int i = 0; i < 3; i++)
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity"); var map = Find<ExpeditionMapGenerator>();
            Field(map, "useFixedSeed", true); Field(map, "fixedSeed", i == 1 ? 54321 : i == 2 ? 28329 : 12345);
            Field(map, "forcedTheme", AssetDatabase.LoadAssetAtPath<EnvironmentTheme>("Assets/_Project/ScriptableObjects/EnvironmentThemes/ET_" + themes[i] + ".asset"));
            EditorSceneManager.SaveScene(scene, FixturePath(i), true);
        }
        var list = EditorBuildSettings.scenes.ToList(); for (int i = 0; i < 3; i++) list.Add(new EditorBuildSettingsScene(FixturePath(i), true)); EditorBuildSettings.scenes = list.ToArray();
    }
    public static string FixturePath(int i) => FixtureRoot + "/Benchmark" + i + ".unity";
    public static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();
    public static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Flags).GetValue(o);
    public static void Field(object o, string name, object value) => o.GetType().GetField(name, Flags).SetValue(o, value);
    public static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Flags).Invoke(o, args);
    static void State(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            ExpeditionRegressionInputScope.Begin(); view = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
            view.Focus(); Application.logMessageReceived += Log; SceneManager.sceneLoaded += Loaded; EditorApplication.update += Tick; QueueProbe();
        }
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            Application.logMessageReceived -= Log; SceneManager.sceneLoaded -= Loaded; EditorApplication.update -= Tick; ExpeditionRegressionInputScope.End();
            if (probe != null) probe.Dispose(); probe = null;
        }
        if (state != PlayModeStateChange.EnteredEditMode) return;
        Resolution(false); SessionState.SetBool(Active, false); SessionState.EraseString(Isolated);
        foreach (string key in AudioKeys) { if (SessionState.GetBool("M2930.Had." + key, false)) PlayerPrefs.SetFloat(key, SessionState.GetFloat("M2930.Value." + key, 0)); else PlayerPrefs.DeleteKey(key); } PlayerPrefs.Save();
        var list = JsonUtility.FromJson<BuildList>(SessionState.GetString("M2930.BuildList", "")); EditorBuildSettings.scenes = list.paths.Select((p, i) => new EditorBuildSettingsScene(p, list.enabled[i])).ToArray();
        EditorSceneManager.OpenScene(SessionState.GetString("M2930.Restore", "Assets/_Project/Scenes/MainMenu.unity")); AssetDatabase.DeleteAsset(FixtureRoot);
        Debug.Log("M29-30 " + Mode + " finished. Production scene/build list/preferences/save routing restored; see Library/M29-30.");
    }
    static void Loaded(Scene scene, LoadSceneMode mode) { if (scene.name.StartsWith("Benchmark")) QueueProbe(); }
    static void QueueProbe() { waiting = true; viewportPrepared = false; loadingSince = EditorApplication.timeSinceStartup; }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate(); if (view != null) view.Repaint();
        if (SessionState.GetBool("M2930.Abort", false)) { EditorApplication.isPlaying = false; return; }
        if (waiting && EditorApplication.timeSinceStartup - loadingSince > .25)
        {
            if (!viewportPrepared) { Resolution(true); viewportPrepared = true; loadingSince = EditorApplication.timeSinceStartup; return; }
            if (Camera.main == null || Camera.main.pixelWidth != 1920 || Camera.main.pixelHeight != 1080)
            {
                if (EditorApplication.timeSinceStartup - loadingSince > 10) { File.AppendAllText(DirectoryPath + "/" + Mode + "-log.txt", "FAIL actual camera render size is not1920x1080\n"); SessionState.SetBool("M2930.Abort", true); }
                return;
            }
            waiting = false; probe = new ReleaseProbe(); probe.Initialize(Mode, SessionState.GetInt("M2930.Phase", 0));
        }
        probe?.Tick();
    }
    static void Log(string message, string trace, LogType type)
    {
        if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
        File.AppendAllText(DirectoryPath + "/" + Mode + "-log.txt", "FAIL RUNTIME " + message + " " + trace + "\n"); SessionState.SetBool("M2930.Abort", true);
    }
    public static string Mode => SessionState.GetString("M2930.Mode", "baseline");
    public static void Next()
    {
        probe?.Dispose(); probe = null;
        int next = SessionState.GetInt("M2930.Phase", 0) + 1; SessionState.SetInt("M2930.Phase", next);
        if (next >= (Mode == "balance" ? 4 : 9)) { EditorApplication.isPlaying = false; return; }
        SceneManager.LoadScene(FixturePath(Mode == "balance" ? next == 2 ? 1 : next == 3 ? 2 : 0 : 0));
    }
    static object Group()
    { var a = typeof(Editor).Assembly; var t = a.GetType("UnityEditor.GameViewSizes"); var sizes = typeof(ScriptableSingleton<>).MakeGenericType(t).GetProperty("instance").GetValue(null); return t.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(a.GetType("UnityEditor.GameViewSizeGroupType"), "Standalone") }); }
    static void Resolution(bool set)
    {
        var a = typeof(Editor).Assembly; var type = a.GetType("UnityEditor.GameView"); var property = type.GetProperty("selectedSizeIndex"); var window = EditorWindow.GetWindow(type); var group = Group();
        if (set)
        {
            if (SessionState.GetBool("M2930.ViewSaved", false)) { property.SetValue(window, SessionState.GetInt("M2930.TestViewIndex", 0)); return; }
            SessionState.SetBool("M2930.ViewSaved", true); SessionState.SetInt("M2930.ViewIndex", (int)property.GetValue(window));
            var size = Activator.CreateInstance(a.GetType("UnityEditor.GameViewSize"), new[] { Enum.Parse(a.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), (object)1920, 1080, "M2930 temporary1920" }); group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1; SessionState.SetInt("M2930.TestViewIndex", index); property.SetValue(window, index);
        }
        else
        {
            if (!SessionState.GetBool("M2930.ViewSaved", false)) return;
            property.SetValue(window, SessionState.GetInt("M2930.ViewIndex", 0)); SessionState.SetBool("M2930.ViewSaved", false); var labels = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
            for (int i = labels.Length - 1; i >= 0; i--) if (labels[i].Contains("M2930 temporary")) group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { i });
        }
    }
}
