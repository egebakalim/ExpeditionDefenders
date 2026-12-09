using System;
using UnityEngine;

public class GoldManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemySpawner enemySpawner;

    [Header("Economy Settings")]
    [SerializeField, Min(0)]
    private int startingGold = 350;

    [Tooltip("Fallback reward for legacy SpawnEnemy() calls without EnemyData.")]
    [SerializeField, Min(0)]
    private int goldPerKill = 10;

    public int CurrentGold { get; private set; }

    public event Action<int> OnGoldChanged;

    private void Awake()
    {
        CurrentGold = Mathf.Max(0, startingGold);

        Debug.Log($"Starting gold: {CurrentGold}");
    }

    private void OnEnable()
    {
        if (enemySpawner == null)
        {
            Debug.LogError(
                "GoldManager requires an EnemySpawner.",
                this);

            enabled = false;
            return;
        }

        enemySpawner.EnemyKilledWithReward += HandleEnemyKilled;
    }

    private void OnDisable()
    {
        if (enemySpawner != null)
        {
            enemySpawner.EnemyKilledWithReward -= HandleEnemyKilled;
        }
    }

    private void HandleEnemyKilled(int? reward)
    {
        AddGold(reward ?? goldPerKill);
    }

    public bool CanAfford(int amount)
    {
        return isActiveAndEnabled &&
               amount >= 0 &&
               CurrentGold >= amount;
    }

    public bool TrySpend(int amount)
    {
        if (!CanAfford(amount))
            return false;

        CurrentGold -= amount;

        NotifyGoldChanged();

        return true;
    }

    public void AddGold(int amount)
    {
        if (!isActiveAndEnabled || amount <= 0)
            return;

        CurrentGold += amount;

        NotifyGoldChanged();
    }

    private void NotifyGoldChanged()
    {
        Debug.Log($"Current gold: {CurrentGold}");

        OnGoldChanged?.Invoke(CurrentGold);
    }
}
