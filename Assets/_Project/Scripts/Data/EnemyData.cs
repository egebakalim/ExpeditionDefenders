
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewEnemyData",
    menuName = "Expedition Defenders/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField]
    private string enemyName = "Goblin";

    [Header("Prefab")]
    [SerializeField]
    private EnemyMovement enemyPrefab;

    [Header("Base Statistics")]
    [SerializeField, Min(1f)]
    private float baseMaxHealth = 100f;

    [SerializeField, Min(0.1f)]
    private float baseMoveSpeed = 4f;

    [SerializeField, Min(0)]
    private int killReward = 10;

    [Header("Wave Availability")]
    [SerializeField, Min(1)]
    private int firstWave = 1;

    [SerializeField, Min(1)]
    private int spawnWeight = 60;

    public string EnemyName => enemyName;

    public EnemyMovement EnemyPrefab => enemyPrefab;

    public float BaseMaxHealth => baseMaxHealth;

    public float BaseMoveSpeed => baseMoveSpeed;

    public int KillReward => killReward;

    public int FirstWave => firstWave;

    public int SpawnWeight => spawnWeight;
}
