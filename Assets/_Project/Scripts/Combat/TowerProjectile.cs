
using System;
using UnityEngine;

public class TowerProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField, Min(0.1f)]
    private float maxLifetime = 5f;

    [SerializeField]
    private float targetHeight = 1f;

    public event Action<Vector3> Launched;
    public event Action<bool, Vector3> Finished;

    private EnemyHealth target;
    private EnemyMovement targetMovement;
    private EnemyVisualFeedback targetVisual;
    private uint targetLifeVersion;

    private float damage;
    private float moveSpeed;
    private float remainingLifetime;

    private bool isFlying;

    private Action<EnemyHealth, Vector3, float>
        impactCallback;

    private Action<TowerProjectile>
        releaseCallback;

    public void Launch(
        EnemyHealth newTarget,
        Vector3 origin,
        float projectileDamage,
        float projectileSpeed,
        Action<EnemyHealth, Vector3, float> onImpact,
        Action<TowerProjectile> onRelease)
    {
        target = newTarget;
        targetMovement = target != null ? target.GetComponent<EnemyMovement>() : null;
        targetVisual = target != null ? target.GetComponent<EnemyVisualFeedback>() : null;

        targetLifeVersion = target != null
            ? target.LifeVersion
            : 0;

        damage = projectileDamage;

        moveSpeed = Mathf.Max(
            0.1f, projectileSpeed);

        remainingLifetime = maxLifetime;

        impactCallback = onImpact;
        releaseCallback = onRelease;

        transform.position = origin;
        if (target != null)
        {
            Vector3 direction = TargetPosition() - origin;
            if (direction.sqrMagnitude > .0001f)
                transform.rotation = Quaternion.LookRotation(direction);
        }

        isFlying = true;
        Launched?.Invoke(origin);
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;

        if (!isFlying || deltaTime <= 0f)
            return;

        if (!IsTargetValid())
        {
            Finish(false);
            return;
        }

        remainingLifetime -= deltaTime;

        if (remainingLifetime <= 0f)
        {
            Finish(false);
            return;
        }

        Vector3 targetPosition = TargetPosition();

        Vector3 direction =
            targetPosition - transform.position;

        float movementStep =
            moveSpeed * deltaTime;

        if (direction.sqrMagnitude <=
            movementStep * movementStep)
        {
            transform.position = targetPosition;

            Finish(true);
            return;
        }

        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation =
                Quaternion.LookRotation(direction);
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            movementStep);
    }

    private Vector3 TargetPosition() => targetVisual != null ? targetVisual.ImpactPosition :
        target.transform.position + Vector3.up * targetHeight;

    private bool IsTargetValid()
    {
        return target != null &&
               target.isActiveAndEnabled &&
               !target.IsDead &&
               (targetMovement == null || !targetMovement.HasReachedEnd) &&
               target.LifeVersion ==
                   targetLifeVersion;
    }

    private void Finish(bool hitTarget)
    {
        if (!isFlying)
            return;

        isFlying = false;

        EnemyHealth hitEnemy = target;
        Vector3 hitPosition = transform.position;

        var onImpact = impactCallback;
        var onRelease = releaseCallback;

        float hitDamage = damage;

        target = null;
        targetMovement = null;
        targetVisual = null;
        impactCallback = null;
        releaseCallback = null;

        try
        {
            if (hitTarget && hitEnemy != null)
            {
                onImpact?.Invoke(
                    hitEnemy,
                    hitPosition,
                    hitDamage);
            }
        }
        finally
        {
            try
            {
                Finished?.Invoke(hitTarget, hitPosition);
            }
            finally
            {
                if (onRelease != null)
                    onRelease.Invoke(this);
                else
                    gameObject.SetActive(false);
            }
        }
    }
}
