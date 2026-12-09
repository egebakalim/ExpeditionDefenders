
using UnityEngine;

public interface ITowerAttackBehaviour
{
    bool TryAttack(
        EnemyHealth target,
        Vector3 origin,
        float damage);
}
