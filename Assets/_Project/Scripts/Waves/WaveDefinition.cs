
using System;
using UnityEngine;

[Serializable]
public class WaveDefinition
{
    [SerializeField, Min(1)]
    private int enemyCount = 6;

    [SerializeField, Min(0.1f)]
    private float spawnDuration = 20f;

    [SerializeField, Min(0)]
    private int completionReward = 30;

    [SerializeField]
    private bool isBossWave;

    public int EnemyCount => enemyCount;

    public float SpawnDuration => spawnDuration;

    public int CompletionReward => completionReward;

    public bool IsBossWave => isBossWave;

    public float SpawnInterval =>
        enemyCount > 1
            ? spawnDuration / (enemyCount - 1)
            : 0f;

    public WaveDefinition(
        int enemyCount,
        float spawnDuration,
        int completionReward,
        bool isBossWave = false)
    {
        this.enemyCount = enemyCount;
        this.spawnDuration = spawnDuration;
        this.completionReward = completionReward;
        this.isBossWave = isBossWave;
    }
}
