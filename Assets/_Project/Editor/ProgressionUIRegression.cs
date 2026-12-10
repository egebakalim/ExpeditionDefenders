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
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Focused integration fixtures. The development save is never moved, reset or used as test data.
[InitializeOnLoad]
public static partial class ProgressionUIRegression
{
    const string Active = "M2425.Active", Phase = "M2425.Phase", Isolated = "ExpeditionDefenders.IsolatedSaveDirectory";
    const string Report = "Library/M24-25-Regression.txt", MainPath = "Assets/_Project/Scenes/MainMenu.unity", GamePath = "Assets/_Project/Scenes/GameScene.unity";
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly string[] AudioKeys = { "Audio.Master", "Audio.Music", "Audio.SFX", "Audio.UI" };
    static IEnumerator routine;
    static double deadline;
    static bool expectedSaveError;
    static EditorWindow gameView;
    static UnityEngine.InputSystem.Mouse virtualMouse, originalMouse;
    static Keyboard virtualKeyboard, originalKeyboard;
    static bool mouseWasEnabled, keyboardWasEnabled;
    static readonly List<Object> temporary = new List<Object>();
    static ProgressionUIRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestones 24-25/Run Focused Progression UI Regression")]
    static void Run() { Begin(false); }
    [MenuItem("Tools/ExpeditionDefenders/Milestones 24-25/Open Isolated Interactive Preview")]
    static void Preview() { Begin(true); }
    static void Begin(bool preview)
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || (scene.path != MainPath && scene.path != GamePath)) throw new Exception("Open a saved gameplay/menu scene in Edit Mode before testing.");
        string root = Path.GetFullPath("Library/M24-25-Isolated-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        SessionState.SetString("M2425.Root", root); SessionState.SetString("M2425.OriginalScene", scene.path); SessionState.SetString(Isolated, Path.Combine(root, "fresh"));
        SessionState.SetBool("M2425.Preview", preview);
        if (preview) { Directory.CreateDirectory(Path.Combine(root, "fresh")); var data = ProgressionSaveData.CreateDefault(); data.crystals = 300; File.WriteAllText(Path.Combine(root, "fresh", "progression.editor.json"), JsonUtility.ToJson(data, true)); }
        foreach (string key in AudioKeys) { SessionState.SetBool("M2425.Had." + key, PlayerPrefs.HasKey(key)); SessionState.SetFloat("M2425.Value." + key, PlayerPrefs.GetFloat(key)); }
        if (!preview) File.WriteAllText(Report, "Milestones24-25 actual Unity Play Mode focused integration\nIsolated fixtures: " + root + "\n");
        SessionState.SetBool("M2425.Abort", false); expectedSaveError = false;
        SessionState.SetBool(Active, true); SessionState.SetInt(Phase, 0); EditorSceneManager.OpenScene(MainPath); EditorApplication.isPlaying = true;
    }
    static void State(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (SessionState.GetBool("M2425.Preview", false))
        {
            if (state == PlayModeStateChange.EnteredPlayMode) { ExpeditionRegressionInputScope.Begin(); gameView = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")); gameView.Focus(); EditorApplication.update += PreviewTick; }
            if (state == PlayModeStateChange.ExitingPlayMode) { ExpeditionRegressionInputScope.End(); EditorApplication.update -= PreviewTick; }
            if (state == PlayModeStateChange.EnteredEditMode) { SessionState.SetBool("M2425.Preview", false); Finish(true); }
            return;
        }
        if (state == PlayModeStateChange.EnteredPlayMode)
        { BeginInput(); deadline = EditorApplication.timeSinceStartup + 420; Application.logMessageReceived += Log; routine = Test(SessionState.GetInt(Phase, 0)); EditorApplication.update += Tick; }
        if (state == PlayModeStateChange.ExitingPlayMode)
        { EndInput(); routine = null; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; }
        if (state != PlayModeStateChange.EnteredEditMode) return;
        if (SessionState.GetBool("M2425.Abort", false)) { Finish(); return; }
        int next = SessionState.GetInt(Phase, 0) + 1; SessionState.SetInt(Phase, next);
        if (next <= 2)
        {
            if (next == 1)
            {
                string path = Path.Combine(SessionState.GetString("M2425.Root", ""), "funded"); Directory.CreateDirectory(path);
                var data = ProgressionSaveData.CreateDefault(); data.crystals = 300; File.WriteAllText(Path.Combine(path, "progression.editor.json"), JsonUtility.ToJson(data, true)); SessionState.SetString(Isolated, path);
            }
            if (next == 2) SessionState.SetString(Isolated, Path.Combine(SessionState.GetString("M2425.Root", ""), "funded"));
            EditorSceneManager.OpenScene(next == 1 ? GamePath : MainPath); EditorApplication.delayCall += () => EditorApplication.isPlaying = true; return;
        }
        Finish();
    }
    static void PreviewTick() { EditorApplication.QueuePlayerLoopUpdate(); if (gameView != null) gameView.Repaint(); }
    static void Finish(bool preview = false)
    {
        SessionState.SetBool(Active, false); SessionState.EraseString(Isolated);
        foreach (string key in AudioKeys) { if (SessionState.GetBool("M2425.Had." + key, false)) PlayerPrefs.SetFloat(key, SessionState.GetFloat("M2425.Value." + key, 0)); else PlayerPrefs.DeleteKey(key); } PlayerPrefs.Save();
        RestoreResolution(); EditorSceneManager.OpenScene(SessionState.GetString("M2425.OriginalScene", MainPath), OpenSceneMode.Single);
        if (preview) { Debug.Log("Isolated preview ended; development save routing and original audio preferences restored."); return; }
        int pass = File.ReadLines(Report).Count(l => l.StartsWith("PASS ")), fail = File.ReadLines(Report).Count(l => l.StartsWith("FAIL "));
        File.AppendAllText(Report, $"RESULT: {pass} passed, {fail} failures\n"); Debug.Log($"Milestones24-25 focused regression finished: {pass} passed, {fail} failures.");
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        if (gameView != null) gameView.Repaint();
        try { if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Focused progression regression timeout"); if (routine.MoveNext()) return; }
        catch (Exception e) { Check(false, "UNEXPECTED " + e); SessionState.SetBool("M2425.Abort", true); expectedSaveError = false; }
        foreach (var item in temporary) if (item != null) Object.DestroyImmediate(item); temporary.Clear();
        routine = null; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; EditorApplication.isPlaying = false;
    }
    static void Log(string message, string trace, LogType type)
    {
        if (expectedSaveError && message.StartsWith("Expedition result NOT saved.")) { Check(true, "Expected settlement write failure was reported without a runtime exception"); return; }
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Check(false, "RUNTIME " + message + " " + trace);
    }
    static void Check(bool pass, string text) => File.AppendAllText(Report, (pass ? "PASS " : "FAIL ") + text + "\n");
    static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();
    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Flags).GetValue(o);
    static void Field(object o, string name, object value) => o.GetType().GetField(name, Flags).SetValue(o, value);
    static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Flags).Invoke(o, args);
    static Button Button(object owner, string name) => Field<Button>(owner, name);
    static IEnumerable Wait(float seconds)
    { double end = EditorApplication.timeSinceStartup + seconds; while (EditorApplication.timeSinceStartup < end) yield return null; }
    static IEnumerable Frames(int count = 3)
    { int start = Time.frameCount; while (Time.frameCount - start < count) yield return null; }
    static IEnumerable Until(Func<bool> predicate, string reason, float timeout = 10)
    { double end = EditorApplication.timeSinceStartup + timeout; while (!predicate() && EditorApplication.timeSinceStartup < end) yield return null; if (!predicate()) throw new Exception("Timed out: " + reason); foreach (var x in Frames()) yield return x; }
    static Vector2 Point(Button button)
    { var rect = button.GetComponent<RectTransform>(); return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)); }
    static void Mouse(Vector2 p, bool down = false) => InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, new MouseState { position = p, buttons = (ushort)(down ? 1 : 0) });
    static IEnumerable Click(Button button) { foreach (var x in Click(Point(button))) yield return x; }
    static IEnumerable Click(Vector2 point)
    { Mouse(point); foreach (var x in Frames(2)) yield return x; Mouse(point, true); foreach (var x in Frames(4)) yield return x; Mouse(point); foreach (var x in Frames(4)) yield return x; }
    static IEnumerable Key(Key key)
    { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key)); foreach (var x in Frames()) yield return x; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); foreach (var x in Frames()) yield return x; }
    static ProgressionSaveData Snapshot()
    { if (!ProgressionSaveSystem.TryGetSnapshot(out var data, out string error)) throw new Exception(error); return data; }
    static ProgressionSaveData Disk() => JsonUtility.FromJson<ProgressionSaveData>(File.ReadAllText(ProgressionSaveSystem.SavePath));
    static IEnumerable Capture(string name)
    { Canvas.ForceUpdateCanvases(); if (gameView != null) gameView.Repaint(); foreach (var x in Wait(.2f)) yield return x; ScreenCapture.CaptureScreenshot("Library/M24-25-" + name + ".png"); foreach (var x in Wait(.3f)) yield return x; }
    static void BeginInput()
    {
        ExpeditionRegressionInputScope.Begin();
        originalMouse = UnityEngine.InputSystem.Mouse.current; originalKeyboard = Keyboard.current;
        mouseWasEnabled = originalMouse != null && originalMouse.enabled; keyboardWasEnabled = originalKeyboard != null && originalKeyboard.enabled;
        if (mouseWasEnabled) InputSystem.DisableDevice(originalMouse); if (keyboardWasEnabled) InputSystem.DisableDevice(originalKeyboard);
        virtualMouse = InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("Progression test mouse"); virtualKeyboard = InputSystem.AddDevice<Keyboard>("Progression test keyboard"); virtualMouse.MakeCurrent(); virtualKeyboard.MakeCurrent();
        gameView = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")); gameView.Focus();
    }
    static void EndInput()
    {
        if (virtualMouse != null && virtualMouse.added) InputSystem.RemoveDevice(virtualMouse); if (virtualKeyboard != null && virtualKeyboard.added) InputSystem.RemoveDevice(virtualKeyboard);
        if (mouseWasEnabled && originalMouse != null && originalMouse.added) InputSystem.EnableDevice(originalMouse); if (keyboardWasEnabled && originalKeyboard != null && originalKeyboard.added) InputSystem.EnableDevice(originalKeyboard);
        virtualMouse = null; virtualKeyboard = null; gameView = null; ExpeditionRegressionInputScope.End();
    }
    static void Services(string context)
    {
        Check(Object.FindObjectsByType<AudioManager>(FindObjectsSortMode.None).Length == 1 && AudioManager.Instance != null && AudioManager.Instance.HasLoadedVolumeSettings, context + ": one initialized persistent AudioManager");
        Check(AudioManager.Instance.GetComponentsInChildren<AudioSource>().Length == 18 && Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 1, context + ": original16-source SFX pool plus music/UI and one listener");
        Check(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1 && EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() != null, context + ": one Input System EventSystem");
        var input = EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        Check(input.point != null && input.leftClick != null && input.move != null && input.submit != null && input.point.action.enabled && input.leftClick.action.enabled, context + ": pointer/click/navigation actions are assigned and enabled");
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), context + ": no missing scripts");
    }
    static void ColdCache()
    { FieldStatic("current", null); FieldStatic("loadedFromBackup", false); }
    static void FieldStatic(string name, object value) => typeof(ProgressionSaveSystem).GetField(name, BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, value);
    static string Root => SessionState.GetString("M2425.Root", "");
    static void SetDirectory(string path, bool cold = false) { SessionState.SetString(Isolated, path); if (cold) ColdCache(); }
    static TowerData Data(string kind) => AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_" + kind + ".asset");
    static IEnumerator Test(int phase)
    {
        foreach (var x in Frames(4)) yield return x;
        File.AppendAllText(Report, "PHASE " + phase + "\n");
        Check(ProgressionSaveSystem.SavePath.StartsWith(Root, StringComparison.Ordinal) && ProgressionSaveSystem.SavePath.EndsWith("progression.editor.json"), "All test progression IO uses isolated Editor files, never development or standalone saves");
        Services("Phase" + phase + " startup");
        if (phase == 0) { var test = FreshMenuAndOwnership(); while (test.MoveNext()) yield return test.Current; }
        else if (phase == 1) { var test = SummoningAndGameplay(); while (test.MoveNext()) yield return test.Current; }
        else { var test = PersistenceAndFailureCases(); while (test.MoveNext()) yield return test.Current; }
    }
    static IEnumerator FreshMenuAndOwnership()
    {
        var menu = Find<MainMenuUI>(); var save = Snapshot();
        Check(menu != null && SceneManager.GetActiveScene().buildIndex == 0 && EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).Take(2).SequenceEqual(new[] { MainPath, GamePath }), "MainMenu is first build scene and GameScene follows");
        Check(save.crystals == 0 && save.unlockedTowerIds.SequenceEqual(new[] { "archer", "cannon", "frost" }) && save.expeditionsCompleted == 0, "Fresh valid save owns exactly three starters with no crystals or invented statistics");
        Resolution(1920, 1080); foreach (var x in Frames(6)) yield return x; Layout("MainMenu1920"); foreach (var x in Capture("MainMenu-1920x1080")) yield return x;
        foreach (var x in Click(Button(menu, "collectionButton"))) yield return x;
        Check(menu.CurrentPage == "Collection", "Collection navigation opens the scene-authored screen");
        var cards = Object.FindObjectsByType<TowerCardUI>(FindObjectsSortMode.None); Check(cards.Length == 6, "All six collection cards are present");
        foreach (var card in cards)
        {
            var data = card.Data; bool owned = save.unlockedTowerIds.Contains(data.TowerId);
            Check(Field<TMP_Text>(card, "title").text == data.TowerName && Field<TMP_Text>(card, "cost").text == data.Cost + " GOLD" && Field<TMP_Text>(card, "stats").text == TowerPresentation.Stats(data, 1), data.TowerName + ": title/cost/base stats read from actual data");
            Check(Field<TMP_Text>(card, "ownership").text == (owned ? "OWNED" : "LOCKED") && Field<TMP_Text>(card, "level2").text.Contains(data.TryGetLevel(2, out var level2) ? level2.Cost.ToString() : "") && Field<TMP_Text>(card, "level3").text.Contains(data.TryGetLevel(3, out var level3) ? level3.Cost.ToString() : ""), data.TowerName + ": real ownership and upgrade prices shown");
            Check(!string.IsNullOrEmpty(Field<TMP_Text>(card, "mechanic").text), data.TowerName + ": mechanic is inspectable while locked or owned");
        }
        Check(Snapshot().unlockedTowerIds.Count == 3 && Disk().unlockedTowerIds.Count == 3, "Opening collection grants no unlocks");
        foreach (var x in Capture("Collection-1920x1080")) yield return x;
        Resolution(2560, 1440); foreach (var x in Frames(6)) yield return x; Layout("Collection2560x1440"); foreach (var x in Capture("Collection-2560x1440")) yield return x;
        foreach (var x in Click(Button(menu, "statisticsButton"))) yield return x; var stats = Find<LifetimeStatisticsUI>();
        Check(Field<TMP_Text[]>(stats, "values")[3].text == "0%" && Field<TMP_Text[]>(stats, "values")[0].text == "0", "Zero-expedition lifetime statistics handle win rate safely");
        foreach (var x in Click(Button(menu, "summoningButton"))) yield return x; var summon = Find<TowerSummoningUI>();
        Check(!Button(summon, "summonButton").interactable && Field<TMP_Text>(summon, "status").text.Contains("100 more") && Field<TMP_Text[]>(summon, "odds").All(t => t.text.Contains("33.3")), "Insufficient funds disable summoning and all three current equal odds are displayed");
        int crystals = Snapshot().crystals; Button(summon, "summonButton").onClick.Invoke(); Check(Snapshot().crystals == crystals && !summon.IsRevealing, "Disabled summon performs no transaction or false reveal");
        Resolution(2560, 1600); foreach (var x in Frames(6)) yield return x; Layout("Summoning2560x1600"); foreach (var x in Capture("Summoning-2560x1600")) yield return x;
        float[] expected = { AudioManager.Instance.MasterVolume, AudioManager.Instance.MusicVolume, AudioManager.Instance.SFXVolume, AudioManager.Instance.UIVolume };
        foreach (var x in Click(Button(menu, "settingsButton"))) yield return x; var settings = Find<AudioSettingsUI>(); foreach (var x in Until(() => settings.IsReady, "settings startup")) yield return x;
        string[] fields = { "master", "music", "sfx", "ui" };
        for (int i = 0; i < fields.Length; i++) Check(Mathf.Approximately(Field<Slider>(settings, fields[i]).value, expected[i]) && Mathf.Approximately(PlayerPrefs.GetFloat(AudioKeys[i]), expected[i]), fields[i] + " slider initializes from loaded AudioManager preferences without overwriting saved values");
        float[] values = { .37f, .28f, .56f, .64f }; for (int i = 0; i < fields.Length; i++) Field<Slider>(settings, fields[i]).value = values[i];
        Check(Mathf.Approximately(AudioManager.Instance.MasterVolume, .37f) && Mathf.Approximately(AudioManager.Instance.MusicVolume, .28f) && Mathf.Approximately(AudioManager.Instance.SFXVolume, .56f) && Mathf.Approximately(AudioManager.Instance.UIVolume, .64f), "All four slider callbacks update authoritative volumes");
        for (int i = 0; i < fields.Length; i++) Check(Mathf.Approximately(PlayerPrefs.GetFloat(AudioKeys[i]), values[i]), fields[i] + " volume is persisted");
        foreach (var x in Capture("MainMenu-Settings-2560x1600")) yield return x; foreach (var x in Click(Button(settings, "closeButton"))) yield return x; Check(menu.CurrentPage == "Home", "Settings Done returns to camp");
        foreach (var x in Click(Button(menu, "startButton"))) yield return x; foreach (var x in Until(() => Find<GameManager>() != null, "start expedition")) yield return x;
        Services("Start Expedition"); Check(SceneManager.GetActiveScene().buildIndex == 1 && Find<GameManager>().SelectedSpeed == 1 && Time.timeScale == 1, "Start Expedition loads GameScene at its new index1 in Playing1x");
        var game = Find<GameManager>(); var placement = Find<TowerPlacement>(); var gold = Find<GoldManager>(); var construction = Find<TowerConstructionUI>();
        var choices = Field<TowerChoiceUI[]>(construction, "choices");
        Check(choices.Length == 6 && choices.Select(c => c.Data.TowerId).SequenceEqual(TowerPresentation.Ids), "Gameplay construction HUD displays all six configured towers in shortcut order");
        for (int i = 3; i < choices.Length; i++)
        {
            foreach (var x in Key((UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + i))) yield return x;
            Check(!placement.IsPlacing && !Button(choices[i], "button").interactable && Field<TMP_Text>(choices[i], "state").text == "LOCKED", choices[i].Data.TowerName + ": locked keyboard shortcut and HUD construction are rejected");
            Button(choices[i], "button").onClick.Invoke(); Check(!placement.IsPlacing && gold.CurrentGold == 350, choices[i].Data.TowerName + ": disabled UI cannot bypass placement ownership or spend gold");
            placement.BeginPlacement(choices[i].Data); Check(!placement.IsPlacing, choices[i].Data.TowerName + ": direct placement API retains authoritative ownership validation");
        }
        foreach (var x in Capture("Construction-Locked-2560x1600")) yield return x;
        foreach (var x in Key(UnityEngine.InputSystem.Key.P)) yield return x; var menus = Find<ExpeditionMenuUI>(); foreach (var x in Wait(.25f)) yield return x;
        foreach (var x in Click(Button(menus, "pauseMainMenuButton"))) yield return x; Check(menus.IsConfirming && game.IsPaused, "Active Return to Main Menu requires confirmation");
        foreach (var x in Click(Button(menus, "cancelButton"))) yield return x; Check(Find<GameManager>() == game && game.IsPaused, "Cancel abandonment keeps the active expedition");
        foreach (var x in Click(Button(menus, "pauseMainMenuButton"))) yield return x; foreach (var x in Click(Button(menus, "confirmButton"))) yield return x; foreach (var x in Until(() => Find<MainMenuUI>() != null, "confirmed abandonment")) yield return x;
        Check(game == null && Snapshot().expeditionsCompleted == 0 && Snapshot().crystals == 0 && Time.timeScale == 1, "Confirmed abandonment cleans gameplay, grants no victory reward and records no defeat"); Services("Return from active expedition");
    }

}
