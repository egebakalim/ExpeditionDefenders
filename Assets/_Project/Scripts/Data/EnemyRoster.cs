
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewEnemyRoster",
    menuName = "Expedition Defenders/Enemy Roster")]
public class EnemyRoster : ScriptableObject
{
    [SerializeField]
    private EnemyData[] enemies;

    public EnemyData SelectEnemy(
        int waveNumber,
        System.Random random)
    {
        if (enemies == null || random == null)
            return null;

        double totalWeight = 0;

        foreach (EnemyData enemy in enemies)
        {
            if (IsEligible(enemy, waveNumber))
            {
                totalWeight += enemy.SpawnWeight;
            }
        }

        if (totalWeight <= 0)
            return null;

        double roll =
            random.NextDouble() * totalWeight;

        EnemyData lastEligible = null;

        foreach (EnemyData enemy in enemies)
        {
            if (!IsEligible(enemy, waveNumber))
                continue;

            lastEligible = enemy;

            if (roll < enemy.SpawnWeight)
            {
                return enemy;
            }

            roll -= enemy.SpawnWeight;
        }

        return lastEligible;
    }

    private static bool IsEligible(
        EnemyData enemy,
        int waveNumber)
    {
        return enemy != null &&
               enemy.EnemyPrefab != null &&
               enemy.SpawnWeight > 0 &&
               waveNumber >= enemy.FirstWave;
    }
}
