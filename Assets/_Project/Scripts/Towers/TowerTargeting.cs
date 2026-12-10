
using System;
using UnityEngine;

public class TowerTargeting : MonoBehaviour
{
    private static readonly Unity.Profiling.ProfilerMarker PerformanceMarker = new Unity.Profiling.ProfilerMarker("ED.Targeting");

    [Header("Targeting Settings")]
    [SerializeField] private LayerMask enemyMask;

    private Collider[] hitBuffer = new Collider[32];

    public EnemyHealth FindTarget(float range)
    {
        using var performanceSample = PerformanceMarker.Auto();
        // EnemyMovement changes transforms directly. Flush those changes before
        // querying collider positions when automatic physics syncing is disabled.
        Physics.SyncTransforms();

        int hitCount;

        while (true)
        {
            hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                range,
                hitBuffer,
                enemyMask,
                QueryTriggerInteraction.Collide);

            if (hitCount < hitBuffer.Length)
                break;

            Array.Resize(
                ref hitBuffer,
                hitBuffer.Length * 2);
        }

        EnemyHealth bestTarget = null;

        float bestProgress = -1f;
        float bestDistance = float.MaxValue;
        float rangeSquared = range * range;

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = hitBuffer[i];

            if (hit == null)
                continue;

            EnemyHealth health =
                hit.GetComponentInParent<EnemyHealth>();

            if (health == null ||
                health.IsDead ||
                !health.isActiveAndEnabled)
            {
                continue;
            }

            EnemyMovement movement =
                health.GetComponent<EnemyMovement>();

            if (movement == null ||
                movement.HasReachedEnd)
            {
                continue;
            }

            float distanceSquared =
                (health.transform.position -
                 transform.position).sqrMagnitude;

            if (distanceSquared > rangeSquared)
                continue;

            float progress = movement.PathProgress;

            if (progress > bestProgress ||
                (Mathf.Approximately(
                    progress, bestProgress) &&
                 distanceSquared < bestDistance))
            {
                bestTarget = health;
                bestProgress = progress;
                bestDistance = distanceSquared;
            }
        }

        return bestTarget;
    }
}
