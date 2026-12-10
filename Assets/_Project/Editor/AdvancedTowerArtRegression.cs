using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static partial class AdvancedTowerArtRegression
{
    const string Active = "M2627.Active", Phase = "M2627.Phase", Report = "Library/M26-27-Regression.txt", GamePath = "Assets/_Project/Scenes/GameScene.unity", Isolated = "ExpeditionDefenders.IsolatedSaveDirectory";
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly string[] Kinds = { "Archer", "Cannon", "Frost", "Arcane", "WarBanner", "Storm" };
    static readonly string[] Themes = { "EmeraldForest", "ScorchedCanyon", "FrozenHighlands" };
    static IEnumerator routine;
    static double deadline;
    static EditorWindow view;
    static GameManager game;
    static GoldManager gold;
    static EnemySpawner spawner;
    static CombatEffectPool pool;
    static TowerPlacement placement;
    static readonly List<TowerInstance> towers = new();
    static readonly List<Vector3> sites = new();
    static AdvancedTowerArtRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestones 26-27/Run Focused Presentation Regression")]
    public static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || (scene.path != GamePath && scene.path != "Assets/_Project/Scenes/MainMenu.unity")) throw new Exception("Open a saved MainMenu/GameScene in Edit Mode.");
        string root = Path.GetFullPath("Library/M26-27-Isolated-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        var save = ProgressionSaveData.CreateDefault(); save.unlockedTowerIds.AddRange(new[] { "arcane", "war_banner", "storm" }); File.WriteAllText(Path.Combine(root, "progression.editor.json"), JsonUtility.ToJson(save, true));
        SessionState.SetString(Isolated, root); SessionState.SetString("M2627.Restore", scene.path); SessionState.SetBool(Active, true); SessionState.SetInt(Phase, 0); SessionState.SetBool("M2627.Abort", false);
        File.WriteAllText(Report, "Part20.4 / Milestones26-27 actual Play Mode presentation regression\nIsolated save: " + root + "\n");
        EditorSceneManager.OpenScene(GamePath); EditorApplication.isPlaying = true;
    }
    static EnvironmentTheme Theme(int i) => AssetDatabase.LoadAssetAtPath<EnvironmentTheme>("Assets/_Project/ScriptableObjects/EnvironmentThemes/ET_" + Themes[i] + ".asset");
    static void State(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            var map = Find<ExpeditionMapGenerator>(); Field(map, "useFixedSeed", true); Field(map, "fixedSeed", 12345); Field(map, "forcedTheme", Theme(SessionState.GetInt(Phase, 0))); return;
        }
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            ExpeditionRegressionInputScope.Begin(); view = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")); view.Focus();
            Application.logMessageReceived += Log; routine = Test(SessionState.GetInt(Phase, 0)); deadline = EditorApplication.timeSinceStartup + 180; EditorApplication.update += Tick;
        }
        if (state == PlayModeStateChange.ExitingPlayMode) { ExpeditionRegressionInputScope.End(); Application.logMessageReceived -= Log; EditorApplication.update -= Tick; routine = null; }
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorSceneManager.OpenScene(GamePath); int phase = SessionState.GetInt(Phase, 0) + 1; SessionState.SetInt(Phase, phase);
        if (phase < 3 && !SessionState.GetBool("M2627.Abort", false)) { EditorApplication.delayCall += () => EditorApplication.isPlaying = true; return; }
        SessionState.SetBool(Active, false); SessionState.EraseString(Isolated); RestoreResolution();
        var mapSaved = Find<ExpeditionMapGenerator>(); Check(Field<bool>(mapSaved, "generateOnStart") && !Field<bool>(mapSaved, "useFixedSeed") && Field<EnvironmentTheme>(mapSaved, "forcedTheme") == null, "Saved production procedural settings restored");
        Check(Field<int>(Find<GoldManager>(), "startingGold") == 350 && Field<int>(Find<CastleHealth>(), "maxHealth") == 20 && Field<float>(Find<WaveManager>(), "buildPhaseDuration") == 20, "Production gold350/castle20/build20 restored");
        EditorSceneManager.OpenScene(SessionState.GetString("M2627.Restore", GamePath));
        int pass = File.ReadLines(Report).Count(l => l.StartsWith("PASS ")), fail = File.ReadLines(Report).Count(l => l.StartsWith("FAIL ")); File.AppendAllText(Report, $"RESULT: {pass} passed, {fail} failures\n"); Debug.Log($"M26-27 focused presentation regression: {pass} passed, {fail} failures.");
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate(); if (view != null) view.Repaint();
        try { if (!SessionState.GetBool("M2627.Abort", false)) { if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Presentation regression timeout"); if (routine.MoveNext()) return; } }
        catch (Exception ex) { Check(false, "UNEXPECTED " + ex); SessionState.SetBool("M2627.Abort", true); }
        routine = null; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; EditorApplication.isPlaying = false;
    }
    static void Log(string text, string trace, LogType type) { if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) && !SessionState.GetBool("M2627.Abort", false)) { Check(false, "RUNTIME " + text + " " + trace); SessionState.SetBool("M2627.Abort", true); } }
    static void Check(bool pass, string message) => File.AppendAllText(Report, (pass ? "PASS " : "FAIL ") + message + "\n");
    static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();
    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Flags).GetValue(o);
    static void Field(object o, string name, object value) => o.GetType().GetField(name, Flags).SetValue(o, value);
    static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Flags).Invoke(o, args);
    static IEnumerable Frames(int n = 3) { int start = Time.frameCount; while (Time.frameCount < start + n) yield return null; }
    static IEnumerable Wait(float seconds, bool real = false) { double end = (real ? EditorApplication.timeSinceStartup : Time.timeAsDouble) + seconds; while ((real ? EditorApplication.timeSinceStartup : Time.timeAsDouble) < end) yield return null; }
    static IEnumerable Until(Func<bool> condition, string why, float timeout = 8) { double end = EditorApplication.timeSinceStartup + timeout; while (!condition() && EditorApplication.timeSinceStartup < end) yield return null; if (!condition()) throw new Exception("Timed out: " + why); }
    static IEnumerable Capture(string name) { Canvas.ForceUpdateCanvases(); ScreenCapture.CaptureScreenshot("Library/M26-27-" + name + ".png"); foreach (var x in Wait(.3f, true)) yield return x; }
    static TowerData Data(string kind) => AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_" + kind + ".asset");
    static EnemyHealth Enemy(Vector3 point)
    { var e = spawner.SpawnEnemy(); e.enabled = false; e.transform.position = point; Physics.SyncTransforms(); return e.GetComponent<EnemyHealth>(); }
    static EnemyHealth Boss(int wave, Vector3 point)
    { var def = AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset").GetBoss(wave); var e = spawner.SpawnBoss(def, EnemyDifficulty.Calculate(def.EnemyData, 1), null); e.enabled = false; e.transform.position = point; Physics.SyncTransforms(); return e.GetComponent<EnemyHealth>(); }
    static void ClearEnemies() { foreach (var h in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) h.TakeDamage(1000000); }
    static TowerInstance Build(string kind)
    {
        var data = Data(kind); placement.BeginPlacement(data); typeof(GroundPointer).GetProperty("GroundNormal").SetValue(Find<GroundPointer>(), Vector3.up); Physics.SyncTransforms();
        Vector3? site = null;
        for (float z = -8; z <= 12 && !site.HasValue; z += 3.3f) for (float x = -13; x <= 13; x += 3.3f)
        { var p = new Vector3(x, 0, z); if (sites.All(v => Vector3.Distance(v, p) > 3.2f) && (bool)Call(placement, "IsPlacementValid", p)) { site = p; break; } }
        if (!site.HasValue) throw new Exception("No valid free-form site for " + kind);
        TowerInstance result = null; Action<TowerInstance> built = t => result = t; placement.TowerConstructed += built; int before = gold.CurrentGold;
        Call(placement, "PlaceTower", site.Value); placement.TowerConstructed -= built; placement.CancelPlacement();
        Check(result != null && before - gold.CurrentGold == data.Cost && result.IsConstructed, kind + ": existing placement/ownership/physics/gold transaction constructs purchased tower");
        result.GetComponent<TowerAttack>().enabled = false; sites.Add(site.Value); towers.Add(result); return result;
    }
    static void CameraPose(Vector3 center, float size)
    { Find<CameraController>().enabled = false; var cam = Camera.main; cam.transform.position = center + new Vector3(14, 21, -22); cam.transform.LookAt(center + Vector3.up); cam.orthographicSize = size; }
    static IEnumerator Test(int phase)
    {
        foreach (var x in Frames(4)) yield return x;
        game = Find<GameManager>(); gold = Find<GoldManager>(); spawner = Find<EnemySpawner>(); pool = Find<CombatEffectPool>(); placement = Find<TowerPlacement>(); towers.Clear(); sites.Clear();
        typeof(WaveManager).GetProperty("BuildTimeRemaining").SetValue(Find<WaveManager>(), 1000f); gold.AddGold(20000); Resolution();
        var map = Find<ExpeditionMapGenerator>(); Check(map.IsGenerated && map.CurrentTheme == Theme(phase) && map.CurrentSeed == 12345, Themes[phase] + ": actual seeded procedural theme loaded");
        Check(ProgressionSaveSystem.SavePath.Contains("M26-27-Isolated-") && ProgressionSaveSystem.TryGetSnapshot(out var save, out _) && save.unlockedTowerIds.Count == 6, "All-owned progression is confined to isolated Editor save");
        foreach (string kind in Kinds) Build(kind); foreach (var x in Frames()) yield return x;
        CameraPose(sites.Aggregate(Vector3.zero, (a, b) => a + b) / sites.Count, 14); foreach (var x in Frames()) yield return x;
        foreach (var x in Capture(Themes[phase] + "-AllSix-Level1")) yield return x;
        if (phase == 0)
        {
            var check = Mechanics(); while (check.MoveNext()) yield return check.Current;
        }
        else
        {
            var storm = towers[5]; var point = storm.transform.position + Vector3.forward * 3;
            for (int i = 0; i < 4; i++) Enemy(point + Vector3.right * i * 1.4f);
            storm.GetComponent<StormAttack>().TryAttack(Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).OrderBy(e => (e.transform.position - point).sqrMagnitude).First(), Field<Transform>(storm.GetComponent<TowerAttack>(), "firePoint").position, 40);
            foreach (var x in Capture(Themes[phase] + "-Combat")) yield return x;
            Check(pool.TotalCount <= 64 && pool.ActiveCount >= 0, Themes[phase] + ": bounded pooled combat presentation functions"); ClearEnemies();
        }
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), Themes[phase] + ": no missing scripts in loaded scene, pools, towers or previews");
    }
    static void Resolution()
    {
        var a = typeof(Editor).Assembly; var type = a.GetType("UnityEditor.GameView"); var property = type.GetProperty("selectedSizeIndex");
        if (!SessionState.GetBool("M2627.ViewSaved", false)) { SessionState.SetBool("M2627.ViewSaved", true); SessionState.SetInt("M2627.ViewIndex", (int)property.GetValue(view)); }
        var group = ViewGroup(); var size = Activator.CreateInstance(a.GetType("UnityEditor.GameViewSize"), new[] { Enum.Parse(a.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), (object)1920, 1080, "M2627 temporary1920" }); group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); property.SetValue(view, (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1);
    }
    static object ViewGroup()
    { var a = typeof(Editor).Assembly; var t = a.GetType("UnityEditor.GameViewSizes"); var sizes = typeof(ScriptableSingleton<>).MakeGenericType(t).GetProperty("instance").GetValue(null); return t.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(a.GetType("UnityEditor.GameViewSizeGroupType"), "Standalone") }); }
    static void RestoreResolution()
    {
        if (!SessionState.GetBool("M2627.ViewSaved", false)) return;
        var type = typeof(Editor).Assembly.GetType("UnityEditor.GameView"); type.GetProperty("selectedSizeIndex").SetValue(EditorWindow.GetWindow(type), SessionState.GetInt("M2627.ViewIndex", 0)); var group = ViewGroup(); var labels = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
        for (int i = labels.Length - 1; i >= 0; i--) if (labels[i].Contains("M2627 temporary")) group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { i }); SessionState.SetBool("M2627.ViewSaved", false);
    }
}
