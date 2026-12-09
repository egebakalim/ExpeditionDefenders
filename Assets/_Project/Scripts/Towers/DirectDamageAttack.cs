
using UnityEngine;

public class DirectDamageAttack :
    MonoBehaviour, ITowerAttackBehaviour
{
    public bool TryAttack(
        EnemyHealth target,
        Vector3 origin,
        float damage)
    {
        if (target == null ||
            target.IsDead ||
            !target.isActiveAndEnabled)
        {
            return false;
        }

        target.TakeDamage(damage);

        return true;
    }
}
