using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Optional local test API. A request file under ignored Library triggers one named verification,
// never arbitrary code. It does not run in standalone players or without an explicit request.
[InitializeOnLoad]
public static class ReleaseVerificationCommands
{
    const string Root = "Library/M29-30";
    static double nextPoll;
    static bool wroteInitial, wasRunning;
    static ReleaseVerificationCommands() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        nextPoll = EditorApplication.timeSinceStartup + 1;
        string request = Root + "/request.txt";
        bool hasRequest = File.Exists(request);
        bool running = EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(ReleaseVerification.Active, false) || SessionState.GetBool("M2930.Regression", false) || SessionState.GetBool("M2930.Safety", false);
        // Publish initial/active/final state; do not create repeated disk writes in ordinary idle editing.
        if (!wroteInitial || running || wasRunning || hasRequest)
        {
            Directory.CreateDirectory(Root); var camera = Camera.main;
            File.WriteAllText(Root + "/status.json", JsonUtility.ToJson(new Status { harnessVersion = 8, safety = SessionState.GetBool("M2930.Safety", false), playing = EditorApplication.isPlaying, changingPlayMode = EditorApplication.isPlayingOrWillChangePlaymode, verification = SessionState.GetBool(ReleaseVerification.Active, false), regressions = SessionState.GetBool("M2930.Regression", false), mode = ReleaseVerification.Mode, phase = SessionState.GetInt("M2930.Phase", -1), scene = SceneManager.GetActiveScene().name, width = camera != null ? camera.pixelWidth : 0, height = camera != null ? camera.pixelHeight : 0, isolatedSave = SessionState.GetString(ReleaseVerification.Isolated, ""), timeScale = Time.timeScale }, true));
            wroteInitial = true;
        }
        wasRunning = running;
        if (!hasRequest) return;
        string command = File.ReadAllText(request).Trim(); File.Copy(request, Root + "/last-request.txt", true); File.Delete(request);
        try
        {
            if (File.Exists(Root + "/command-error.txt")) File.Delete(Root + "/command-error.txt");
            if (command == "stop" && SessionState.GetBool(ReleaseVerification.Active, false)) { EditorApplication.isPlaying = false; return; }
            if (running) throw new Exception("A verification is already running.");
            switch (command)
            {
                case "release-restore-prefs": PortfolioReleaseBuilder.RestoreOriginalAudio(); break;
                case "release-config": PortfolioReleaseBuilder.Configure(); break;
                case "release-mac": PortfolioReleaseBuilder.BuildRelease(); break;
                case "capture-mac": PortfolioReleaseBuilder.BuildCapture(); break;
                case "profile-mac": PortfolioReleaseBuilder.BuildVerification(); break;
                case "baseline": ReleaseVerification.Baseline(); break;
                case "balance": ReleaseVerification.Balance(); break;
                case "optimized": ReleaseVerification.Optimized(); break;
                case "regression": ReleaseRegression.Run(); break;
                case "affected": ReleaseRegression.RunAffected(); break;
                case "audit": ReleaseProductionAudit.Run(); break;
                case "audio-audit": GameAudioAudit.Run(); break;
                case "safety": ReleaseSafetyRegression.Run(); break;
                default: throw new Exception("Unknown verification request: " + command);
            }
        }
        catch (Exception e) { File.WriteAllText(Root + "/command-error.txt", e.ToString()); }
    }
    [Serializable] class Status { public bool playing, changingPlayMode, verification, regressions, safety; public string mode, scene, isolatedSave; public int harnessVersion, phase, width, height; public float timeScale; }
}
