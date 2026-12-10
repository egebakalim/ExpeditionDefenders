using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static ReleaseVerification;

[InitializeOnLoad]
public static class ReleaseSafetyRegression
{
    const string RunKey = "M2930.Safety", Report = "Library/M29-30/safety-regression.txt";
    static IEnumerator routine;
    static double deadline;
    static Keyboard keyboard, oldKeyboard; static Mouse mouse, oldMouse; static bool keyboardEnabled, mouseEnabled;
    static ReleaseSafetyRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestones 29-30/5 Run Focused Safety and Lifecycle Regression")]
    public static void Run()
    {
        var scene = SceneManager.GetActiveScene(); if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty) throw new Exception("Open saved scene in Edit Mode first.");
        Directory.CreateDirectory(DirectoryPath); string root = Path.GetFullPath(DirectoryPath + "/Safety-Isolated-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        var save = ProgressionSaveData.CreateDefault(); save.unlockedTowerIds.AddRange(new[] { "arcane", "war_banner", "storm" }); File.WriteAllText(Path.Combine(root, "progression.editor.json"), JsonUtility.ToJson(save, true));
        SessionState.SetString(Isolated, root); SessionState.SetString("M2930.SafetyRestore", scene.path);
        foreach (string key in new[] { "Audio.Master", "Audio.Music", "Audio.SFX", "Audio.UI" }) { SessionState.SetBool("M2930.SafeHad." + key, PlayerPrefs.HasKey(key)); SessionState.SetFloat("M2930.SafeValue." + key, PlayerPrefs.GetFloat(key)); }
        File.WriteAllText(Report, "M29-30 actual Unity focused safety/input/lifecycle regression\n"); File.WriteAllText(DirectoryPath + "/lifecycle.csv", "cycle,phase,managedBytes,totalNativeAllocatedBytes,meshes,materials,audioManagers,audioSources,eventSystems,generatedMeshes,textures,renderTextures,textureBytes\n");
        SessionState.SetBool(RunKey, true); SessionState.SetBool("M2930.SafetyAbort", false); EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity"); EditorApplication.isPlaying = true;
    }
    static void State(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(RunKey, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            ExpeditionRegressionInputScope.Begin(); oldKeyboard = Keyboard.current; oldMouse = Mouse.current;
            keyboardEnabled = oldKeyboard != null && oldKeyboard.enabled; mouseEnabled = oldMouse != null && oldMouse.enabled;
            if (keyboardEnabled) InputSystem.DisableDevice(oldKeyboard); if (mouseEnabled) InputSystem.DisableDevice(oldMouse);
            keyboard = InputSystem.AddDevice<Keyboard>("M2930 keyboard"); mouse = InputSystem.AddDevice<Mouse>("M2930 mouse"); keyboard.MakeCurrent(); mouse.MakeCurrent();
            Application.logMessageReceived += Log; deadline = EditorApplication.timeSinceStartup + 240; routine = Test(); EditorApplication.update += Tick;
        }
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update -= Tick; Application.logMessageReceived -= Log; routine = null;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard); if (mouse != null) InputSystem.RemoveDevice(mouse);
            if (keyboardEnabled && oldKeyboard != null) InputSystem.EnableDevice(oldKeyboard); if (mouseEnabled && oldMouse != null) InputSystem.EnableDevice(oldMouse);
            if (oldKeyboard != null) oldKeyboard.MakeCurrent(); if (oldMouse != null) oldMouse.MakeCurrent(); ExpeditionRegressionInputScope.End();
        }
        if (state != PlayModeStateChange.EnteredEditMode) return;
        SessionState.SetBool(RunKey, false); SessionState.EraseString(Isolated);
        foreach (string key in new[] { "Audio.Master", "Audio.Music", "Audio.SFX", "Audio.UI" }) { if (SessionState.GetBool("M2930.SafeHad." + key, false)) PlayerPrefs.SetFloat(key, SessionState.GetFloat("M2930.SafeValue." + key, 0)); else PlayerPrefs.DeleteKey(key); } PlayerPrefs.Save();
        EditorSceneManager.OpenScene(SessionState.GetString("M2930.SafetyRestore", "Assets/_Project/Scenes/MainMenu.unity"));
        var lines = File.ReadAllLines(Report); int passed = lines.Count(l => l.StartsWith("PASS ")), failed = lines.Count(l => l.StartsWith("FAIL ")); File.AppendAllText(Report, $"RESULT: {passed} passed, {failed} failures\n"); Debug.Log($"M29-30 safety regression: {passed} passed, {failed} failures.");
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try { if (!SessionState.GetBool("M2930.SafetyAbort", false)) { if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Safety regression timeout"); if (routine.MoveNext()) return; } }
        catch (Exception e) { Check(false, "UNEXPECTED " + e); }
        routine = null; EditorApplication.update -= Tick; EditorApplication.isPlaying = false;
    }
    static void Log(string message, string trace, LogType type) { if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception) { Check(false, "RUNTIME " + message + " " + trace); SessionState.SetBool("M2930.SafetyAbort", true); } }
    static void Check(bool value, string message) => File.AppendAllText(Report, (value ? "PASS " : "FAIL ") + message + "\n");
    static IEnumerable Frames(int count = 4) { int end = Time.frameCount + count; while (Time.frameCount < end) yield return null; }
    static IEnumerable Wait(float seconds) { double end = EditorApplication.timeSinceStartup + seconds; while (EditorApplication.timeSinceStartup < end) yield return null; }
    static IEnumerable Key(Key key, float hold = .08f)
    { InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); foreach (var x in Frames(3)) yield return x; foreach (var x in Wait(hold)) yield return x; InputSystem.QueueStateEvent(keyboard, new KeyboardState()); foreach (var x in Frames()) yield return x; }
    static IEnumerable Loaded(string scene) { double end = EditorApplication.timeSinceStartup + 15; while (SceneManager.GetActiveScene().name != scene && EditorApplication.timeSinceStartup < end) yield return null; foreach (var x in Frames(8)) yield return x; }
    [Serializable] class AllocationMeasurement
    {
        public bool counterSupported;
        public long calibrationObservedBytes, rawReportedBytes;
        public int knownCalibrationAllocationBytes, launches;
        public string conclusion;
    }
    static void NoDamage(EnemyHealth enemy, Vector3 position, float damage) { }
    static IEnumerator Test()
    {
        foreach (var x in Frames(8)) yield return x;
        var game = Find<GameManager>(); var placement = Find<TowerPlacement>(); var gold = Find<GoldManager>(); var wave = Find<WaveManager>();
        typeof(WaveManager).GetProperty("BuildTimeRemaining").SetValue(wave, 1000f); gold.AddGold(10000);
        var data = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_Archer.asset"); placement.BeginPlacement(data); typeof(GroundPointer).GetProperty("GroundNormal").SetValue(Find<GroundPointer>(), Vector3.up); Physics.SyncTransforms();
        Vector3? site = null;
        for (float z = -18; z < 18 && !site.HasValue; z += 2.5f) for (float x = -18; x < 18; x += 2.5f) if ((bool)Call(placement, "IsPlacementValid", new Vector3(x, 0, z))) { site = new Vector3(x, 0, z); break; }
        if (!site.HasValue) throw new Exception("No free placement site");
        int constructed = 0, before = gold.CurrentGold; bool attempted = false; Action<TowerInstance> built = t => { constructed++; t.GetComponent<TowerAttack>().enabled = false; };
        Action<int> reenter = amount => { if (!attempted) { attempted = true; Call(placement, "PlaceTower", site.Value); } };
        placement.TowerConstructed += built; gold.OnGoldChanged += reenter; Call(placement, "PlaceTower", site.Value); gold.OnGoldChanged -= reenter; placement.TowerConstructed -= built; placement.CancelPlacement();
        Check(attempted && constructed == 1 && before - gold.CurrentGold == data.Cost, "Synchronous gold callback cannot reenter construction to buy overlapping towers or spend twice (actual count=" + constructed + ")");
        // Direct warmed allocation measurement excludes reflection/fixture allocations from the measured region.
        var spawner = Find<EnemySpawner>(); var enemy = spawner.SpawnEnemy(); enemy.enabled = false; var health = enemy.GetComponent<EnemyHealth>();
        var prefab = AssetDatabase.LoadAssetAtPath<TowerProjectile>("Assets/_Project/Prefabs/Projectiles/Projectile_Arrow.prefab"); var pool = Find<ProjectilePool>();
        long allocated = 0; const int launches = 256;
        for (int i = -32; i < launches; i++)
        {
            long begin = GC.GetAllocatedBytesForCurrentThread(); bool launched = pool.TryLaunch(prefab, health, enemy.transform.position, 1, 18, NoDamage); long bytes = GC.GetAllocatedBytesForCurrentThread() - begin;
            if (!launched) throw new Exception("Direct projectile launch rejected"); if (i >= 0) allocated += bytes;
            var projectile = pool.GetComponentsInChildren<TowerProjectile>().First(p => p.gameObject.activeInHierarchy); Call(projectile, "Finish", false);
        }
        long calibrationBefore = GC.GetAllocatedBytesForCurrentThread(); var calibration = new byte[4096]; GC.KeepAlive(calibration); long calibrationBytes = GC.GetAllocatedBytesForCurrentThread() - calibrationBefore;
        File.WriteAllText(DirectoryPath + "/projectile-launch-allocations.json", JsonUtility.ToJson(new AllocationMeasurement {
            counterSupported = calibrationBytes >= 4096, calibrationObservedBytes = calibrationBytes,
            knownCalibrationAllocationBytes = 4096, launches = launches, rawReportedBytes = allocated,
            conclusion = calibrationBytes >= 4096 ? "Calibrated thread allocation observation" : "Inconclusive: counter did not observe the known allocation; raw zero is not zero-allocation evidence"
        }, true));
        File.AppendAllText(Report, "INFO allocation counter calibration bytes=" + calibrationBytes + "\n");
        if (calibrationBytes >= 4096) Check(allocated == 0, "Warmed ProjectilePool.TryLaunch allocates zero managed bytes (actual=" + allocated + "/" + launches + ")");
        else File.AppendAllText(Report, "NOT_MEASURED thread allocation API did not observe a known4096-byte allocation; zero launch result is inconclusive\n");
        health.TakeDamage(100000);
        for (int i = 0; i < 6; i++)
        { foreach (var x in Key((Key)((int)UnityEngine.InputSystem.Key.Digit1 + i))) yield return x; Check(placement.IsPlacing && placement.SelectedTower.TowerId == new[] { "archer", "cannon", "frost", "arcane", "war_banner", "storm" }[i], "Actual construction shortcut " + (i + 1)); foreach (var x in Key(UnityEngine.InputSystem.Key.Escape)) yield return x; Check(!placement.IsPlacing, "Actual Escape cancels tower " + (i + 1)); }
        var cameraController = Find<CameraController>(); var camera = Camera.main; Vector3 startPosition = cameraController.transform.position;
        foreach (var x in Key(UnityEngine.InputSystem.Key.W, .3f)) yield return x; Check(Vector3.Distance(startPosition, cameraController.transform.position) > .2f, "Actual W input moves orthographic camera (distance=" + Vector3.Distance(startPosition, cameraController.transform.position) + ")");
        Quaternion startRotation = cameraController.transform.rotation; foreach (var x in Key(UnityEngine.InputSystem.Key.Q, .2f)) yield return x; Check(Quaternion.Angle(startRotation, cameraController.transform.rotation) > 5, "Actual Q input rotates camera");
        float zoom = camera.orthographicSize; InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(camera.pixelWidth * .5f, camera.pixelHeight * .55f), scroll = new Vector2(0, 120) }); foreach (var x in Wait(.3f)) yield return x;
        Check(Mathf.Abs(camera.orthographicSize - zoom) > .1f, "Actual mouse wheel changes smoothed orthographic zoom");
        for (int cycle = 0; cycle < 5; cycle++)
        {
            SceneManager.LoadScene("MainMenu"); foreach (var x in Loaded("MainMenu")) yield return x; Snapshot(cycle, "menu"); Services("Menu cycle " + cycle);
            var menu = Find<MainMenuUI>(); var collection = Field<UnityEngine.UI.Button>(menu, "collectionButton"); var summon = Field<UnityEngine.UI.Button>(menu, "summoningButton"); var home = Field<UnityEngine.UI.Button>(menu, "homeButton");
            for (int nav = 0; nav < 3; nav++) { collection.onClick.Invoke(); summon.onClick.Invoke(); home.onClick.Invoke(); } Check(menu.CurrentPage == "Home", "Repeated collection/summoning navigation " + cycle);
            SceneManager.LoadScene("GameScene"); foreach (var x in Loaded("GameScene")) yield return x; Services("Game cycle " + cycle); Snapshot(cycle, "game");
            game = Find<GameManager>(); var oldGame = game; var map = Find<ExpeditionMapGenerator>(); Check(map.IsGenerated && Find<GoldManager>().CurrentGold == 350 && Find<CastleHealth>().CurrentHealth == 20, "New expedition production start " + cycle);
            for (int pause = 0; pause < 3; pause++) { game.Pause(); game.Resume(); } Check(Time.timeScale == 1 && !AudioManager.Instance.GameplayPaused, "Repeated pause/resume returns correct state " + cycle);
            game.RestartExpedition(); foreach (var x in Loaded("GameScene")) yield return x; foreach (var x in Frames(4)) yield return x;
            Check(oldGame == null && Find<GameManager>() != null && Find<ExpeditionMapGenerator>().IsGenerated, "Actual restart destroys old manager and generates fresh map " + cycle); Services("Restart cycle " + cycle); Snapshot(cycle, "restart");
        }
        SceneManager.LoadScene("MainMenu"); foreach (var x in Loaded("MainMenu")) yield return x; Snapshot(5, "final-menu");
        var unload = Resources.UnloadUnusedAssets(); while (!unload.isDone) yield return null; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        foreach (var x in Wait(2)) yield return x; Snapshot(5, "after-unload-and-GC");
        Check(!Resources.FindObjectsOfTypeAll<Mesh>().Any(m => m.name == "GeneratedRoadMesh" || m.name == "ThemedGroundSurface" || m.name == "Nonblocking Vegetation Mesh" || m.name == "Exterior Framing Mesh" || m.name == "Nonbuildable Boundary Mesh"), "Repeated map unloads release every owned generated mesh");
    }
    static void Services(string label)
    {
        Check(Object.FindObjectsByType<AudioManager>(FindObjectsSortMode.None).Length == 1 && AudioManager.Instance.GetComponentsInChildren<AudioSource>().Length == 18, label + ": one service and18 audio sources");
        Check(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1, label + ": one EventSystem");
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), label + ": no missing scripts");
    }
    static void Snapshot(int cycle, string phase)
    {
        int generated = Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name == "GeneratedRoadMesh" || m.name == "ThemedGroundSurface" || m.name == "Nonblocking Vegetation Mesh" || m.name == "Exterior Framing Mesh" || m.name == "Nonbuildable Boundary Mesh");
        File.AppendAllText(DirectoryPath + "/lifecycle.csv", $"{cycle},{phase},{Profiler.GetMonoUsedSizeLong()},{Profiler.GetTotalAllocatedMemoryLong()},{Resources.FindObjectsOfTypeAll<Mesh>().Length},{Resources.FindObjectsOfTypeAll<Material>().Length},{Object.FindObjectsByType<AudioManager>(FindObjectsSortMode.None).Length},{Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length},{Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length},{generated},{Resources.FindObjectsOfTypeAll<Texture>().Length},{Resources.FindObjectsOfTypeAll<RenderTexture>().Length},{Resources.FindObjectsOfTypeAll<Texture>().Sum(t => Profiler.GetRuntimeMemorySizeLong(t))}\n");
    }
}
