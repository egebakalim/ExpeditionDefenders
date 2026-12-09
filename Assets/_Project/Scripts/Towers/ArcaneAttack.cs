
using UnityEngine;

[DisallowMultipleComponent]
public class ArcaneAttack : MonoBehaviour,
    ITowerAttackBehaviour
{
    [Header("Arcane Settings")]
    [SerializeField, Min(1f)]
    private float bossDamageMultiplier = 2f;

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

        target.TakeDamage(finalDamage);

        return true;
    }
}
