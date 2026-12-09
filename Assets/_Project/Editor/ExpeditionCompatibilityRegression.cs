using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

// Runs existing opt-in suites sequentially. Each suite retains its own assertions and runtime fixtures.
[InitializeOnLoad]
public static class ExpeditionCompatibilityRegression
{
    const string Active = "M193.Compatibility", Index = "M193.CompatibilityIndex", Report = "Library/M19.3-Compatibility.txt";
    static readonly string[] Commands = {
        "Run Earlier Management Regression (Authored Map)", "Run Earlier Combat Regression (Authored Map)",
        "Run Earlier Enemy Regression (Authored Map)", "Run Earlier Boss Regression (Authored Map)", "Run Theme Regression" };
    static readonly string[] Reports = { "Library/Milestone13Regression.txt", "Library/Part12.5Regression.txt", "Library/M16.3-VisualRegression.txt", "Library/M17.3-BossRegression.txt", "Library/M18.3-Regression.txt" };
    static ExpeditionCompatibilityRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 19.3/Run Earlier Compatibility Suites")]
    static void Run() { Begin(false); }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 19.3/Run Management Boss and Theme Checks")]
    static void Focused() { Begin(true); }
    static void Begin(bool focused)
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/_Project/Scenes/GameScene.unity") throw new Exception("Save GameScene in Edit Mode first.");
        File.WriteAllText(Report, "Milestone19.3 executed earlier compatibility suites\n"); SessionState.SetBool("M193.CompatibilityFocused", focused); SessionState.SetBool(Active, true); SessionState.SetInt(Index, 0); StartNext();
    }
    static void State(PlayModeStateChange state)
    {
        if (SessionState.GetBool(Active, false))
        {
            if (state == PlayModeStateChange.EnteredPlayMode) { ExpeditionRegressionInputScope.Begin(); EditorApplication.update += Drive; }
            if (state == PlayModeStateChange.ExitingPlayMode) { ExpeditionRegressionInputScope.End(); EditorApplication.update -= Drive; }
        }
        if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Active, false)) return;
        EditorApplication.delayCall += AfterSuite;
    }
    static void Drive() { EditorApplication.QueuePlayerLoopUpdate(); }
    static void AfterSuite()
    {
        int i = SessionState.GetInt(Index, 0);
        // The theme suite owns nine successive Play Mode sessions, not just one.
        if (i == 4 && SessionState.GetBool("M183.Active", false)) return;
        string source = Reports[i];
        if (File.Exists(source))
        {
            File.Copy(source, "Library/M19.3-Compatibility-" + i + ".txt", true);
            var lines = File.ReadAllLines(source); File.AppendAllText(Report, Commands[i] + ": " + lines.Count(l => l.StartsWith("PASS ")) + " passed, " + lines.Count(l => l.StartsWith("FAIL ")) + " failed\n");
        }
        else File.AppendAllText(Report, "FAIL Missing suite report " + source + "\n");
        int next = SessionState.GetBool("M193.CompatibilityFocused", false) && i == 0 ? 3 : i + 1;
        SessionState.SetInt(Index, next);
        if (next < Commands.Length) EditorApplication.delayCall += StartNext;
        else
        {
            SessionState.SetBool(Active, false);
            string summary = "Milestone19.3 executed earlier compatibility suites (latest completed run of each)\n";
            for (int j = 0; j < Commands.Length; j++)
            {
                string path = "Library/M19.3-Compatibility-" + j + ".txt";
                if (!File.Exists(path)) { summary += "NOT RUN " + Commands[j] + "\n"; continue; }
                var lines = File.ReadAllLines(path); summary += Commands[j] + ": " + lines.Count(l => l.StartsWith("PASS ")) + " passed, " + lines.Count(l => l.StartsWith("FAIL ")) + " failed\n";
            }
            File.WriteAllText(Report, summary); Debug.Log("M19.3 earlier compatibility suites finished; see " + Report);
        }
    }
    static void StartNext()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity", OpenSceneMode.Single);
        string command = "Tools/ExpeditionDefenders/Milestone 18.3/" + Commands[SessionState.GetInt(Index, 0)];
        if (!EditorApplication.ExecuteMenuItem(command)) { SessionState.SetBool(Active, false); throw new Exception("Missing regression command " + command); }
    }
}

// A transient settings copy makes synthetic input deterministic without saving project settings.
static class ExpeditionRegressionInputScope
{
    static InputSettings original, temporary;
    static bool background;
    public static void Begin()
    {
        original = InputSystem.settings; temporary = UnityEngine.Object.Instantiate(original);
        temporary.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        temporary.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = temporary; background = Application.runInBackground; Application.runInBackground = true;
    }
    public static void End()
    {
        if (original != null) InputSystem.settings = original;
        if (temporary != null) UnityEngine.Object.DestroyImmediate(temporary);
        original = temporary = null; Application.runInBackground = background;
    }
}
