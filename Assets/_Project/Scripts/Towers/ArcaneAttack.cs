
using UnityEngine;

[DisallowMultipleComponent]
public class ArcaneAttack : MonoBehaviour,
    ITowerAttackBehaviour
{
    // Positions are captured before synchronous damage/pooling callbacks. Presentation owns no enemy reference.
    public event System.Action<Vector3, Vector3, bool> BeamFired;
    [Header("Arcane Settings")]
    [SerializeField, Min(1f)]
    private float bossDamageMultiplier = 2f;
    public float BossDamageMultiplier => bossDamageMultiplier;

    public bool TryAttack(
        EnemyHealth target,
        Vector3 origin,
        float damage)
    {
        if (!isActiveAndEnabled ||
            Time.timeScale <= 0f ||
            target == null ||
            !target.isActiveAndEnabled ||
            target.IsDead ||
            damage <= 0f ||
            float.IsNaN(damage) ||
            float.IsInfinity(damage))
        {
            return false;
        }

        EnemyMovement movement =
            target.GetComponent<EnemyMovement>();

        if (movement == null ||
            movement.HasReachedEnd)
        {
            return false;
        }

        BossAbilityController boss =
            target.GetComponent<BossAbilityController>();

        bool isBoss =
            boss != null &&
            boss.IsInitialized;

        float finalDamage = isBoss
            ? damage * bossDamageMultiplier
            : damage;

        var visual = target.GetComponent<EnemyVisualFeedback>();
        Vector3 impact = visual != null ? visual.ImpactPosition : target.transform.position + Vector3.up;
        target.TakeDamage(finalDamage);
        BeamFired?.Invoke(origin, impact, isBoss);

        return true;
    }
}
