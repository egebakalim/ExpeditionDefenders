
using System;
using UnityEngine;

[Serializable]
public class BossDefinition
{
    [Header("Identity")]
    [SerializeField, Min(1)]
    private int waveNumber;

    [SerializeField]
    private EnemyData enemyData;

    [Header("Ability")]
    [SerializeField]
    private BossAbilityType ability;

    [Header("Summoning")]
    [SerializeField]
    private EnemyData reinforcementData;

    [SerializeField, Min(1)]
    private int summonCount = 2;

    [Header("Timing")]
    [SerializeField, Min(0.1f)]
    private float abilityInterval = 8f;

    [Header("Speed Burst")]
    [SerializeField, Min(0.1f)]
    private float burstDuration = 2f;

    [SerializeField, Min(1f)]
    private float speedMultiplier = 1.6f;

    [Header("Damage Resistance")]
    [SerializeField, Range(0f, 0.95f)]
    private float damageResistance = 0.25f;

    [Header("Castle Damage")]
    [SerializeField, Min(1)]
    private int castleDamage = 5;

    public int WaveNumber => waveNumber;

    public EnemyData EnemyData => enemyData;

    public BossAbilityType Ability => ability;

    public EnemyData ReinforcementData =>
        reinforcementData;

    public int SummonCount => summonCount;

    public float AbilityInterval => abilityInterval;

    public float BurstDuration => burstDuration;

    public float SpeedMultiplier => speedMultiplier;

    public float DamageResistance => damageResistance;

    public int CastleDamage => castleDamage;

    public BossDefinition(
        int waveNumber,
        BossAbilityType ability,
        int castleDamage,
        float abilityInterval = 8f,
        int summonCount = 2)
    {
        this.waveNumber = waveNumber;
        this.ability = ability;
        this.castleDamage = castleDamage;
        this.abilityInterval = abilityInterval;
        this.summonCount = summonCount;
    }
}

[CreateAssetMenu(
    fileName = "NewBossRoster",
    menuName = "Expedition Defenders/Boss Roster")]
public class BossRoster : ScriptableObject
{
    [SerializeField]
    private BossDefinition[] bosses =
    {
        new BossDefinition(
            5,
            BossAbilityType.PeriodicSummon,
            5,
            8f,
            2),

        new BossDefinition(
            10,
            BossAbilityType.SpeedBurst,
            8,
            6f),

        new BossDefinition(
            15,
            BossAbilityType.DamageResistance,
            10),

        new BossDefinition(
            20,
            BossAbilityType.HealthThresholdSummon,
            20,
            8f,
            3)
    };

    public BossDefinition GetBoss(int waveNumber)
    {
        if (bosses == null)
            return null;

        foreach (BossDefinition boss in bosses)
        {
            if (boss != null &&
                boss.WaveNumber == waveNumber)
            {
                return boss;
            }
        }

        return null;
    }
}
