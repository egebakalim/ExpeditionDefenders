
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class EnemySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyMovement enemyPrefab;
    [SerializeField] private WaypointPath path;

    [Header("Pool Settings")]
    [SerializeField, Min(0)]
    private int prewarmCount = 4;

    private const int MaxRetainedEnemies = 128;

    private ObjectPool<EnemyMovement> pool;

    private bool spawningAllowed = true;

    private readonly HashSet<EnemyMovement> activeEnemies =
        new HashSet<EnemyMovement>();

    public int ActiveCount => activeEnemies.Count;
    public int InactiveCount => pool?.CountInactive ?? 0;
    public int TotalCount => pool?.CountAll ?? 0;

    public event Action EnemyKilled;
    public event Action EnemyEscaped;

    private void Awake()
    {
        if (enemyPrefab == null || path == null ||
            enemyPrefab.GetComponent<EnemyHealth>() == null)
        {
            Debug.LogError(
                "EnemySpawner references are invalid.", this);

            enabled = false;
            return;
        }

        pool = new ObjectPool<EnemyMovement>(
            createFunc: CreateEnemy,
            actionOnGet: null,
            actionOnRelease: DeactivateEnemy,
            actionOnDestroy: DestroyEnemy,
            collectionCheck: true,
            defaultCapacity: Mathf.Max(1, prewarmCount),
            maxSize: MaxRetainedEnemies
        );

        PrewarmPool();
    }

    private EnemyMovement CreateEnemy()
    {
        EnemyMovement enemy =
            Instantiate(enemyPrefab, transform);

        enemy.gameObject.SetActive(false);

        return enemy;
    }

    private void PrewarmPool()
    {
        int count = Mathf.Clamp(
            prewarmCount, 0, MaxRetainedEnemies);

        List<EnemyMovement> temporaryEnemies =
            new List<EnemyMovement>();

        for (int i = 0; i < count; i++)
        {
            temporaryEnemies.Add(pool.Get());
        }

        foreach (EnemyMovement enemy in temporaryEnemies)
        {
            pool.Release(enemy);
        }
    }

    public EnemyMovement SpawnEnemy()
    {
        if (!spawningAllowed)
            return null;

        if (pool == null || path == null || path.Count < 2)
        {
            Debug.LogError("Cannot spawn enemy.", this);
            return null;
        }

        EnemyMovement enemy = pool.Get();

        EnemyHealth health =
            enemy.GetComponent<EnemyHealth>();

        enemy.GetComponent<EnemyStatusEffects>()?.ClearEffects();
        health.ResetHealth();
        enemy.Initialize(path);

        health.OnDied += HandleEnemyDeath;
        enemy.OnReachedEnd += HandleEnemyReachedEnd;

        activeEnemies.Add(enemy);

        enemy.gameObject.SetActive(true);

        return enemy;
    }

    public void StopSpawning()
    {
        spawningAllowed = false;
    }

    private void HandleEnemyDeath(EnemyHealth health)
    {
        EnemyMovement enemy =
            health.GetComponent<EnemyMovement>();

        if (ReturnEnemy(enemy))
        {
            EnemyKilled?.Invoke();
        }
    }

    private void HandleEnemyReachedEnd(EnemyMovement enemy)
    {
        if (ReturnEnemy(enemy))
        {
            EnemyEscaped?.Invoke();
        }
    }

    private bool ReturnEnemy(EnemyMovement enemy)
    {
        if (!activeEnemies.Remove(enemy))
            return false;

        EnemyHealth health =
            enemy.GetComponent<EnemyHealth>();

        health.OnDied -= HandleEnemyDeath;
        enemy.OnReachedEnd -= HandleEnemyReachedEnd;

        pool.Release(enemy);

        return true;
    }

    private void DeactivateEnemy(EnemyMovement enemy)
    {
        enemy.gameObject.SetActive(false);
    }

    private void DestroyEnemy(EnemyMovement enemy)
    {
        if (enemy != null)
            Destroy(enemy.gameObject);
    }

    private void OnDestroy()
    {
        pool?.Clear();
    }
}
