using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Verifies the real authoritative transitions before any result presentation is built.
[InitializeOnLoad]
public static class ExpeditionLoopRegression
{
    const string Active = "M193.Loop", Phase = "M193.LoopPhase", Report = "Library/M19.3-LoopRegression.txt";
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static IEnumerator routine;
    static double deadline;
    static ExpeditionLoopRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 19.3/Verify Victory and Defeat")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new Exception("Save GameScene in Edit Mode before testing the expedition loop.");
        File.WriteAllText(Report, "Milestone19.3 authoritative victory/defeat verification\n");
        SessionState.SetBool(Active, true); SessionState.SetInt(Phase, 0); EditorApplication.isPlaying = true;
    }
    static void State(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        { deadline = EditorApplication.timeSinceStartup + 120; Application.logMessageReceived += Log; routine = Test(SessionState.GetInt(Phase, 0)); EditorApplication.update += Tick; }
        if (state == PlayModeStateChange.ExitingPlayMode)
        { routine = null; Application.logMessageReceived -= Log; EditorApplication.update -= Tick; }
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity", OpenSceneMode.Single);
        int phase = SessionState.GetInt(Phase, 0) + 1; SessionState.SetInt(Phase, phase);
        if (phase < 3) EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        else
        {
            SessionState.SetBool(Active, false); int failures = File.ReadLines(Report).Count(l => l.StartsWith("FAIL "));
            File.AppendAllText(Report, "RESULT: " + failures + " failures\n"); Debug.Log("M19.3 loop regression finished: " + failures + " failures.");
        }
    }
    static void Tick()
    {
        try { if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Loop test timeout"); if (routine.MoveNext()) return; }
        catch (Exception e) { Check(false, "UNEXPECTED " + e); }
        routine = null; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; Time.timeScale = 1; EditorApplication.isPlaying = false;
    }
    static void Log(string message, string trace, LogType type)
    { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Check(false, "RUNTIME " + message + " " + trace); }
    static void Check(bool pass, string message) => File.AppendAllText(Report, (pass ? "PASS " : "FAIL ") + message + "\n");
    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Flags).GetValue(o);
    static void Field(object o, string name, object value) => o.GetType().GetField(name, Flags).SetValue(o, value);
    static IEnumerable Wait(float seconds, bool real = true)
    { double end = (real ? EditorApplication.timeSinceStartup : Time.timeAsDouble) + seconds; while ((real ? EditorApplication.timeSinceStartup : Time.timeAsDouble) < end) yield return null; }
    static void KillAll() { foreach (var h in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) h.TakeDamage(1000000); }
    static void Escape(EnemyMovement e, WaypointPath path)
    {
        e.enabled = true; e.transform.position = Vector3.MoveTowards(path.GetWaypoint(path.Count - 1), path.GetWaypoint(path.Count - 2), .005f);
        Field(e, "waypointIndex", path.Count - 1); Field(e, "distanceTravelled", path.TotalLength - .005f);
    }
    static IEnumerator Test(int phase)
    {
        foreach (var x in Wait(.1f)) yield return x;
        var game = Object.FindFirstObjectByType<GameManager>(); var wave = Object.FindFirstObjectByType<WaveManager>(); var spawner = Object.FindFirstObjectByType<EnemySpawner>(); var stats = Object.FindFirstObjectByType<ExpeditionStatistics>(); var gold = Object.FindFirstObjectByType<GoldManager>(); var castle = Object.FindFirstObjectByType<CastleHealth>(); var path = Object.FindFirstObjectByType<WaypointPath>();
        File.AppendAllText(Report, "PHASE " + phase + "\n");
        Check(game.CurrentState == GameState.Playing && !game.IsPaused && game.SelectedSpeed == 1 && Time.timeScale == 1 && stats != null && stats.enabled, "Fresh expedition starts Playing at1x with initialized statistics");
        Check(game.gameObject.scene.buildIndex >= 0, "Gameplay scene is enabled in the active build scene list");
        int notifications = 0; int notifiedGold = -1; int notifiedEscaped = -1; int notifiedBossEscaped = -1;
        game.OnStateChanged += state => { notifications++; notifiedGold = stats.GoldRemaining; notifiedEscaped = stats.TotalEscaped; notifiedBossEscaped = stats.BossesEscaped; };
        foreach (var tower in Object.FindObjectsByType<TowerAttack>(FindObjectsSortMode.None)) tower.enabled = false;
        if (phase < 2)
        {
            var data = Object.Instantiate(Field<ExpeditionWaveData>(wave, "waveData")); int count = phase == 0 ? 2 : 20;
            var definitions = new WaveDefinition[count]; for (int i = 0; i < count; i++) definitions[i] = new WaveDefinition(1, .05f, 7, phase == 1 && (i + 1) % 5 == 0);
            Field(data, "waves", definitions); Field(wave, "waveData", data); Field(wave, "buildPhaseDuration", 1000f);
            for (int i = 1; i <= count; i++)
            {
                Check(wave.StartNextWave(), "Real wave" + i + " starts through WaveManager"); foreach (var x in Wait(.025f)) yield return x;
                foreach (var e in Object.FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None)) e.enabled = false;
                if (phase == 1 && i == 20)
                {
                    var boss = spawner.ActiveBoss; Check(boss != null && boss.GetComponent<BossAbilityController>() != null, "Final scheduled slot contains the actual Corrupted Titan");
                    var h = boss.GetComponent<EnemyHealth>(); h.TakeDamage(h.MaxHealth * .3f);
                    Check(wave.ReinforcementsSpawnedThisWave == 3 && spawner.ActiveCount == 4, "Alive Titan75% threshold creates three registered Wolves");
                    h.TakeDamage(1000000); foreach (var x in Wait(.06f)) yield return x;
                    Check(game.CurrentState == GameState.Playing && wave.CurrentState == WaveState.Clearing && spawner.ActiveCount == 3 && notifications == 0, "Surviving final-boss reinforcements prevent premature victory");
                }
                // Derive the final expected reward from the actual successful gold transaction before wave completion.
                KillAll(); int afterKills = gold.CurrentGold; foreach (var x in Wait(.05f)) yield return x;
                Check(wave.CompletedWaveCount == i, "Real wave" + i + " completes only after its tracked enemies return");
                if (i == count)
                {
                    Check(gold.CurrentGold == afterKills + 7 && notifiedGold == gold.CurrentGold, "Final wave reward is awarded before Victory notification and included in statistics");
                    Check(game.CurrentState == GameState.Victory && wave.CurrentState == WaveState.Finished && spawner.ActiveCount == 0 && !castle.IsDestroyed && notifications == 1, "All configured waves complete with no enemies and a living castle: exactly one real Victory");
                    if (phase == 1) Check(stats.BossesKilled == 4 && stats.TotalKills == 23 && stats.WavesCompleted == 20, "Twenty-wave short fixture includes all four bosses and all three summoned Wolves in actual statistics");
                }
            }
        }
        else
        {
            Check(wave.StartNextWave(), "Defeat fixture starts a real active wave coroutine");
            var def = Field<BossRoster>(wave, "bossRoster").GetBoss(20); var titan = spawner.SpawnBoss(def, EnemyDifficulty.Calculate(def.EnemyData, 20), null);
            Check(castle.CurrentHealth == 20, "Standard castle starts at full20HP"); Escape(titan, path);
            foreach (var x in Wait(.1f, true)) yield return x;
            Check(game.CurrentState == GameState.Defeat && castle.IsDestroyed && notifications == 1, "Corrupted Titan escape destroys the full-health castle and emits Defeat once");
            Check(notifiedEscaped == 1 && notifiedBossEscaped == 1 && stats.TotalEscaped == 1 && stats.BossesEscaped == 1, "Final escaped enemy and boss are counted before synchronous Defeat notification");
            Check(wave.CurrentState == WaveState.Stopped && spawner.SpawnEnemy() == null, "Defeat stops wave coroutines and further spawning");
        }
        float scaled = stats.ElapsedGameTime, real = stats.ElapsedRealTime;
        game.Pause(); game.Resume(); game.TogglePause(); game.SetDoubleSpeed(); game.SetNormalSpeed(); game.TryCompleteExpedition(wave);
        foreach (var x in Wait(.12f, true)) yield return x;
        Check(game.IsFinished && !game.IsPaused && Time.timeScale == 0 && notifications == 1, "Terminal state cannot be resumed or re-notified through pause/speed/completion controls");
        Check(stats.ElapsedGameTime == scaled && stats.ElapsedRealTime == real, "Both statistics timers freeze after the terminal result");
        Check(spawner.SpawnEnemy() == null && Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "Terminal spawning is disabled and no missing scripts exist");
    }
}
