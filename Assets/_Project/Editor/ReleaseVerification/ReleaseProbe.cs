using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Pool;
using Object = UnityEngine.Object;
using static ReleaseVerification;

// Lives in Editor/: no scene references or shipping benchmark behavior.
public sealed partial class ReleaseProbe
{
    static readonly string[] Kinds = { "Archer", "Cannon", "Frost", "Arcane", "WarBanner", "Storm" };
    static readonly string[] Scenarios = { "Idle", "Early", "Mid", "Late", "Stress30", "Stress60", "Stress90", "Stress120", "Late2x" };
    static readonly int[] TowerCounts = { 0, 6, 18, 30, 30, 30, 30, 30, 30 }, EnemyCounts = { 0, 8, 24, 40, 30, 60, 90, 120, 40 };
    string mode; int phase, population, spawned, purchases, upgrades, sales, spent, earned, lastGold, oldVsync, oldLimit;
    bool initialized, done, originalLog;
    float started, sampleAt, nextDecision, oldMaximumDelta;
    int initialGC0, initialGC1, initialGC2, oldMaxQueuedFrames, startingAudioDrops, startingVfxSkips;
    GameManager game; GoldManager gold; WaveManager waves; EnemySpawner spawner; WaypointPath path; TowerPlacement placement; CombatEffectPool effects;
    Dictionary<TowerProjectile, ObjectPool<TowerProjectile>> projectilePools;
    EnemyData[] enemies; BossDefinition titan; ExpeditionStatistics statistics;
    readonly List<TowerInstance> towers = new();
    readonly List<Vector3> route = new();
    readonly Dictionary<string, List<Vector3>> sites = new();
    readonly List<FrameSample> samples = new(8192);
    readonly Dictionary<string, ProfilerRecorder> recorders = new();
    readonly Dictionary<string, double> sums = new();
    readonly FrameTiming[] frameTiming = new FrameTiming[1];
    double lastWall; int lastFrame;
    int peakEnemies, peakProjectiles, peakVfx, peakAudio, peakEnemyPool, peakProjectilePool, lastEnemyPool, enemyExpansions, projectileExpansions;
    [Serializable] public struct FrameSample { public float ms; public long gcBytes; public int enemies, projectiles, vfx; }
    public void Initialize(string runMode, int index)
    {
        try
        {
            mode = runMode; phase = index; game = Find<GameManager>(); gold = Find<GoldManager>(); waves = Find<WaveManager>(); spawner = Find<EnemySpawner>(); path = Find<WaypointPath>(); placement = Find<TowerPlacement>(); effects = Find<CombatEffectPool>(); statistics = Find<ExpeditionStatistics>();
            projectilePools = Field<Dictionary<TowerProjectile, ObjectPool<TowerProjectile>>>(Find<ProjectilePool>(), "pools");
            enemies = new[] { "Goblin", "Wolf", "Golem", "Shaman" }.Select(n => UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Project/ScriptableObjects/Enemies/ED_" + n + ".asset")).ToArray();
            if (enemies.Any(e => e == null)) throw new Exception("Enemy data missing");
            titan = UnityEditor.AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset").GetBoss(20);
            oldVsync = QualitySettings.vSyncCount; oldLimit = Application.targetFrameRate; oldMaximumDelta = Time.maximumDeltaTime; oldMaxQueuedFrames = QualitySettings.maxQueuedFrames;
            originalLog = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
            lastGold = gold.CurrentGold; gold.OnGoldChanged += GoldChanged;
            // A fixed camera and real 1920x1080 Game View render are shared before/after.
            Find<CameraController>().enabled = false; var camera = Camera.main; camera.transform.position = new Vector3(20, 31, -27); camera.transform.LookAt(Vector3.zero); camera.orthographicSize = 27;
            for (int segment = 1; segment < path.Count; segment++)
            { Vector3 a = path.GetWaypoint(segment - 1), b = path.GetWaypoint(segment); int n = Mathf.CeilToInt(Vector3.Distance(a, b)); for (int j = 0; j < n; j++) route.Add(Vector3.Lerp(a, b, (float)j / n)); }
            if (mode == "balance")
            {
                if (gold.CurrentGold != 350 || Find<CastleHealth>().MaxHealth != 20 || waves.TotalWaves != 20) throw new Exception("Balance run requires production350gold/20HP/20waves");
                Time.timeScale = 8; started = Time.realtimeSinceStartup; nextDecision = 0;
                waves.OnWaveStarted += WaveStarted; waves.OnWaveCompleted += WaveCompleted;
            }
            else
            {
                waves.enabled = false; gold.AddGold(100000); population = EnemyCounts[phase];
                // Synthetic fixtures retain real enemy/tower stats. Only castle survivability/funds are overridden.
                typeof(CastleHealth).GetProperty("CurrentHealth").SetValue(Find<CastleHealth>(), 1000000);
                for (int i = 0; i < TowerCounts[phase]; i++)
                { var tower = Build(Kinds[i % 6], true); if (tower != null && phase >= 2 && i % 2 == 0) { tower.TryUpgrade(); if (phase >= 3) tower.TryUpgrade(); } }
                foreach (var tower in towers) tower.GetComponent<TowerAttack>().enabled = true;
                if (phase == 8) game.SetDoubleSpeed();
                QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; QualitySettings.maxQueuedFrames = 2;
                MaintainPopulation(); started = Time.realtimeSinceStartup; sampleAt = started + 5;
                initialGC0 = GC.CollectionCount(0); initialGC1 = GC.CollectionCount(1); initialGC2 = GC.CollectionCount(2);
                File.AppendAllText(DirectoryPath + "/" + mode + "-log.txt", "START " + Scenarios[phase] + " towers=" + towers.Count + " population=" + population + " seed=" + Find<ExpeditionMapGenerator>().CurrentSeed + "\n");
            }
            initialized = true; lastWall = Time.realtimeSinceStartupAsDouble;
        }
        catch (Exception e) { Fail(e); }
    }
    void GoldChanged(int amount) { if (amount > lastGold) earned += amount - lastGold; else spent += lastGold - amount; lastGold = amount; }
    void WaveStarted(int wave) => RecordWave("start", wave);
    void WaveCompleted(int wave) => RecordWave("complete", wave);
    void RecordWave(string kind, int wave)
    { File.AppendAllText(DirectoryPath + "/balance-waves.csv", $"{phase},{kind},{wave},{statistics.ElapsedGameTime.ToString("F2", CultureInfo.InvariantCulture)},{gold.CurrentGold},{Find<CastleHealth>().CurrentHealth},{spawner.TotalKills},{spawner.TotalEscaped},{towers.Count},{upgrades}\n"); }
    public void Tick()
    {
        if (!initialized || done) return;
        try
        {
            if (mode == "balance") { BalanceTick(); return; }
            if (lastFrame == Time.frameCount) return; lastFrame = Time.frameCount;
            double now = Time.realtimeSinceStartupAsDouble; float ms = (float)((now - lastWall) * 1000); lastWall = now;
            MaintainPopulation();
            if (now < sampleAt) return;
            if (recorders.Count == 0) { StartRecorders(); initialGC0 = GC.CollectionCount(0); initialGC1 = GC.CollectionCount(1); initialGC2 = GC.CollectionCount(2); return; }
            int projectiles = 0, projectileTotal = 0; foreach (var poolEntry in projectilePools.Values) { projectiles += poolEntry.CountActive; projectileTotal += poolEntry.CountAll; }
            int audio = AudioManager.Instance.PlayingGameplayVoices;
            samples.Add(new FrameSample { ms = ms, gcBytes = Value("GC Allocated In Frame"), enemies = spawner.ActiveCount, projectiles = projectiles, vfx = effects.ActiveCount });
            foreach (var item in recorders) { double v = item.Value.LastValue; sums[item.Key] = sums.TryGetValue(item.Key, out double old) ? old + v : v; }
            peakEnemies = Mathf.Max(peakEnemies, spawner.ActiveCount); peakProjectiles = Mathf.Max(peakProjectiles, projectiles); peakVfx = Mathf.Max(peakVfx, effects.ActiveCount); peakAudio = Mathf.Max(peakAudio, audio);
            int pool = spawner.TotalCount; if (pool > lastEnemyPool) enemyExpansions++; lastEnemyPool = pool; peakEnemyPool = Mathf.Max(peakEnemyPool, pool);
            int pp = projectileTotal; if (pp > peakProjectilePool) { peakProjectilePool = pp; projectileExpansions++; }
            if (now >= sampleAt + 15 && samples.Count >= 60) FinishBenchmark();
        }
        catch (Exception e) { Fail(e); }
    }
    void Fail(Exception e)
    { done = true; File.AppendAllText(DirectoryPath + "/" + (mode ?? "unknown") + "-log.txt", "FAIL " + e + "\n"); SessionState.SetBool(Active, true); SessionState.SetBool("M2930.Abort", true); }
    void MaintainPopulation()
    {
        // Top up real pooled enemies as they die/escape; no health grants or damage bypass.
        while (spawner.ActiveCount < population)
        {
            EnemyMovement enemy;
            if (phase >= 3 && spawner.ActiveBoss == null)
                enemy = spawner.SpawnBoss(titan, EnemyDifficulty.Calculate(titan.EnemyData, 20), (data, count) => { for (int i = 0; i < count; i++) spawner.SpawnEnemy(data, EnemyDifficulty.Calculate(data, 20)); });
            else { var data = enemies[spawned % (phase == 1 ? 2 : 4)]; enemy = spawner.SpawnEnemy(data, EnemyDifficulty.Calculate(data, phase == 1 ? 3 : phase == 2 ? 10 : 20)); }
            if (enemy == null) throw new Exception("Synthetic spawn failed");
            // Reproducible route distribution; then ordinary waypoint movement/combat is untouched.
            int segment = 1 + spawned % (path.Count - 2); float t = (spawned * .61803398875f) % 1;
            Vector3 position = Vector3.Lerp(path.GetWaypoint(segment - 1), path.GetWaypoint(segment), t); float distance = 0;
            for (int j = 1; j < segment; j++) distance += Vector3.Distance(path.GetWaypoint(j - 1), path.GetWaypoint(j));
            distance += Vector3.Distance(path.GetWaypoint(segment - 1), position); enemy.transform.position = position;
            Field(enemy, "waypointIndex", segment); Field(enemy, "distanceTravelled", distance); spawned++;
        }
    }
    void StartRecorders()
    {
        lastEnemyPool = peakEnemyPool = spawner.TotalCount;
        foreach (var pool in projectilePools.Values) peakProjectilePool += pool.CountAll;
        startingAudioDrops = AudioManager.Instance.DroppedCues; startingVfxSkips = effects.SkippedCount;
        var available = new List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(available);
        string[] wanted = { "Main Thread", "Render Thread", "GPU Frame Time", "Gfx.WaitForPresentOnGfxThread", "GC Allocated In Frame", "Total Used Memory", "Total Reserved Memory", "GC Used Memory", "GC Reserved Memory", "Draw Calls Count", "Batches Count", "SetPass Calls Count", "Physics.Processing", "Physics.Simulate", "ED.Targeting", "ED.BannerQuery", "ED.Storm", "ED.StatusRefresh", "ED.ProjectileLaunch" };
        foreach (var handle in available)
        {
            var description = ProfilerRecorderHandle.GetDescription(handle);
            if (!wanted.Contains(description.Name) || recorders.ContainsKey(description.Name)) continue;
            var r = new ProfilerRecorder(handle, 1, ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
            if (r.Valid) recorders.Add(description.Name, r); else r.Dispose();
        }
        if (phase == 0)
        {
            File.WriteAllText(DirectoryPath + "/" + mode + "-counters.txt", string.Join("\n", available.Select(h => { var d = ProfilerRecorderHandle.GetDescription(h); return d.Name + " | " + d.UnitType; })));
            File.WriteAllText(DirectoryPath + "/" + mode + "-hardware.json", JsonUtility.ToJson(new Hardware { device = SystemInfo.deviceModel, cpu = SystemInfo.processorType, cores = SystemInfo.processorCount, ramMB = SystemInfo.systemMemorySize, gpu = SystemInfo.graphicsDeviceName, graphicsAPI = SystemInfo.graphicsDeviceType.ToString(), vramMB = SystemInfo.graphicsMemorySize, os = SystemInfo.operatingSystem, unity = Application.unityVersion, quality = QualitySettings.names[QualitySettings.GetQualityLevel()], pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name, width = Camera.main.pixelWidth, height = Camera.main.pixelHeight, vSync = QualitySettings.vSyncCount, frameLimit = Application.targetFrameRate, deepProfile = UnityEditorInternal.ProfilerDriver.deepProfiling, originalVsync = oldVsync, originalLimit = oldLimit }, true));
        }
    }
    [Serializable] class Hardware { public string device, cpu, gpu, graphicsAPI, os, unity, quality, pipeline; public int cores, ramMB, vramMB, width, height, vSync, frameLimit, originalVsync, originalLimit; public bool deepProfile; }
    long Value(string key) => recorders.TryGetValue(key, out var recorder) && recorder.Valid ? recorder.LastValue : -1;
    public void DisposeRecorders() { foreach (var r in recorders.Values) r.Dispose(); recorders.Clear(); }
    [Serializable] class Benchmark
    {
        public string scenario, mode, source = "macOS rendered Editor Play Mode", theme;
        public int seed, width, height, towers, targetEnemies, samples, peakEnemies, peakProjectiles, peakVfx, peakAudio, enemyPool, projectilePool, enemyExpansionFrames, projectileExpansionFrames, vfxSkipped, audioDropped, gc0, gc1, gc2;
        public float speed, warmupSeconds = 5, sampleSeconds = 15;
        public double meanMs, medianMs, p95Ms, p99Ms, maxMs, allocatedMeanBytes, allocatedP95Bytes;
        public string[] counters; public double[] counterMeans;
    }
    void FinishBenchmark()
    {
        done = true; var sorted = samples.Select(s => (double)s.ms).OrderBy(x => x).ToArray(); var allocations = samples.Where(s => s.gcBytes >= 0).Select(s => (double)s.gcBytes).OrderBy(x => x).ToArray();
        var map = Find<ExpeditionMapGenerator>();
        var result = new Benchmark { scenario = Scenarios[phase], mode = mode, theme = map.CurrentThemeName, seed = map.CurrentSeed, width = Camera.main.pixelWidth, height = Camera.main.pixelHeight, towers = towers.Count, targetEnemies = population, samples = samples.Count, peakEnemies = peakEnemies, peakProjectiles = peakProjectiles, peakVfx = peakVfx, peakAudio = peakAudio, enemyPool = peakEnemyPool, projectilePool = peakProjectilePool, enemyExpansionFrames = enemyExpansions, projectileExpansionFrames = projectileExpansions, vfxSkipped = effects.SkippedCount - startingVfxSkips, audioDropped = AudioManager.Instance.DroppedCues - startingAudioDrops, gc0 = GC.CollectionCount(0) - initialGC0, gc1 = GC.CollectionCount(1) - initialGC1, gc2 = GC.CollectionCount(2) - initialGC2, speed = Time.timeScale, meanMs = sorted.Average(), medianMs = Percentile(sorted, .5), p95Ms = Percentile(sorted, .95), p99Ms = Percentile(sorted, .99), maxMs = sorted.Last(), allocatedMeanBytes = allocations.Length > 0 ? allocations.Average() : -1, allocatedP95Bytes = allocations.Length > 0 ? Percentile(allocations, .95) : -1, counters = sums.Keys.ToArray(), counterMeans = sums.Values.Select(x => x / samples.Count).ToArray() };
        File.WriteAllText(DirectoryPath + "/" + mode + "-" + Scenarios[phase] + ".json", JsonUtility.ToJson(result, true));
        File.WriteAllText(DirectoryPath + "/" + mode + "-" + Scenarios[phase] + "-frames.csv", "frame,ms,gcBytes,enemies,projectiles,vfx\n" + string.Join("\n", samples.Select((s, i) => string.Format(CultureInfo.InvariantCulture, "{0},{1:F4},{2},{3},{4},{5}", i, s.ms, s.gcBytes, s.enemies, s.projectiles, s.vfx))));
        File.AppendAllText(DirectoryPath + "/" + mode + "-log.txt", "DONE " + Scenarios[phase] + " meanMs=" + result.meanMs.ToString("F3", CultureInfo.InvariantCulture) + " samples=" + samples.Count + "\n"); DisposeRecorders(); Next();
    }
    static double Percentile(double[] values, double p) => values[Mathf.Clamp((int)Math.Ceiling(values.Length * p) - 1, 0, values.Length - 1)];
    public void Dispose()
    {
        DisposeRecorders(); if (!initialized) return; initialized = false;
        if (gold != null) gold.OnGoldChanged -= GoldChanged; if (waves != null) { waves.OnWaveStarted -= WaveStarted; waves.OnWaveCompleted -= WaveCompleted; }
        QualitySettings.vSyncCount = oldVsync; QualitySettings.maxQueuedFrames = oldMaxQueuedFrames; Application.targetFrameRate = oldLimit; Time.maximumDeltaTime = oldMaximumDelta; Debug.unityLogger.logEnabled = originalLog;
    }
}
