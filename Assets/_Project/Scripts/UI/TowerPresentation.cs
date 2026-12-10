using System;
using System.Collections.Generic;

// Read-only formatting of the actual data/prefabs. No balance or ownership is stored here.
public static class TowerPresentation
{
    public static readonly string[] Ids = { "archer", "cannon", "frost", "arcane", "war_banner", "storm" };
    public static string Role(TowerData data)
    {
        switch (data.TowerId)
        {
            case "archer": return "SINGLE TARGET";
            case "cannon": return "AREA DAMAGE";
            case "frost": return "CROWD CONTROL";
            case "arcane": return "BOSS HUNTER";
            case "war_banner": return "SUPPORT AURA";
            default: return "CHAIN LIGHTNING";
        }
    }
    public static string Mechanic(TowerData data)
    {
        var prefab = data.TowerPrefab;
        if (prefab.TryGetComponent<WarBannerAura>(out var banner)) return $"Nearby offensive towers gain +{banner.BonusForLevel(1):P0} attack speed. Strongest overlapping bonus applies.";
        if (prefab.TryGetComponent<ArcaneAttack>(out var arcane)) return $"Specialized boss damage: {arcane.BossDamageMultiplier:0.#}x damage against bosses.";
        if (prefab.TryGetComponent<StormAttack>(out var storm)) return $"Lightning hits up to {storm.MaxTargets} enemies, jumping {storm.ChainRadius:0.#} units with {storm.DamageRetention:P0} damage retained per jump.";
        if (prefab.TryGetComponent<FrostAttack>(out var frost)) return $"Slows enemies by {frost.SlowStrength:P0} for {frost.SlowDuration:0.#} seconds while dealing damage.";
        if (prefab.TryGetComponent<CannonAttack>(out var cannon)) return $"Explosive damage to enemies within {cannon.ExplosionRadius:0.#} units of impact.";
        return "Reliable single-target ranged damage. Prioritizes enemies nearest the castle.";
    }
    public static string Stats(TowerData data, int level)
    {
        float damage = data.Damage, range = data.AttackRange, rate = data.AttacksPerSecond;
        if (data.TryGetLevel(level, out var upgrade)) { damage = upgrade.Damage; range = upgrade.AttackRange; rate = upgrade.AttacksPerSecond; }
        var banner = data.TowerPrefab.GetComponent<WarBannerAura>();
        return banner != null ? $"RADIUS {range:0.##}  /  SPEED +{banner.BonusForLevel(level):P0}" : $"{damage:0.##} DAMAGE  /  {range:0.##} RANGE  /  {rate:0.##}/s";
    }
    public static bool ValidCatalog(TowerData[] towers)
    {
        if (towers == null || towers.Length != Ids.Length) return false;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tower in towers) if (tower == null || tower.TowerPrefab == null || tower.PreviewPrefab == null || Array.IndexOf(Ids, tower.TowerId) < 0 || !ids.Add(tower.TowerId)) return false;
        return ids.Count == Ids.Length;
    }
}
