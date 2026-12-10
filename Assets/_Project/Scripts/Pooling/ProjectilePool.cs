
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class ProjectilePool : MonoBehaviour
{
    private static readonly Unity.Profiling.ProfilerMarker PerformanceMarker = new Unity.Profiling.ProfilerMarker("ED.ProjectileLaunch");
    [Header("Prewarming")]
    [SerializeField] private TowerProjectile arrowPrefab;

    [SerializeField, Min(0)]
    private int prewarmCount = 8;

    [Header("Debug")]
    [SerializeField] private bool logPoolActivity = true;

    private const int MaxRetainedProjectiles = 128;

    private readonly Dictionary<
        TowerProjectile,
        ObjectPool<TowerProjectile>> pools = new();

    private void Awake()
    {
        if (arrowPrefab != null)
        {
            Prewarm(arrowPrefab, prewarmCount);
        }
    }

    private ObjectPool<TowerProjectile> GetPool(
        TowerProjectile prefab)
    {
        if (pools.TryGetValue(prefab, out var existingPool))
        {
            return existingPool;
        }

        var newPool = new ObjectPool<TowerProjectile>(
            createFunc: () => CreateProjectile(prefab),
            actionOnGet: null,
            actionOnRelease: DeactivateProjectile,
            actionOnDestroy: DestroyProjectile,
            collectionCheck: true,
            defaultCapacity: 8,
            maxSize: MaxRetainedProjectiles
        );

        pools.Add(prefab, newPool);

        return newPool;
    }

    private TowerProjectile CreateProjectile(
        TowerProjectile prefab)
    {
        TowerProjectile projectile =
            Instantiate(prefab, transform);

        projectile.gameObject.SetActive(false);

        return projectile;
    }

    private void Prewarm(
        TowerProjectile prefab,
        int count)
    {
        ObjectPool<TowerProjectile> pool =
            GetPool(prefab);

        count = Mathf.Clamp(
            count, 0, MaxRetainedProjectiles);

        List<TowerProjectile> temporaryProjectiles =
            new List<TowerProjectile>();

        for (int i = 0; i < count; i++)
        {
            temporaryProjectiles.Add(pool.Get());
        }

        foreach (TowerProjectile projectile
                 in temporaryProjectiles)
        {
            pool.Release(projectile);
        }

        if (logPoolActivity)
        {
            Debug.Log(
                $"Prewarmed {count} projectiles: " +
                $"{prefab.name}");
        }
    }

    public bool TryLaunch(
        TowerProjectile prefab,
        EnemyHealth target,
        Vector3 origin,
        float damage,
        float speed,
        Action<EnemyHealth, Vector3, float> onImpact)
    {
        using var performanceSample = PerformanceMarker.Auto();
        if (!isActiveAndEnabled ||
            Time.timeScale <= 0f ||
            prefab == null ||
            target == null ||
            target.IsDead ||
            !target.isActiveAndEnabled ||
            onImpact == null)
        {
            return false;
        }

        ObjectPool<TowerProjectile> pool =
            GetPool(prefab);

        TowerProjectile projectile = pool.Get();

        projectile.Launch(
            target,
            origin,
            damage,
            speed,
            onImpact,
            pool.Release);

        projectile.gameObject.SetActive(true);

        if (logPoolActivity)
        {
            Debug.Log(
                $"Projectile ID: " +
                $"{projectile.GetInstanceID()} | " +
                $"Active: {pool.CountActive} | " +
                $"Inactive: {pool.CountInactive} | " +
                $"Total: {pool.CountAll}");
        }

        return true;
    }

    private void DeactivateProjectile(
        TowerProjectile projectile)
    {
        projectile.gameObject.SetActive(false);
    }

    private void DestroyProjectile(
        TowerProjectile projectile)
    {
        if (projectile != null)
        {
            Destroy(projectile.gameObject);
        }
    }

    private void OnDestroy()
    {
        foreach (var pool in pools.Values)
        {
            pool.Clear();
        }

        pools.Clear();
    }
}
