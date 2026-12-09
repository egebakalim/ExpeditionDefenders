using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Opt-in integration tests. Funds, wave clones and input are confined to Play Mode.
[InitializeOnLoad]
public static class ExpeditionMenuRegression
{
    const string Active = "M193.UI", Phase = "M193.UIPhase", Report = "Library/M19.3-UIRegression.txt";
    const string ScenePath = "Assets/_Project/Scenes/GameScene.unity", FixturePath = "Assets/_Project/Scenes/M193_FixedSeed_Test.unity";
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static IEnumerator routine;
    static double deadline;
    static GameManager game;
    static ExpeditionMenuUI ui;
    static WaveManager wave;
    static EnemySpawner spawner;
    static ExpeditionStatistics stats;
    static GoldManager gold;
    static CastleHealth castle;
    static ExpeditionMapGenerator map;
    static TowerPlacement placement;
    static TowerSelection selection;
    static GroundPointer pointer;
    static readonly List<Object> temporary = new List<Object>();
    static ExpeditionMenuRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 19.3/Run UI and Restart Regression")]
    static void Run()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != ScenePath || File.Exists(FixturePath))
            throw new Exception("Save GameScene in Edit Mode; remove any leftover M193_FixedSeed_Test fixture before testing.");
        PurgeTestResolutions(); File.WriteAllText(Report, "Milestone19.3 actual Play Mode UI/restart regression\n");
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != FixturePath).ToArray();
        // A disposable copy tests the exact public restart API with a genuinely serialized fixed seed.
        AssetDatabase.CopyAsset(ScenePath, FixturePath); EditorSceneManager.OpenScene(FixturePath);
        var fixture = Object.FindFirstObjectByType<ExpeditionMapGenerator>(); Field(fixture, "useFixedSeed", true); Field(fixture, "fixedSeed", 12345);
        Field(fixture, "forcedTheme", AssetDatabase.LoadAssetAtPath<EnvironmentTheme>("Assets/_Project/ScriptableObjects/EnvironmentThemes/ET_FrozenHighlands.asset"));
        EditorSceneManager.MarkSceneDirty(fixture.gameObject.scene); EditorSceneManager.SaveScene(fixture.gameObject.scene);
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Concat(new[] { new EditorBuildSettingsScene(FixturePath, true) }).ToArray();
        EditorSceneManager.OpenScene(ScenePath); SessionState.SetBool(Active, true); SessionState.SetInt(Phase, 0); SessionState.SetBool("M193.ExpectedQuit", false);
        EditorApplication.isPlaying = true;
    }
    static void State(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        { ExpeditionRegressionInputScope.Begin(); deadline = EditorApplication.timeSinceStartup + 180; Application.logMessageReceived += Log; routine = Test(SessionState.GetInt(Phase, 0)); EditorApplication.update += Tick; }
        if (state == PlayModeStateChange.ExitingPlayMode)
        { ExpeditionRegressionInputScope.End(); routine = null; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; }
        if (state != PlayModeStateChange.EnteredEditMode) return;
        int phase = SessionState.GetInt(Phase, 0);
        if (phase == 0)
        {
            SessionState.SetInt(Phase, 1); EditorSceneManager.OpenScene(FixturePath); EditorApplication.delayCall += () => EditorApplication.isPlaying = true; return;
        }
        Check(SessionState.GetBool("M193.ExpectedQuit", false), "Confirmed Quit Game exits Play Mode in the Editor");
        SessionState.SetBool(Active, false); EditorSceneManager.OpenScene(ScenePath);
        // Update Unity's in-memory build list as well as the serialized asset before deleting the fixture.
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != FixturePath).ToArray();
        AssetDatabase.DeleteAsset(FixturePath); RestoreResolution();
        int failures = File.ReadLines(Report).Count(l => l.StartsWith("FAIL ")); File.AppendAllText(Report, "RESULT: " + failures + " failures\n"); Debug.Log("M19.3 UI/restart regression finished: " + failures + " failures.");
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try { if (EditorApplication.timeSinceStartup > deadline) throw new Exception("UI regression timeout"); if (routine.MoveNext()) return; }
        catch (Exception e) { Check(false, "UNEXPECTED " + e); }
        foreach (var o in temporary) if (o != null) Object.DestroyImmediate(o); temporary.Clear();
        routine = null; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; Time.timeScale = 1; EditorApplication.isPlaying = false;
    }
    static void Log(string message, string trace, LogType type)
    { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Check(false, "RUNTIME " + message + " " + trace); }
    static void Check(bool pass, string message) => File.AppendAllText(Report, (pass ? "PASS " : "FAIL ") + message + "\n");
    static T Field<T>(object o, string n) => (T)o.GetType().GetField(n, Flags).GetValue(o);
    static void Field(object o, string n, object v) => o.GetType().GetField(n, Flags).SetValue(o, v);
    static object Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, Flags).Invoke(o, args);
    static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();
    static IEnumerable Wait(float seconds)
    { double until = EditorApplication.timeSinceStartup + seconds; while (EditorApplication.timeSinceStartup < until) yield return null; }
    static IEnumerable Frames(int count)
    { int start = Time.frameCount; while (Time.frameCount - start < count) yield return null; }
    static void Bind()
    {
        game = Find<GameManager>(); ui = Find<ExpeditionMenuUI>(); wave = Find<WaveManager>(); spawner = Find<EnemySpawner>(); stats = Find<ExpeditionStatistics>(); gold = Find<GoldManager>(); castle = Find<CastleHealth>(); map = Find<ExpeditionMapGenerator>(); placement = Find<TowerPlacement>(); selection = Find<TowerSelection>(); pointer = Find<GroundPointer>();
    }
    static Button Button(string name) => Field<Button>(ui, name);
    static void Mouse(Vector2 p, bool down = false) => InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, new MouseState { position = p, buttons = (ushort)(down ? 1 : 0) });
    static IEnumerable Click(Button b)
    { var r = b.GetComponent<RectTransform>(); foreach (var x in Click(RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center)))) yield return x; }
    static IEnumerable Click(Vector2 p)
    { Mouse(p, true); foreach (var x in Frames(3)) yield return x; Mouse(p); foreach (var x in Frames(3)) yield return x; }
    static IEnumerable Key(Key key)
    { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key)); foreach (var x in Frames(3)) yield return x; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); foreach (var x in Frames(3)) yield return x; }
    static void ClearEnemies() { foreach (var h in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) h.TakeDamage(1000000); }
    static void ShortWaves(int count, int enemies = 1, float duration = .05f)
    {
        var clone = Object.Instantiate(Field<ExpeditionWaveData>(wave, "waveData")); temporary.Add(clone);
        Field(clone, "waves", Enumerable.Range(0, count).Select(i => new WaveDefinition(enemies, duration, 7)).ToArray()); Field(wave, "waveData", clone); Field(wave, "buildPhaseDuration", 1000f);
    }
    static Vector3 ValidSite(TowerData data)
    {
        placement.BeginPlacement(data); typeof(GroundPointer).GetProperty("GroundNormal").SetValue(pointer, Vector3.up); Physics.SyncTransforms();
        for (float z = -14; z <= 14; z += 2) for (float x = -14; x <= 14; x += 2)
        { var p = new Vector3(x, 0, z); var s = Camera.main.WorldToScreenPoint(p); if (s.x < Screen.width * .25f || s.x > Screen.width * .67f || s.y < Screen.height * .2f || s.y > Screen.height * .7f) continue; if ((bool)Call(placement, "IsPlacementValid", p)) return p; }
        throw new Exception("No visible valid construction site");
    }
    static void Fresh(string reason)
    {
        Check(game.CurrentState == GameState.Playing && !game.IsPaused && game.SelectedSpeed == 1 && Time.timeScale == 1, reason + ": authoritative state resets to Playing1x");
        Check(gold.CurrentGold == 350 && castle.CurrentHealth == 20 && stats.TotalKills == 0 && stats.TotalEscaped == 0 && stats.BossesKilled == 0 && stats.BossesEscaped == 0 && stats.WavesCompleted == 0 && (reason == "Initial load" || stats.ElapsedRealTime < 1), reason + ": gold350/castle20/all statistics reset");
        Check(wave.IsBuildPhase && wave.CurrentWaveNumber == 0 && wave.BuildTimeRemaining > 18 && spawner.ActiveCount == 0 && spawner.ActiveBoss == null, reason + ": initial20s countdown and clean enemy/boss lifecycle");
        Check(!ui.IsModalVisible && Find<CameraController>().enabled && Object.FindObjectsByType<TowerInstance>(FindObjectsSortMode.None).Length == 0 && Object.FindObjectsByType<TowerProjectile>(FindObjectsSortMode.None).Length == 0 && Find<CombatEffectPool>().ActiveCount == 0, reason + ": no old towers/projectiles/effects/modal/camera lock");
        Check(Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length == 1 && Object.FindObjectsByType<ExpeditionMenuUI>(FindObjectsSortMode.None).Length == 1 && Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1 && Object.FindObjectsByType<EnvironmentLightingScope>(FindObjectsSortMode.None).Length == 1, reason + ": one manager/menu/EventSystem/lighting scope");
        Check(map.IsGenerated && RenderSettings.ambientSkyColor == map.CurrentTheme.AmbientSky && Camera.main.backgroundColor == map.CurrentTheme.Background, reason + ": generated map and current-theme lighting match");
    }
    static IEnumerable ReloadWait(GameManager old, Mesh[] meshes, string reason)
    {
        double until = EditorApplication.timeSinceStartup + 10;
        while ((old != null || meshes.Any(m => m != null)) && EditorApplication.timeSinceStartup < until) yield return null;
        foreach (var x in Frames(3)) yield return x; Bind(); Check(old == null && meshes.All(m => m == null), reason + ": previous manager and owned generated meshes destroyed"); Fresh(reason);
    }
    static Mesh[] OwnedMeshes() => Field<List<Mesh>>(map, "ownedMeshes").Concat(new[] { Field<Mesh>(map, "roadMesh") }).ToArray();
    static string Route() => string.Join(";", Enumerable.Range(0, Find<WaypointPath>().Count).Select(i => Find<WaypointPath>().GetWaypoint(i).ToString("F4")));
    static void Results(GameState state)
    {
        var values = Field<TMP_Text[]>(ui, "resultValues");
        Check(ui.IsShowingResults && ui.IsModalVisible && Field<TMP_Text>(ui, "resultHeading").text == state.ToString().ToUpperInvariant(), "Actual " + state + " displays the shared results card");
        Check(values[0].text == stats.WavesCompleted + " / " + stats.TotalWaves && values[1].text == stats.CastleHealthRemaining + " / " + stats.CastleMaxHealth && values[2].text == stats.TotalKills.ToString() && values[3].text == stats.TotalEscaped.ToString() && values[4].text == stats.BossesKilled.ToString() && values[5].text == stats.BossesEscaped.ToString() && values[6].text == stats.GoldRemaining.ToString(), state + " all seven numerical result fields match actual statistics");
        int s = Mathf.FloorToInt(stats.ElapsedRealTime); Check(values[7].text == $"{s / 60:00}:{s % 60:00}" && Field<TMP_Text>(ui, "themeName").text == stats.ThemeName.ToUpperInvariant() && Field<TMP_Text>(ui, "seedText").text.Contains(stats.ExpeditionSeed.ToString()), state + " duration/theme/seed come from actual statistics");
        Check(!Button("pauseButton").interactable && !Button("normalButton").interactable && !Button("doubleButton").interactable && !Find<CameraController>().enabled, state + " disables gameplay time controls and camera");
    }
    static void Layout(string label)
    {
        Canvas.ForceUpdateCanvases();
        var canvas = ui.GetComponentInParent<Canvas>(); var scaler = canvas.GetComponent<CanvasScaler>();
        Check(canvas.pixelPerfect && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize && scaler.referenceResolution == new Vector2(1280, 800), label + ": existing pixel-perfect/SDF Canvas scaling preserved");
        // Inactive RectTransforms have not received their new Canvas scale after a resolution switch.
        // Compare the card's configured dimensions against the actual Canvas coordinate area.
        var area = canvas.GetComponent<RectTransform>().rect; bool inside = true; foreach (var name in new[] { "resultsCard", "pauseCard", "confirmationCard" })
        { var r = Field<GameObject>(ui, name).GetComponent<RectTransform>(); inside &= r.rect.width <= area.width && r.rect.height <= area.height; }
        Check(inside, label + ": all modal cards fit the viewport");
        Check(ui.GetComponentsInChildren<TMP_Text>(true).All(t => t.font != null && t.font.atlasTexture != null && !t.enableAutoSizing && t.margin == Vector4.zero), label + ": every new label uses existing SDF font and explicit sizing");
    }
    static object ViewGroup()
    {
        var assembly = typeof(Editor).Assembly; var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType); var sizes = singleton.GetProperty("instance").GetValue(null);
        var groupType = assembly.GetType("UnityEditor.GameViewSizeGroupType"); return sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupType, "Standalone") });
    }
    static void Resolution(int width, int height)
    {
        var asm = typeof(Editor).Assembly; var viewType = asm.GetType("UnityEditor.GameView"); var view = EditorWindow.GetWindow(viewType); var index = viewType.GetProperty("selectedSizeIndex");
        if (!SessionState.GetBool("M193.ResolutionSaved", false)) { SessionState.SetInt("M193.OldResolution", (int)index.GetValue(view)); SessionState.SetBool("M193.ResolutionSaved", true); }
        var group = ViewGroup(); var sizeType = asm.GetType("UnityEditor.GameViewSize"); var kind = asm.GetType("UnityEditor.GameViewSizeType");
        var size = Activator.CreateInstance(sizeType, new[] { Enum.Parse(kind, "FixedResolution"), (object)width, height, "M193 temporary " + width });
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); index.SetValue(view, (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1); view.Focus();
        SessionState.SetInt("M193.AddedResolutions", SessionState.GetInt("M193.AddedResolutions", 0) + 1);
    }
    static void RestoreResolution()
    {
        if (!SessionState.GetBool("M193.ResolutionSaved", false)) return;
        var viewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView"); viewType.GetProperty("selectedSizeIndex").SetValue(EditorWindow.GetWindow(viewType), SessionState.GetInt("M193.OldResolution", 0));
        PurgeTestResolutions();
        SessionState.SetBool("M193.ResolutionSaved", false); SessionState.SetInt("M193.AddedResolutions", 0);
    }
    static void PurgeTestResolutions()
    {
        var group = ViewGroup(); var texts = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
        // RemoveCustomSize takes an overall index, including built-in entries.
        for (int i = texts.Length - 1; i >= 0; i--) if (texts[i].Contains("M193 temporary")) group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { i });
    }
    static IEnumerable Capture(string name) { ScreenCapture.CaptureScreenshot("Library/M19.3-" + name + ".png"); foreach (var x in Wait(.2f)) yield return x; }
    static IEnumerator Test(int phase)
    {
        foreach (var x in Wait(.15f)) yield return x; Bind(); File.AppendAllText(Report, "PHASE " + phase + "\n"); Fresh("Initial load");
        Resolution(1920, 1080); foreach (var x in Wait(.3f)) yield return x; Check(Camera.main.pixelWidth == 1920 && Camera.main.pixelHeight == 1080, "Game camera actually renders1920x1080"); Layout("1920x1080");
        if (phase == 1)
        {
            string route = Route(); int seed = map.CurrentSeed; var theme = map.CurrentTheme; Check(seed == 12345 && theme.name == "ET_FrozenHighlands", "Disposable saved fixed-seed scene starts with12345/FrozenHighlands");
            for (int i = 0; i < 2; i++)
            { var old = game; var meshes = OwnedMeshes(); game.RestartExpedition(); foreach (var x in ReloadWait(old, meshes, "Fixed-seed restart" + i)) yield return x; Check(map.CurrentSeed == seed && Route() == route && map.CurrentTheme == theme, "Actual fixed-seed scene restart reproduces route/theme/seed"); }
            foreach (var x in Click(Button("pauseButton"))) yield return x; foreach (var x in Click(Button("pauseQuitButton"))) yield return x;
            Check(ui.IsConfirming && game.IsPaused, "Active Quit requires confirmation while frozen"); foreach (var x in Click(Button("cancelButton"))) yield return x; Check(game != null && game.IsPaused && !ui.IsConfirming, "Cancel Quit preserves active expedition");
            foreach (var x in Click(Button("pauseQuitButton"))) yield return x; SessionState.SetBool("M193.ExpectedQuit", true); foreach (var x in Click(Button("confirmButton"))) yield return x; yield break;
        }
        foreach (var x in Capture("SpeedControls-1920x1080")) yield return x;
        // Actual mouse/ground/construction pipeline on the generated map.
        var archer = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_Archer.asset"); var site = ValidSite(archer); Mouse(Camera.main.WorldToScreenPoint(site)); foreach (var x in Wait(.15f)) yield return x;
        TowerInstance tower = null; placement.TowerConstructed += t => tower = t; int money = gold.CurrentGold;
        foreach (var x in Click(Camera.main.WorldToScreenPoint(site))) yield return x;
        Check(tower != null && gold.CurrentGold == money - 100 && tower.IsConstructed, "Actual ground ray/mouse builds a paid Archer for100 on procedural terrain"); placement.CancelPlacement();
        if (tower == null) throw new Exception("Required paid tower was not constructed");
        var attack = tower.GetComponent<TowerAttack>(); attack.enabled = false; selection.Select(tower);
        // Event and speed synchronization, including re-enabling without duplicate listeners.
        int timeEvents = 0; game.OnTimeControlChanged += () => timeEvents++;
        for (int i = 0; i < 3; i++) { ui.enabled = false; ui.enabled = true; }
        foreach (var x in Click(Button("pauseButton"))) yield return x;
        Check(game.IsPaused && timeEvents == 1 && ui.IsModalVisible && selection.SelectedTower == null && !placement.IsPlacing, "One pause click after3 re-enables emits one event and clears world interaction");
        foreach (var x in Wait(.25f)) yield return x; Check(Field<CanvasGroup>(ui, "modalFade").alpha == 1, "Pause fade completes at zero time scale"); Layout("Paused1080"); foreach (var x in Capture("Pause-1920x1080")) yield return x;
        int heldGold = gold.CurrentGold; Check(!tower.TryUpgrade() && !tower.TrySell() && gold.CurrentGold == heldGold, "Pause guards upgrade/sell without spending/refunding");
        placement.BeginPlacement(archer); selection.Select(tower); Mouse(new Vector2(Screen.width * .1f, Screen.height * .25f)); foreach (var x in Wait(.05f)) yield return x;
        Check(UIInputGuard.IsPointerOverUI() && !placement.IsPlacing && selection.SelectedTower == null && !Find<CameraController>().enabled, "Full-screen modal raycast shield blocks placement/selection/camera");
        foreach (var x in Click(Button("pauseDoubleButton"))) yield return x;
        Check(game.SelectedSpeed == 2 && Time.timeScale == 0 && Field<TMP_Text>(ui, "pauseSpeed").text.Contains("2x") && Button("doubleButton").colors.normalColor == Button("pauseDoubleButton").colors.normalColor, "Paused2x UI updates authoritative selection and both HUD highlights");
        foreach (var x in Key(UnityEngine.InputSystem.Key.P)) yield return x; foreach (var x in Wait(.2f)) yield return x; Check(!game.IsPaused && Time.timeScale == 2 && !ui.IsModalVisible && Find<CameraController>().enabled, "P resumes2x and restores camera after fade");
        float scaled = stats.ElapsedGameTime, real = stats.ElapsedRealTime; foreach (var x in Wait(.3f)) yield return x;
        Check(Mathf.Abs((stats.ElapsedGameTime - scaled) / (stats.ElapsedRealTime - real) - 2) < .05f, "At2x statistics record twice scaled time versus active real time");
        foreach (var x in Key(UnityEngine.InputSystem.Key.F1)) yield return x; Check(game.SelectedSpeed == 1 && Time.timeScale == 1, "F1 synchronizes normal speed");
        scaled = stats.ElapsedGameTime; real = stats.ElapsedRealTime; foreach (var x in Wait(.2f)) yield return x; Check(Mathf.Abs((stats.ElapsedGameTime - scaled) - (stats.ElapsedRealTime - real)) < .01f, "At1x scaled and active real clocks advance equally");
        foreach (var x in Key(UnityEngine.InputSystem.Key.F2)) yield return x; Check(game.SelectedSpeed == 2 && Time.timeScale == 2, "F2 synchronizes double speed");
        game.SetNormalSpeed(); ShortWaves(2, 2, .8f); Check(wave.StartNextWave(), "Real spawning coroutine starts short pause fixture"); foreach (var x in Wait(.04f)) yield return x;
        var enemy = Object.FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None).First(); enemy.transform.position = site + Vector3.right * 3; enemy.enabled = false; var health = enemy.GetComponent<EnemyHealth>(); var slow = enemy.GetComponent<EnemyStatusEffects>();
        var kingDef = AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset").GetBoss(5); var king = spawner.SpawnBoss(kingDef, EnemyDifficulty.Calculate(kingDef.EnemyData, 5), (d, n) => { }); king.enabled = false;
        var ability = king.GetComponent<BossAbilityController>(); int commands = 0; ability.AbilityActivated += a => commands++;
        Field(attack, "searchTimer", 0f); Field(attack, "attackTimer", 0f); attack.enabled = true;
        double launchDeadline = EditorApplication.timeSinceStartup + .5; while (Object.FindObjectsByType<TowerProjectile>(FindObjectsSortMode.None).Length == 0 && EditorApplication.timeSinceStartup < launchDeadline) yield return null;
        slow.ApplySlow(.5f, .3f); Field(ability, "abilityTimer", .25f); game.Pause();
        var projectiles = Object.FindObjectsByType<TowerProjectile>(FindObjectsSortMode.None); Check(projectiles.Length > 0, "Archer actually launches a pooled projectile before pausing");
        float cooldown = Field<float>(attack, "attackTimer"), abilityTime = Field<float>(ability, "abilityTimer"); int spawned = wave.SpawnedThisWave; var positions = projectiles.Select(p => p.transform.position).ToArray(); real = stats.ElapsedRealTime; scaled = stats.ElapsedGameTime;
        var moving = spawner.SpawnEnemy(); var before = moving.transform.position; foreach (var x in Wait(.55f)) yield return x;
        Check(moving.transform.position == before && wave.SpawnedThisWave == spawned && wave.CurrentState == WaveState.Spawning, "Pause freezes live enemy movement and the existing spawn interval");
        Check(Field<float>(attack, "attackTimer") == cooldown && projectiles.Select((p, i) => p.transform.position == positions[i]).All(v => v), "Pause freezes attack cooldown and live projectile positions");
        Check(Field<float>(ability, "abilityTimer") == abilityTime && commands == 0 && slow.IsSlowed, "Pause freezes boss ability timer and Frost expiry");
        Check(stats.ElapsedRealTime == real && stats.ElapsedGameTime == scaled, "Both statistics clocks exclude paused wall-clock duration");
        Check(Find<BossHUD>().BoundHealth == king.GetComponent<EnemyHealth>() && !Field<Button>(Find<WaveHUD>(), "startWaveButton").interactable, "Existing boss HUD and wave Start button remain correct during pause");
        game.Resume(); foreach (var x in Wait(.95f)) yield return x;
        Check(wave.SpawnedThisWave == 2 && wave.CurrentState == WaveState.Clearing && moving.transform.position != before && commands > 0 && !slow.IsSlowed, "Resume continues same wave, movement, boss timer and Frost duration"); attack.enabled = false; ClearEnemies(); foreach (var x in Wait(.1f)) yield return x;
        game.Pause(); float countdown = wave.BuildTimeRemaining; foreach (var x in Wait(.2f)) yield return x; Check(wave.IsBuildPhase && wave.BuildTimeRemaining == countdown, "Pause freezes next build countdown without resetting it");
        int beforeConfirm = gold.CurrentGold; foreach (var x in Click(Button("pauseRestartButton"))) yield return x; Check(ui.IsConfirming && game.IsPaused, "Active Restart opens confirmation"); foreach (var x in Click(Button("cancelButton"))) yield return x; Check(!ui.IsConfirming && game.IsPaused && gold.CurrentGold == beforeConfirm, "Cancel Restart keeps current expedition/resources");
        foreach (var x in Click(Button("pauseRestartButton"))) yield return x; var previous = game; var oldMeshes = OwnedMeshes(); int oldSeed = map.CurrentSeed;
        foreach (var x in Click(Button("confirmButton"))) yield return x; foreach (var x in ReloadWait(previous, oldMeshes, "Confirmed active restart")) yield return x; Check(map.CurrentSeed != oldSeed, "Random-seed actual restart creates a new expedition seed");
        // Real victory, then actual results button restart. No state injection.
        var terminalSite = ValidSite(archer); TowerInstance terminalTower = null; placement.TowerConstructed += t => terminalTower = t; Call(placement, "PlaceTower", terminalSite); placement.CancelPlacement(); terminalTower.GetComponent<TowerAttack>().enabled = false;
        ShortWaves(2); int notifiedGold = -1; game.OnStateChanged += s => notifiedGold = gold.CurrentGold;
        for (int i = 0; i < 2; i++) { Check(wave.StartNextWave(), "Results fixture starts real wave" + (i + 1)); foreach (var x in Wait(.04f)) yield return x; ClearEnemies(); foreach (var x in Wait(.08f)) yield return x; }
        foreach (var x in Wait(.25f)) yield return x; Check(game.CurrentState == GameState.Victory && notifiedGold == gold.CurrentGold && gold.CurrentGold == 284, "Real final reward included before Victory and displayed gold284 after paid construction"); Results(GameState.Victory);
        int terminalGold = gold.CurrentGold; Check(!terminalTower.TryUpgrade() && !terminalTower.TrySell() && gold.CurrentGold == terminalGold, "Terminal guards reject upgrade/sell without spending/refunding"); placement.BeginPlacement(archer); selection.Select(terminalTower); Check(!placement.IsPlacing && selection.SelectedTower == null, "Terminal overlay also blocks placement/selection through their public APIs");
        Check(Field<CanvasGroup>(ui, "modalFade").alpha == 1 && Field<ExpeditionEmblem>(ui, "emblem").transform.localScale == Vector3.one, "Results fade and trophy entrance finish at zero time scale");
        foreach (var x in Capture("Victory-1920x1080")) yield return x;
        Resolution(2560, 1440); foreach (var x in Wait(.3f)) yield return x; Check(Camera.main.pixelWidth == 2560 && Camera.main.pixelHeight == 1440, "Game camera actually renders2560x1440"); Layout("2560x1440"); foreach (var x in Capture("Victory-2560x1440")) yield return x;
        previous = game; oldMeshes = OwnedMeshes(); foreach (var x in Click(Button("resultRestartButton"))) yield return x; foreach (var x in ReloadWait(previous, oldMeshes, "Victory button restart")) yield return x;
        // Real fatal Titan escape, includes the final boss and final enemy in displayed statistics.
        Check(wave.StartNextWave(), "Defeat fixture starts actual wave"); var titanDef = AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset").GetBoss(20); var titan = spawner.SpawnBoss(titanDef, EnemyDifficulty.Calculate(titanDef.EnemyData, 20), null); var path = Find<WaypointPath>(); titan.transform.position = Vector3.MoveTowards(path.GetWaypoint(path.Count - 1), path.GetWaypoint(path.Count - 2), .005f); Field(titan, "waypointIndex", path.Count - 1); Field(titan, "distanceTravelled", path.TotalLength - .005f);
        foreach (var x in Wait(.3f)) yield return x; Check(game.CurrentState == GameState.Defeat && castle.CurrentHealth == 0 && stats.TotalEscaped == 1 && stats.BossesEscaped == 1, "Real Titan escape defeats full20HP castle and results include final escaped boss"); Results(GameState.Defeat); foreach (var x in Capture("Defeat-2560x1440")) yield return x;
        foreach (var x in Key(UnityEngine.InputSystem.Key.P)) yield return x; foreach (var x in Key(UnityEngine.InputSystem.Key.F2)) yield return x; Check(game.CurrentState == GameState.Defeat && Time.timeScale == 0 && ui.IsShowingResults, "Keyboard pause/speed cannot replace or resume terminal results");
        previous = game; oldMeshes = OwnedMeshes(); foreach (var x in Key(UnityEngine.InputSystem.Key.R)) yield return x; foreach (var x in ReloadWait(previous, oldMeshes, "Defeat R restart")) yield return x;
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "No missing scripts after all UI, pooling and restart exercises");
    }
}
