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
    [SerializeField, Min(0)] private int prewarmCount = 4;
    [SerializeField] private bool logSpawnStats;

    private const int MaxRetainedEnemies = 128;
    private bool spawningAllowed = true;
    private bool expeditionEnded;
    private Transform inactiveCreationRoot;

    private readonly Dictionary<EnemyMovement, ObjectPool<EnemyMovement>> pools =
        new Dictionary<EnemyMovement, ObjectPool<EnemyMovement>>();

    private readonly Dictionary<EnemyMovement, ActiveEnemy> activeEnemies =
        new Dictionary<EnemyMovement, ActiveEnemy>();

    private readonly struct ActiveEnemy
    {
        public readonly ObjectPool<EnemyMovement> Pool;
        public readonly int? KillReward;
        public readonly int? CastleDamage;

        public ActiveEnemy(ObjectPool<EnemyMovement> pool, int? killReward, int? castleDamage)
        {
            Pool = pool;
            KillReward = killReward;
            CastleDamage = castleDamage;
        }
    }

    // Presentation notifications are published only after initialization succeeds.
    public event Action<EnemyMovement, BossDefinition> BossSpawned;
    public event Action<EnemyMovement> BossReturned;
    public EnemyMovement ActiveBoss { get; private set; }
    public BossDefinition ActiveBossDefinition { get; private set; }

    // Authoritative counters are updated before result-triggering events.
    public int TotalKills { get; private set; }
    public int TotalEscaped { get; private set; }
    public int BossesKilled { get; private set; }
    public int BossesEscaped { get; private set; }

    public int ActiveCount => activeEnemies.Count;
    public int PoolCount => pools.Count;

    public int InactiveCount
    {
        get
        {
            int count = 0;
            foreach (var pool in pools.Values)
                count += pool.CountInactive;
            return count;
        }
    }

    public int TotalCount
    {
        get
        {
            int count = 0;
            foreach (var pool in pools.Values)
                count += pool.CountAll;
            return count;
        }
    }

    // Preserve the old notification API for other gameplay systems and tests.
    public event Action EnemyKilled;
    public event Action EnemyEscaped;

    // Null indicates a legacy spawn using GoldManager's default kill reward.
    public event Action<int?> EnemyKilledWithReward;

    // Null uses GameManager's legacy/default escape damage.
    public event Action<int?> EnemyEscapedWithDamage;

    private void Awake()
    {
        if (enemyPrefab == null || path == null ||
            enemyPrefab.GetComponent<EnemyHealth>() == null)
        {
            Debug.LogError("EnemySpawner references are invalid.", this);
            enabled = false;
            return;
        }

        // Instantiate inactive so OnEnable cannot see stale/uninitialized stats.
        GameObject creationRoot = new GameObject("InactiveEnemyCreation");
        creationRoot.SetActive(false);
        creationRoot.transform.SetParent(transform, false);
        inactiveCreationRoot = creationRoot.transform;

        GetOrCreatePool(enemyPrefab);
    }

    private ObjectPool<EnemyMovement> GetOrCreatePool(EnemyMovement prefab)
    {
        if (pools.TryGetValue(prefab, out var existingPool))
            return existingPool;

        int count = Mathf.Clamp(prewarmCount, 0, MaxRetainedEnemies);
        var pool = new ObjectPool<EnemyMovement>(
            createFunc: () => CreateEnemy(prefab),
            actionOnGet: null,
            actionOnRelease: DeactivateEnemy,
            actionOnDestroy: DestroyEnemy,
            collectionCheck: true,
            defaultCapacity: Mathf.Max(1, count),
            maxSize: MaxRetainedEnemies);

        pools.Add(prefab, pool);
        PrewarmPool(pool, count);
        return pool;
    }

    private EnemyMovement CreateEnemy(EnemyMovement prefab)
    {
        EnemyMovement enemy = Instantiate(prefab, inactiveCreationRoot);
        enemy.gameObject.SetActive(false);
        enemy.transform.SetParent(transform, false);
        return enemy;
    }

    private static void PrewarmPool(ObjectPool<EnemyMovement> pool, int count)
    {
        // Get all objects before releasing any, otherwise the same one is reused.
        var temporaryEnemies = new List<EnemyMovement>(count);
        for (int i = 0; i < count; i++)
            temporaryEnemies.Add(pool.Get());

        foreach (EnemyMovement enemy in temporaryEnemies)
            pool.Release(enemy);
    }

    // Legacy overload for EnemySpawnTester and existing regression tools.
    public EnemyMovement SpawnEnemy()
    {
        return SpawnInternal(enemyPrefab, null, null);
    }

    public EnemyMovement SpawnEnemy(EnemyData data, EnemySpawnStats stats)
    {
        if (data == null)
        {
            Debug.LogError("Cannot spawn enemy: EnemyData is missing.", this);
            return null;
        }

        if (!IsPositiveFinite(stats.MaxHealth) ||
            !IsPositiveFinite(stats.MoveSpeed) || stats.KillReward < 0)
        {
            Debug.LogError($"Invalid spawn stats for {data.EnemyName}.", this);
            return null;
        }

        return SpawnInternal(data.EnemyPrefab, stats, data.EnemyName);
    }

    public EnemyMovement SpawnBoss(BossDefinition boss, EnemySpawnStats stats,
        Action<EnemyData, int> onSummonRequested)
    {
        if (boss == null || boss.EnemyData == null ||
            boss.EnemyData.EnemyPrefab == null ||
            boss.CastleDamage < 1 ||
            !IsPositiveFinite(stats.MaxHealth) ||
            !IsPositiveFinite(stats.MoveSpeed) || stats.KillReward < 0)
        {
            Debug.LogError("Cannot spawn boss: invalid configuration.", this);
            return null;
        }

        EnemyMovement prefab = boss.EnemyData.EnemyPrefab;
        BossAbilityController ability = prefab.GetComponent<BossAbilityController>();
        if (ability == null || !ability.enabled || !prefab.gameObject.activeSelf)
        {
            Debug.LogError("Boss prefab requires an enabled BossAbilityController.", prefab);
            return null;
        }

        return SpawnInternal(prefab, stats, boss.EnemyData.EnemyName,
            boss, onSummonRequested);
    }

    private static bool IsPositiveFinite(float value)
    {
        return value > 0f && !float.IsInfinity(value) && !float.IsNaN(value);
    }

    private EnemyMovement SpawnInternal(EnemyMovement prefab,
        EnemySpawnStats? stats, string enemyName,
        BossDefinition boss = null,
        Action<EnemyData, int> onSummonRequested = null)
    {
        if (!spawningAllowed || !isActiveAndEnabled)
            return null;

        if (prefab == null || prefab.GetComponent<EnemyHealth>() == null ||
            path == null || path.Count < 2 || inactiveCreationRoot == null)
        {
            Debug.LogError("Cannot spawn enemy: invalid prefab or path.", this);
            return null;
        }

        ObjectPool<EnemyMovement> pool = GetOrCreatePool(prefab);
        EnemyMovement enemy = pool.Get();
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();

        enemy.GetComponent<EnemyStatusEffects>()?.ClearEffects();

        int? killReward = null;
        if (stats.HasValue)
        {
            EnemySpawnStats values = stats.Value;
            health.ResetHealth(values.MaxHealth);
            enemy.Initialize(path, values.MoveSpeed);
            killReward = values.KillReward;
        }
        else
        {
            health.ResetHealth();
            enemy.Initialize(path);
        }

        health.OnDied += HandleEnemyDeath;
        enemy.OnReachedEnd += HandleEnemyReachedEnd;
        int? castleDamage = boss != null ? (int?)boss.CastleDamage : null;
        activeEnemies.Add(enemy, new ActiveEnemy(pool, killReward, castleDamage));

        if (logSpawnStats)
        {
            string rewardLabel = killReward.HasValue
                ? killReward.Value.ToString() : "default";
            Debug.Log($"Spawn {enemyName ?? prefab.name} | " +
                $"HP: {health.MaxHealth:F0} | Speed: {enemy.BaseMoveSpeed:F2} | " +
                $"Gold: {rewardLabel} | ID: {enemy.GetInstanceID()} | " +
                $"LifeVersion: {health.LifeVersion} | Pools: {PoolCount}", enemy);
        }

        uint spawnLifeVersion = health.LifeVersion;
        enemy.gameObject.SetActive(true);

        // Initialize abilities only after Awake and OnEnable have run.
        // A callback could theoretically resolve the enemy during activation.
        if (!activeEnemies.ContainsKey(enemy) ||
            health.LifeVersion != spawnLifeVersion)
            return null;

        if (boss != null)
        {
            BossAbilityController ability = enemy.GetComponent<BossAbilityController>();
            ability.Initialize(boss, onSummonRequested);

            if (!ability.IsInitialized)
            {
                ReturnEnemy(enemy, out _);
                Debug.LogError("Boss ability initialization failed.", this);
                return null;
            }

            ActiveBoss = enemy;
            ActiveBossDefinition = boss;
            BossSpawned?.Invoke(enemy, boss);

            Debug.Log($"Boss spawned: {enemyName} | HP: {health.MaxHealth:F0} | " +
                $"Ability: {boss.Ability} | Castle damage: {boss.CastleDamage}", enemy);
        }

        return enemy;
    }

    public void StopSpawning()
    {
        spawningAllowed = false;
    }

    // Unlike StopSpawning(), a terminal result also freezes recorded outcomes.
    // Any late same-frame return can still recycle its object, but earns no gold.
    public void EndExpedition()
    {
        spawningAllowed = false;
        expeditionEnded = true;
    }

    private void HandleEnemyDeath(EnemyHealth health)
    {
        EnemyMovement enemy = health.GetComponent<EnemyMovement>();
        if (ReturnEnemy(enemy, out ActiveEnemy record))
        {
            if (expeditionEnded) return;
            TotalKills++;
            // Only SpawnBoss supplies a non-null CastleDamage in the ownership record.
            if (record.CastleDamage.HasValue) BossesKilled++;
            EnemyKilledWithReward?.Invoke(record.KillReward);
            EnemyKilled?.Invoke();
        }
    }

    private void HandleEnemyReachedEnd(EnemyMovement enemy)
    {
        if (ReturnEnemy(enemy, out ActiveEnemy record))
        {
            if (expeditionEnded) return;
            TotalEscaped++;
            if (record.CastleDamage.HasValue) BossesEscaped++;
            // Count the escape before castle damage can synchronously cause defeat.
            EnemyEscapedWithDamage?.Invoke(record.CastleDamage);
            EnemyEscaped?.Invoke();
        }
    }

    private bool ReturnEnemy(EnemyMovement enemy, out ActiveEnemy record)
    {
        record = default;
        if (enemy == null || !activeEnemies.TryGetValue(enemy, out record))
            return false;

        // Remove ownership first, so repeated callbacks cannot release twice.
        activeEnemies.Remove(enemy);
        Unsubscribe(enemy);
        if (ActiveBoss == enemy)
        {
            ActiveBoss = null;
            ActiveBossDefinition = null;
            BossReturned?.Invoke(enemy);
        }
        record.Pool.Release(enemy);
        return true;
    }

    private void Unsubscribe(EnemyMovement enemy)
    {
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
            health.OnDied -= HandleEnemyDeath;
        enemy.OnReachedEnd -= HandleEnemyReachedEnd;
    }

    private static void DeactivateEnemy(EnemyMovement enemy)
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
        spawningAllowed = false;
        foreach (EnemyMovement enemy in activeEnemies.Keys)
        {
            if (enemy != null)
                Unsubscribe(enemy);
        }
        activeEnemies.Clear();

        foreach (var pool in pools.Values)
            pool.Clear();
        pools.Clear();
        // Active instances are children of this spawner and are destroyed with it.
    }
}
