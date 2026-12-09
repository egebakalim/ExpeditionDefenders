
public readonly struct EnemySpawnStats
{
    public float MaxHealth { get; }

    public float MoveSpeed { get; }

    public int KillReward { get; }

    public EnemySpawnStats(
        float maxHealth,
        float moveSpeed,
        int killReward)
    {
        MaxHealth = maxHealth;
        MoveSpeed = moveSpeed;
        KillReward = killReward;
    }
}
