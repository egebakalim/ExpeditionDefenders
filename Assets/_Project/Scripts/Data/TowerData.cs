using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewTowerData",
    menuName = "Expedition Defenders/Tower Data")]
public class TowerData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string towerName = "Archer Tower";
    [Tooltip("Permanent save ID. Set once; do not rename after release.")]
    [SerializeField] private string towerId = "";

    [Header("Prefabs")]
    [SerializeField] private GameObject towerPrefab;
    [SerializeField] private GameObject previewPrefab;

    [Header("Economy")]
    [SerializeField, Min(0)]
    private int cost = 100;

    [Header("Placement")]
    [SerializeField] private Vector2 footprint =
        new Vector2(2f, 2f);

    [Header("Combat")]
    [SerializeField, Min(0f)]
    private float damage = 25f;

    [SerializeField, Min(0.1f)]
    private float attackRange = 7f;

    [SerializeField, Min(0.1f)]
    private float attacksPerSecond = 1f;

    [Header("Upgrades (levels 2 and 3)")]
    [SerializeField] private TowerUpgradeDefinition[] upgrades = Array.Empty<TowerUpgradeDefinition>();

    public int MaxLevel => Mathf.Min(3, 1 + (upgrades?.Length ?? 0));

    public bool TryGetLevel(int level, out TowerUpgradeDefinition definition)
    {
        definition = null;
        if (level < 2 || level > MaxLevel) return false;
        definition = upgrades[level - 2];
        return definition != null && definition.IsValid;
    }

    public string TowerName => towerName;
    public string TowerId => towerId;

    public GameObject TowerPrefab => towerPrefab;

    public GameObject PreviewPrefab => previewPrefab;

    public int Cost => cost;

    public Vector2 Footprint => footprint;

    public float Damage => damage;

    public float AttackRange => attackRange;

    public float AttacksPerSecond => attacksPerSecond;

    public float AttackCooldown =>
        1f / Mathf.Max(0.1f, attacksPerSecond);
}

[Serializable]
public sealed class TowerUpgradeDefinition
{
    [SerializeField, Min(0)] private int cost;
    [SerializeField, Min(0)] private float damage;
    [SerializeField, Min(.1f)] private float attackRange;
    [SerializeField, Min(.1f)] private float attacksPerSecond;

    public int Cost => cost;
    public float Damage => damage;
    public float AttackRange => attackRange;
    public float AttacksPerSecond => attacksPerSecond;
    public bool IsValid => cost >= 0 && damage >= 0 && attackRange > 0 && attacksPerSecond > 0 &&
        !float.IsNaN(damage + attackRange + attacksPerSecond) &&
        !float.IsInfinity(damage + attackRange + attacksPerSecond);
}
