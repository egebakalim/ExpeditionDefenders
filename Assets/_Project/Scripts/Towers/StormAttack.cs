using System;
using UnityEngine;

[DisallowMultipleComponent]
public class StormAttack : MonoBehaviour, ITowerAttackBehaviour
{
    private static readonly Unity.Profiling.ProfilerMarker PerformanceMarker = new Unity.Profiling.ProfilerMarker("ED.Storm");

    [Header("Chain Lightning")]
    [SerializeField] private LayerMask enemyMask;
    [SerializeField, Range(1, 8)] private int maxTargets = 4;
    [SerializeField, Min(0.1f)] private float chainRadius = 3.5f;
    [SerializeField, Range(0.01f, 1f)] private float damageRetention = 0.7f;
    [SerializeField] private bool logHits;

    private Collider[] hitBuffer = new Collider[32];
    private readonly ChainTarget[] chain = new ChainTarget[8];
    private bool attacking;

    public int MaxTargets => Mathf.Clamp(maxTargets, 1, chain.Length);
    public float ChainRadius => chainRadius;
    public float DamageRetention => damageRetention;

    // Value-only presentation data remains valid after an enemy returns to its pool.
    public event Action<Vector3, Vector3> LightningSegmentFired;

    private struct ChainTarget
    {
        public EnemyHealth Health;
        public uint LifeVersion;
        public Vector3 Position;
        public Vector3 ImpactPosition;
    }

    public bool TryAttack(EnemyHealth target, Vector3 origin, float damage)
    {
        using var performanceSample = PerformanceMarker.Auto();
        if (!isActiveAndEnabled || attacking || Time.timeScale <= 0f ||
            !IsValidTarget(target) || enemyMask.value == 0 ||
            !IsPositiveFinite(damage) || !IsPositiveFinite(chainRadius) ||
            !IsPositiveFinite(damageRetention) || damageRetention > 1f)
            return false;

        attacking = true;
        int count = 0;
        try
        {
            // Select and snapshot the entire chain before damage callbacks can
            // kill, recycle or spawn enemies (including boss reinforcements).
            Physics.SyncTransforms();
            chain[count++] = Capture(target);
            while (count < MaxTargets)
            {
                EnemyHealth next = FindNearest(chain[count - 1].Position, count);
                if (next == null) break;
                chain[count++] = Capture(next);
            }

            float hitDamage = damage;
            Vector3 segmentOrigin = origin;
            bool hitAny = false;
            for (int i = 0; i < count; i++)
            {
                if (!isActiveAndEnabled || Time.timeScale <= 0f || hitDamage <= 0f)
                    break;

                ChainTarget entry = chain[i];
                EnemyHealth enemy = entry.Health;
                if (!IsValidTarget(enemy) || enemy.LifeVersion != entry.LifeVersion)
                    break; // Never hit a recycled life or bridge through an invalid link.

                enemy.TakeDamage(hitDamage);
                hitAny = true;
                Debug.DrawLine(segmentOrigin, entry.ImpactPosition, Color.cyan, 0.35f);
                if (logHits)
                    Debug.Log($"Storm hit {i + 1}/{count} | Raw damage: {hitDamage:0.##}", this);
                LightningSegmentFired?.Invoke(segmentOrigin, entry.ImpactPosition);
                segmentOrigin = entry.ImpactPosition;
                hitDamage *= damageRetention;
            }
            return hitAny;
        }
        finally
        {
            Array.Clear(chain, 0, count);
            attacking = false;
        }
    }

    private EnemyHealth FindNearest(Vector3 center, int selectedCount)
    {
        int hits;
        while (true)
        {
            hits = Physics.OverlapSphereNonAlloc(center, chainRadius, hitBuffer,
                enemyMask, QueryTriggerInteraction.Collide);
            if (hits < hitBuffer.Length) break;
            Array.Resize(ref hitBuffer, hitBuffer.Length * 2);
        }

        EnemyHealth nearest = null;
        float nearestDistance = float.PositiveInfinity;
        float radiusSquared = chainRadius * chainRadius;
        for (int i = 0; i < hits; i++)
        {
            Collider hit = hitBuffer[i];
            if (hit == null) continue;
            EnemyHealth candidate = hit.GetComponentInParent<EnemyHealth>();
            if (!IsValidTarget(candidate) || AlreadySelected(candidate, selectedCount))
                continue;

            float distance = (candidate.transform.position - center).sqrMagnitude;
            if (distance > radiusSquared) continue;
            if (nearest == null || distance < nearestDistance ||
                (distance == nearestDistance && candidate.GetInstanceID() < nearest.GetInstanceID()))
            {
                nearest = candidate;
                nearestDistance = distance;
            }
        }
        Array.Clear(hitBuffer, 0, hits);
        return nearest;
    }

    private bool AlreadySelected(EnemyHealth enemy, int count)
    {
        for (int i = 0; i < count; i++)
            if (chain[i].Health == enemy) return true;
        return false;
    }

    private static ChainTarget Capture(EnemyHealth enemy)
    {
        var visual = enemy.GetComponent<EnemyVisualFeedback>();
        Vector3 position = enemy.transform.position;
        return new ChainTarget
        {
            Health = enemy,
            LifeVersion = enemy.LifeVersion,
            Position = position,
            ImpactPosition = visual != null ? visual.ImpactPosition : position + Vector3.up
        };
    }

    private static bool IsValidTarget(EnemyHealth enemy)
    {
        if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsDead) return false;
        var movement = enemy.GetComponent<EnemyMovement>();
        return movement != null && !movement.HasReachedEnd;
    }

    private static bool IsPositiveFinite(float value) =>
        value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
}
