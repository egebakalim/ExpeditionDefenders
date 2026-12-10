using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static ReleaseVerification;

public sealed partial class ReleaseProbe
{
    TowerData Data(string kind) => AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_" + kind + ".asset");
    List<Vector3> Candidates(TowerData data)
    {
        if (sites.TryGetValue(data.TowerId, out var cached)) return cached;
        var scored = new List<(Vector3 point, float score)>();
        for (float z = -22; z <= 22; z += 2.2f) for (float x = -22; x <= 22; x += 2.2f)
        {
            Vector3 p = new Vector3(x, 0, z); float value = 0;
            for (int j = 0; j < route.Count; j++)
            { float d = (p - route[j]).sqrMagnitude; if (d < data.AttackRange * data.AttackRange) value += 1 + .15f * (1 - (float)j / route.Count); }
            if (value > 2) scored.Add((p, value));
        }
        cached = scored.OrderByDescending(item => item.score).ThenBy(item => item.point.z).ThenBy(item => item.point.x).Select(item => item.point).ToList(); sites.Add(data.TowerId, cached); return cached;
    }
    TowerInstance Build(string kind, bool synthetic = false)
    {
        var data = Data(kind); if (gold.CurrentGold < data.Cost) return null;
        placement.BeginPlacement(data); if (!placement.IsPlacing) return null;
        typeof(GroundPointer).GetProperty("GroundNormal").SetValue(Find<GroundPointer>(), Vector3.up); Physics.SyncTransforms();
        Vector3? site = null;
        IEnumerable<Vector3> candidates = Candidates(data);
        if (kind == "WarBanner" && towers.Count > 0)
            candidates = candidates.OrderByDescending(p => towers.Where(t => t != null && t.Data.TowerId != "war_banner" && (t.transform.position - p).sqrMagnitude < data.AttackRange * data.AttackRange).Sum(t => t.Damage * t.AttacksPerSecond));
        foreach (Vector3 point in candidates)
        { if ((bool)Call(placement, "IsPlacementValid", point)) { site = point; break; } }
        if (!site.HasValue) { placement.CancelPlacement(); return null; }
        TowerInstance built = null; Action<TowerInstance> received = value => built = value; placement.TowerConstructed += received;
        Call(placement, "PlaceTower", site.Value); placement.TowerConstructed -= received; placement.CancelPlacement();
        if (built != null)
        {
            towers.Add(built); purchases++; if (synthetic) built.GetComponent<TowerAttack>().enabled = false;
            else File.AppendAllText(DirectoryPath + "/balance-actions.csv", $"{phase},build,{kind},1,{statistics.ElapsedGameTime:F2},{gold.CurrentGold},{site.Value.x:F2},{site.Value.z:F2}\n");
        }
        return built;
    }
    void BalanceTick()
    {
        if (game.IsFinished) { FinishBalance(); return; }
        if (Time.realtimeSinceStartup - started > 420) throw new Exception("Legal strategy timeout; report partial outcome rather than forcing victory");
        Time.timeScale = 8; // Functional acceleration only, never used as a rendered performance result.
        if (Time.time < nextDecision) return; nextDecision = Time.time + .5f;
        if (phase != 3) ChooseLegalAction();
        // Starting immediately is the same public action available to the player, with no wave skipping.
        if (phase != 2 && waves.CanStartWave) waves.StartNextWave();
    }
    void ChooseLegalAction()
    {
        if (towers.Count < 4) { Build("Archer"); return; }
        // Data-driven, ordinary purchases/upgrade calls. No granted gold, forced damage, stats changes or ability bypass.
        bool starter = phase == 0 || phase == 2;
        string[] composition = starter ? new[] { "Archer", "Archer", "Cannon", "Frost", "Archer", "Cannon" } : new[] { "Archer", "Cannon", "Frost", "Arcane", "WarBanner", "Storm", "Archer", "Cannon" };
        string next = composition[(towers.Count - 4) % composition.Length];
        // Establish coverage, then alternate new defenses and affordable upgrades.
        if (towers.Count >= 8 && upgrades < towers.Count - 5)
        {
            var upgrade = towers.Where(t => t.CanUpgrade && t.Data.TowerId != "war_banner").OrderBy(t => t.Level).ThenByDescending(t => t.Data.TowerId == "archer" ? 2 : t.Data.TowerId == "cannon" ? 1 : 0).FirstOrDefault();
            if (upgrade != null && upgrade.TryUpgrade()) { upgrades++; File.AppendAllText(DirectoryPath + "/balance-actions.csv", $"{phase},upgrade,{upgrade.Data.TowerId},{upgrade.Level},{statistics.ElapsedGameTime:F2},{gold.CurrentGold},0,0\n"); return; }
        }
        if (towers.Count < 32) Build(next);
        else
        {
            var upgrade = towers.FirstOrDefault(t => t.CanUpgrade); if (upgrade != null && upgrade.TryUpgrade()) upgrades++;
        }
    }
    [Serializable] class ExpeditionRun
    {
        public string strategy, theme, outcome, source = "Accelerated8x macOS Editor functional expedition; not normal-time user experience";
        public int seed, startingGold = 350, startingCastleHP = 20, goldEarned, goldSpent, goldRemaining, towersPurchased, upgradeTransactions, sales, wavesCompleted, bossesKilled, bossesEscaped, killed, escaped, castleHP, crystals;
        public float gameSeconds, realSeconds;
        public string[] towerKinds; public int[] towerLevels;
    }
    void FinishBalance()
    {
        done = true; var map = Find<ExpeditionMapGenerator>();
        var result = new ExpeditionRun { strategy = phase == 0 ? "Starter only" : phase == 1 ? "All six mixed" : phase == 2 ? "Starter alternate seed/theme" : "Intentionally undefended", theme = map.CurrentThemeName, outcome = game.CurrentState.ToString(), seed = map.CurrentSeed, goldEarned = earned, goldSpent = spent, goldRemaining = gold.CurrentGold, towersPurchased = purchases, upgradeTransactions = upgrades, sales = sales, wavesCompleted = waves.CompletedWaveCount, bossesKilled = spawner.BossesKilled, bossesEscaped = spawner.BossesEscaped, killed = spawner.TotalKills, escaped = spawner.TotalEscaped, castleHP = Find<CastleHealth>().CurrentHealth, crystals = Find<ExpeditionRewardManager>().EarnedCrystals, gameSeconds = statistics.ElapsedGameTime, realSeconds = Time.realtimeSinceStartup - started, towerKinds = towers.Where(t => t != null).Select(t => t.Data.TowerId).ToArray(), towerLevels = towers.Where(t => t != null).Select(t => t.Level).ToArray() };
        if (result.startingGold + earned - spent != result.goldRemaining) throw new Exception("Gold accounting invariant failed");
        if (phase == 0 || phase == 2) if (result.towerKinds.Any(k => k != "archer" && k != "cannon" && k != "frost")) throw new Exception("Starter-only strategy used locked tower");
        File.WriteAllText(DirectoryPath + "/balance-" + phase + ".json", JsonUtility.ToJson(result, true)); File.AppendAllText(DirectoryPath + "/balance-log.txt", $"DONE {phase} {result.strategy}: {result.outcome} waves={result.wavesCompleted}/20 HP={result.castleHP} gameSeconds={result.gameSeconds:F2} realSeconds={result.realSeconds:F2}\n");
        Next();
    }
}
