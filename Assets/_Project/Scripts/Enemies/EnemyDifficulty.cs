
using UnityEngine;

public static class EnemyDifficulty
{
    private const float HealthGrowthPerWave = 0.08f;

    private const float SpeedGrowthPerWave = 0.015f;

    private const float MaximumSpeedMultiplier = 1.3f;

    public static EnemySpawnStats Calculate(
        EnemyData data,
        int waveNumber)
    {
        int waveIndex =
            Mathf.Max(0, waveNumber - 1);

        float healthMultiplier =
            1f + waveIndex * HealthGrowthPerWave;

        float speedMultiplier = Mathf.Min(
            1f + waveIndex * SpeedGrowthPerWave,
            MaximumSpeedMultiplier);

        float maxHealth = Mathf.Max(
            1f,
            Mathf.RoundToInt(
                data.BaseMaxHealth *
                healthMultiplier));

        float moveSpeed =
            data.BaseMoveSpeed * speedMultiplier;

        return new EnemySpawnStats(
            maxHealth,
            moveSpeed,
            data.KillReward);
    }
}
