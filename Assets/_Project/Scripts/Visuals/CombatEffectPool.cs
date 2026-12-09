using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class CombatEffectPool : MonoBehaviour
{
    [SerializeField] private PooledCombatEffect[] prewarmEffects;
    [SerializeField, Min(0)] private int prewarmPerEffect = 4;
    [SerializeField, Min(1)] private int maxInstances = 64;

    private readonly Dictionary<PooledCombatEffect, ObjectPool<PooledCombatEffect>> pools =
        new Dictionary<PooledCombatEffect, ObjectPool<PooledCombatEffect>>();
    private readonly HashSet<PooledCombatEffect> active = new HashSet<PooledCombatEffect>();

    public int ActiveCount => active.Count;
    public int TotalCount { get; private set; }
    public int SkippedCount { get; private set; }

    private void Awake()
    {
        if (prewarmEffects == null) return;
        var temporary = new List<PooledCombatEffect>();
        foreach (var prefab in prewarmEffects)
        {
            if (prefab == null) continue;
            var pool = GetPool(prefab);
            temporary.Clear();
            for (int i = 0; i < prewarmPerEffect && TotalCount < maxInstances; i++)
                temporary.Add(pool.Get());
            foreach (var effect in temporary) pool.Release(effect);
        }
    }

    private ObjectPool<PooledCombatEffect> GetPool(PooledCombatEffect prefab)
    {
        if (pools.TryGetValue(prefab, out var pool)) return pool;
        pool = new ObjectPool<PooledCombatEffect>(
            () => Create(prefab),
            actionOnGet: null,
            actionOnRelease: effect => effect.gameObject.SetActive(false),
            actionOnDestroy: effect => { TotalCount--; Destroy(effect.gameObject); },
            collectionCheck: true,
            defaultCapacity: 4,
            maxSize: Mathf.Max(1, maxInstances));
        pools.Add(prefab, pool);
        return pool;
    }

    private PooledCombatEffect Create(PooledCombatEffect prefab)
    {
        var effect = Instantiate(prefab, transform);
        effect.Initialize(this, prefab);
        effect.gameObject.SetActive(false);
        TotalCount++;
        return effect;
    }

    public bool Play(PooledCombatEffect prefab, Vector3 position, Quaternion rotation)
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0f || prefab == null) return false;
        var pool = GetPool(prefab);
        if (pool.CountInactive == 0 && TotalCount >= maxInstances)
        {
            SkippedCount++;
            return false;
        }
        var effect = pool.Get();
        active.Add(effect);
        effect.Play(position, rotation);
        return true;
    }

    public void Release(PooledCombatEffect effect)
    {
        if (effect != null && active.Remove(effect))
            pools[effect.SourcePrefab].Release(effect);
    }

    private void OnDestroy()
    {
        foreach (var pool in pools.Values) pool.Clear();
        pools.Clear();
        active.Clear();
    }
}
