using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static partial class GameAudioRegression
{
    const string Active = "M283.Active", Report = "Library/M28.3-Regression.txt", Isolated = "ExpeditionDefenders.IsolatedSaveDirectory";
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly string[] Keys = { "Audio.Master", "Audio.Music", "Audio.SFX", "Audio.UI" };
    static IEnumerator routine;
    static EditorWindow view;
    static double deadline;
    static AudioManager audio;
    static GameManager game;
    static GoldManager gold;
    static EnemySpawner spawner;
    static TowerPlacement placement;
    static GameAudioRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 28.3/Run Focused Audio Regression")]
    public static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || (scene.name != "MainMenu" && scene.name != "GameScene")) throw new Exception("Open saved MainMenu/GameScene in Edit Mode.");
        var catalog = AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(GameAudioBuilder.CatalogPath); if (catalog == null) throw new Exception("Run audio authoring first.");
        string root = Path.GetFullPath("Library/M28.3-Isolated-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        var save = ProgressionSaveData.CreateDefault(); save.crystals = 300; File.WriteAllText(Path.Combine(root, "progression.editor.json"), JsonUtility.ToJson(save, true));
        SessionState.SetString(Isolated, root); SessionState.SetString("M283.Restore", scene.path);
        foreach (string key in Keys) { SessionState.SetBool("M283.Had." + key, PlayerPrefs.HasKey(key)); SessionState.SetFloat("M283.Value." + key, PlayerPrefs.GetFloat(key)); }
        SessionState.SetBool(Active, true); SessionState.SetBool("M283.Abort", false); SessionState.SetInt("M283.Phase", 0);
        File.WriteAllText(Report, "Milestone28.3 actual Unity Play Mode audio regression\nIsolated saves: " + root + "\nNo subjective listening assessment.\n");
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity"); EditorApplication.isPlaying = true;
    }
    static void State(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            ExpeditionRegressionInputScope.Begin(); view = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")); view.Focus();
            deadline = EditorApplication.timeSinceStartup + 240; routine = Test(SessionState.GetInt("M283.Phase", 0)); Application.logMessageReceived += Log; EditorApplication.update += Tick;
        }
        if (state == PlayModeStateChange.ExitingPlayMode) { ExpeditionRegressionInputScope.End(); Application.logMessageReceived -= Log; EditorApplication.update -= Tick; routine = null; }
        if (state != PlayModeStateChange.EnteredEditMode) return;
        int phase = SessionState.GetInt("M283.Phase", 0);
        if (phase == 0 && !SessionState.GetBool("M283.Abort", false)) { SessionState.SetInt("M283.Phase", 1); EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity"); EditorApplication.delayCall += () => EditorApplication.isPlaying = true; return; }
        SessionState.SetBool(Active, false); SessionState.EraseString(Isolated);
        foreach (string key in Keys) { if (SessionState.GetBool("M283.Had." + key, false)) PlayerPrefs.SetFloat(key, SessionState.GetFloat("M283.Value." + key, 0)); else PlayerPrefs.DeleteKey(key); } PlayerPrefs.Save();
        EditorSceneManager.OpenScene(SessionState.GetString("M283.Restore", "Assets/_Project/Scenes/MainMenu.unity"));
        int pass = File.ReadLines(Report).Count(l => l.StartsWith("PASS ")), fail = File.ReadLines(Report).Count(l => l.StartsWith("FAIL "));
        File.AppendAllText(Report, $"RESULT: {pass} passed, {fail} failures\n"); Debug.Log($"M28.3 audio regression: {pass} passed, {fail} failures.");
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate(); if (view != null) view.Repaint();
        try { if (!SessionState.GetBool("M283.Abort", false)) { if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Audio regression timeout"); if (routine.MoveNext()) return; } }
        catch (Exception e) { Check(false, "UNEXPECTED " + e); SessionState.SetBool("M283.Abort", true); }
        routine = null; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; EditorApplication.isPlaying = false;
    }
    static void Log(string message, string trace, LogType type)
    { if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) { Check(false, "RUNTIME " + message + " " + trace); SessionState.SetBool("M283.Abort", true); } }
    static void Check(bool value, string why) => File.AppendAllText(Report, (value ? "PASS " : "FAIL ") + why + "\n");
    static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();
    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Flags).GetValue(o);
    static void Field(object o, string name, object value) => o.GetType().GetField(name, Flags).SetValue(o, value);
    static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Flags).Invoke(o, args);
    static IEnumerable Frames(int n = 3) { int end = Time.frameCount + n; while (Time.frameCount < end) yield return null; }
    static IEnumerable Wait(float seconds) { double end = EditorApplication.timeSinceStartup + seconds; while (EditorApplication.timeSinceStartup < end) yield return null; }
    static IEnumerable Until(Func<bool> condition, string why, float timeout = 6)
    { double end = EditorApplication.timeSinceStartup + timeout; while (!condition() && EditorApplication.timeSinceStartup < end) yield return null; if (!condition()) throw new Exception("Timed out: " + why); }
    static Button Button(object owner, string name) => Field<Button>(owner, name);
    static void Click(object owner, string name) { var b = Button(owner, name); if (!b.interactable) throw new Exception("Disabled button: " + name); b.onClick.Invoke(); }
    static void Services(string context)
    {
        Check(Object.FindObjectsByType<AudioManager>(FindObjectsSortMode.None).Length == 1, context + ": one persistent AudioManager");
        var sources = audio.GetComponentsInChildren<AudioSource>(); Check(sources.Length == 18 && audio.VoiceCapacity == 16, context + ": bounded18 sources/16 SFX voices");
        Check(sources.All(s => s.outputAudioMixerGroup != null && s.spatialBlend == 0 && !s.playOnAwake), context + ": correct nonspatial source configuration");
        Check(Field<AudioSource>(audio, "musicSource").outputAudioMixerGroup.name == "Music" && Field<AudioSource>(audio, "uiSource").outputAudioMixerGroup.name == "UI" && Field<AudioSource[]>(audio, "sfxSources").All(s => s.outputAudioMixerGroup.name == "SFX"), context + ": mixer routing");
    }
    static IEnumerator Test(int phase)
    {
        foreach (var x in Frames(8)) yield return x; audio = AudioManager.Instance;
        if (phase == 1)
        {
            Check(audio.Catalog != null && audio.DesiredMusic == audio.Catalog.expeditionMusic, "Direct cold GameScene start has catalog and correct expedition music");
            Check(Mathf.Approximately(audio.MasterVolume, .37f) && Mathf.Approximately(audio.MusicVolume, .21f) && Mathf.Approximately(audio.SFXVolume, .43f) && Mathf.Approximately(audio.UIVolume, .64f), "All four volume preferences survive cold AudioManager initialization");
            Check(ProgressionSaveSystem.TryGetSnapshot(out var saved, out _) && saved.unlockedTowerIds.Count == 6, "Committed unlocks survive cold disk load in isolated fixture"); Services("Cold initialization"); yield break;
        }
        Services("Direct MainMenu start");
        Check(audio.DesiredMusic == audio.Catalog.menuMusic, "Menu selects Emerald Frontier");
        foreach (var cue in audio.Catalog.entries) Check(cue.clip != null && cue.clip.length > 0 && cue.clip.channels == 1, cue.cue + ": valid mono imported clip");
        Check(audio.Catalog.entries.Length == Enum.GetValues(typeof(AudioCue)).Length, "Every cue has a catalog entry");
        var music = Field<AudioSource>(audio, "musicSource"); int musicTime = music.timeSamples;
        var menu = Find<MainMenuUI>(); Click(menu, "collectionButton"); foreach (var x in Wait(.12f)) yield return x;
        Check(audio.PlayCount(AudioCue.UINavigate) == 1 && music.timeSamples > musicTime, "Panel navigation plays once without restarting menu music");
        Click(menu, "settingsButton"); foreach (var x in Frames()) yield return x; var settings = Find<AudioSettingsUI>();
        foreach (var x in Until(() => settings.IsReady, "settings initialization")) yield return x;
        string[] fields = { "master", "music", "sfx", "ui" }; float[] values = { .37f, .21f, .43f, .64f }; var mixer = Field<UnityEngine.Audio.AudioMixer>(audio, "audioMixer");
        for (int i = 0; i < fields.Length; i++)
        { Field<Slider>(settings, fields[i]).value = values[i]; Check(mixer.GetFloat(new[] { "MasterVolume", "MusicVolume", "SFXVolume", "UIVolume" }[i], out float db) && Mathf.Abs(db - 20 * Mathf.Log10(values[i])) < .01f, fields[i] + ": actual settings slider changes intended mixer parameter"); }
        Click(settings, "closeButton"); Click(menu, "summoningButton"); foreach (var x in Frames()) yield return x;
        var summon = Find<TowerSummoningUI>(); string goodDirectory = SessionState.GetString(Isolated, ""); string blocker = Path.Combine(goodDirectory, "not-a-directory"); File.WriteAllText(blocker, "fixture"); SessionState.SetString(Isolated, blocker);
        int anticipation = audio.PlayCount(AudioCue.SummonAnticipation), reveal = audio.PlayCount(AudioCue.UnlockReveal);
        Click(summon, "summonButton"); foreach (var x in Frames()) yield return x;
        Check(audio.PlayCount(AudioCue.UIFail) == 1 && audio.PlayCount(AudioCue.SummonAnticipation) == anticipation && audio.PlayCount(AudioCue.UnlockReveal) == reveal && !summon.IsRevealing, "Failed persistent transaction emits failure only, no anticipation/reveal");
        SessionState.SetString(Isolated, goodDirectory);
        for (int i = 0; i < 3; i++)
        {
            foreach (var x in Wait(.3f)) yield return x; Click(summon, "summonButton");
            Check(audio.PlayCount(AudioCue.SummonAnticipation) == anticipation + i + 1, "Saved summon " + (i + 1) + ": anticipation after commit");
            Check(ProgressionSaveSystem.TryGetSnapshot(out var wallet, out _) && wallet.unlockedTowerIds.Contains(summon.LastUnlockedTowerId) && JsonUtility.FromJson<ProgressionSaveData>(File.ReadAllText(ProgressionSaveSystem.SavePath)).unlockedTowerIds.Contains(summon.LastUnlockedTowerId), "Summon " + (i + 1) + ": reveal ID persisted");
            foreach (var x in Wait(1.35f)) yield return x;
            Check(audio.PlayCount(AudioCue.UnlockReveal) == reveal + i + 1, "Saved summon " + (i + 1) + ": one reveal cue"); Click(summon, "continueButton");
        }
        Click(menu, "homeButton"); Click(menu, "startButton"); foreach (var x in Frames(8)) yield return x;
        BindGame(); Services("Menu to expedition"); foreach (var x in Wait(.8f)) yield return x;
        Check(audio.CurrentMusic == audio.Catalog.expeditionMusic && music.pitch == 1, "Expedition track changes at normal pitch");
        foreach (var x in Gameplay()) yield return x;
    }
    static void BindGame()
    { game = Find<GameManager>(); gold = Find<GoldManager>(); spawner = Find<EnemySpawner>(); placement = Find<TowerPlacement>(); Field(Find<WaveManager>(), "buildPhaseDuration", 1000f); typeof(WaveManager).GetProperty("BuildTimeRemaining").SetValue(Find<WaveManager>(), 1000f); gold.AddGold(10000); }
}
