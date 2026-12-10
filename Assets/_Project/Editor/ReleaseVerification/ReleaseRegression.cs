using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Reuses the existing suites; the outer save isolation also protects older pre-progression tests.
[InitializeOnLoad]
public static class ReleaseRegression
{
    const string Active = "M2930.Regression", Root = "Library/M29-30", Isolation = "ExpeditionDefenders.IsolatedSaveDirectory";
    static readonly string[] FullCommands = {
        "Milestone 19.3/Run Earlier Compatibility Suites", "Milestone 19.3/Verify Victory and Defeat", "Milestone 19.3/Run UI and Restart Regression",
        "Milestones 24-25/Run Focused Progression UI Regression", "Milestones 26-27/Run Focused Presentation Regression", "Milestone 28.3/Run Focused Audio Regression" };
    static readonly string[] FullKeys = { "M193.Compatibility", "M193.Loop", "M193.UI", "M2425.Active", "M2627.Active", "M283.Active" };
    static readonly string[] FullReports = { "M19.3-Compatibility.txt", "M19.3-LoopRegression.txt", "M19.3-UIRegression.txt", "M24-25-Regression.txt", "M26-27-Regression.txt", "M28.3-Regression.txt" };
    static bool Affected => SessionState.GetBool("M2930.AffectedOnly", false);
    static readonly string[] AffectedCommands = { "Milestone 18.3/Run Earlier Combat Regression (Authored Map)", "Milestone 18.3/Run Earlier Enemy Regression (Authored Map)" };
    static readonly string[] AffectedKeys = { "TowerPolishRegression.Run", "M2930.Unused" };
    static readonly string[] AffectedReports = { "Part12.5Regression.txt", "M16.3-VisualRegression.txt" };
    static string[] Commands => Affected ? AffectedCommands : FullCommands;
    static string[] Keys => Affected ? AffectedKeys : FullKeys;
    static string[] Reports => Affected ? AffectedReports : FullReports;
    static string Summary => Root + (Affected ? "/affected-regression-summary.txt" : "/regression-summary.txt");
    static ReleaseRegression() { EditorApplication.update += Tick; }
    [MenuItem("Tools/ExpeditionDefenders/Milestones 29-30/4 Run Comprehensive Existing Regressions")]
    public static void Run() => Begin(false);
    [MenuItem("Tools/ExpeditionDefenders/Milestones 29-30/4a Rerun Updated Combat and Enemy Assertions")]
    public static void RunAffected() => Begin(true);
    static void Begin(bool affected)
    {
        var scene = SceneManager.GetActiveScene(); if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || SessionState.GetBool(Active, false)) throw new Exception("Save scene and exit Play Mode before regressions.");
        SessionState.SetBool("M2930.AffectedOnly", affected);
        Directory.CreateDirectory(Root + "/Regression"); SessionState.SetString("M2930.RegressionRestore", scene.path);
        foreach (string key in new[] { "Audio.Master", "Audio.Music", "Audio.SFX", "Audio.UI" }) { SessionState.SetBool("M2930.RegHad." + key, PlayerPrefs.HasKey(key)); SessionState.SetFloat("M2930.RegValue." + key, PlayerPrefs.GetFloat(key)); }
        string isolated = Path.GetFullPath(Root + "/Regression-Isolated-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(isolated);
        var data = ProgressionSaveData.CreateDefault(); data.crystals = 5000; data.unlockedTowerIds.AddRange(new[] { "arcane", "war_banner", "storm" }); File.WriteAllText(Path.Combine(isolated, "progression.editor.json"), JsonUtility.ToJson(data, true));
        SessionState.SetString("M2930.RegressionSave", isolated); SessionState.SetInt("M2930.RegressionIndex", 0); SessionState.SetBool(Active, true); SessionState.SetBool("M2930.RegressionStarting", false);
        File.WriteAllText(Summary, "M29-30 executed " + (Affected ? "affected combat/enemy suites" : "comprehensive existing suites") + "; isolated saves\n"); Start();
    }
    static void Start()
    {
        int index = SessionState.GetInt("M2930.RegressionIndex", 0); SessionState.SetString(Isolation, SessionState.GetString("M2930.RegressionSave", ""));
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity"); SessionState.SetFloat("M2930.RegressionDeadline", (float)EditorApplication.timeSinceStartup + 1800);
        if (!EditorApplication.ExecuteMenuItem("Tools/ExpeditionDefenders/" + Commands[index])) throw new Exception("Missing regression command " + Commands[index]);
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Active, false) || SessionState.GetBool("M2930.RegressionStarting", false)) return;
        int index = SessionState.GetInt("M2930.RegressionIndex", 0);
        if (EditorApplication.timeSinceStartup > SessionState.GetFloat("M2930.RegressionDeadline", 0))
        { File.AppendAllText(Summary, "FAIL suite timeout: " + Commands[index] + "\n"); Finish(); return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Keys[index], false)) return;
        SessionState.SetBool("M2930.RegressionStarting", true);
        EditorApplication.delayCall += () =>
        {
            string report = "Library/" + Reports[index];
            if (File.Exists(report))
            {
                File.Copy(report, Root + "/Regression/" + (Affected ? "Affected-" : "") + Reports[index], true);
                if (index == 0 && !Affected)
                {
                    for (int j = 0; j < 5; j++) File.Copy("Library/M19.3-Compatibility-" + j + ".txt", Root + "/Regression/Legacy-" + j + ".txt", true);
                    File.AppendAllText(Summary, File.ReadAllText(report));
                }
                else { var lines = File.ReadAllLines(report); File.AppendAllText(Summary, Commands[index] + ": " + lines.Count(l => l.StartsWith("PASS ")) + " passed, " + lines.Count(l => l.StartsWith("FAIL ")) + " failed\n"); }
            }
            else File.AppendAllText(Summary, "FAIL missing report " + report + "\n");
            SessionState.SetInt("M2930.RegressionIndex", index + 1); SessionState.SetBool("M2930.RegressionStarting", false);
            if (index + 1 < Commands.Length) Start(); else Finish();
        };
    }
    static void Finish()
    {
        SessionState.SetBool(Active, false); SessionState.EraseString(Isolation);
        foreach (string key in new[] { "Audio.Master", "Audio.Music", "Audio.SFX", "Audio.UI" }) { if (SessionState.GetBool("M2930.RegHad." + key, false)) PlayerPrefs.SetFloat(key, SessionState.GetFloat("M2930.RegValue." + key, 0)); else PlayerPrefs.DeleteKey(key); } PlayerPrefs.Save();
        if (!EditorApplication.isPlayingOrWillChangePlaymode) EditorSceneManager.OpenScene(SessionState.GetString("M2930.RegressionRestore", "Assets/_Project/Scenes/MainMenu.unity"));
        Debug.Log("M29-30 regression collection finished; see " + Summary);
    }
}
