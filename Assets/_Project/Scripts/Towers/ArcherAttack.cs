
using System;
using UnityEngine;

public class ArcherAttack :
    MonoBehaviour, ITowerAttackBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private TowerProjectile projectilePrefab;

    [SerializeField, Min(0.1f)]
    private float projectileSpeed = 18f;

    [Header("Debug")]
    [SerializeField] private bool logImpacts = true;

    private ProjectilePool projectilePool;

    private void Awake()
    {
        projectilePool =
            FindFirstObjectByType<ProjectilePool>();

        if (projectilePool == null ||
            projectilePrefab == null)
        {
            Debug.LogError(
                "ArcherAttack requires a ProjectilePool " +
                "and projectile prefab.",
                this);

            enabled = false;
        }
    }

    public bool TryAttack(
        EnemyHealth target,
        Vector3 origin,
        float damage)
    {
        if (!isActiveAndEnabled ||
            projectilePool == null ||
            projectilePrefab == null ||
            target == null ||
            target.IsDead ||
            !target.isActiveAndEnabled)
        {
            return false;
        }

        Action<EnemyHealth, Vector3, float> impact =
            ApplyDamage;

        if (logImpacts)
        {
            impact = ApplyDamageAndLog;
        }

        return projectilePool.TryLaunch(
            projectilePrefab,
            target,
            origin,
            damage,
            projectileSpeed,
            impact);
    }

    private static void ApplyDamage(
        EnemyHealth target,
        Vector3 impactPosition,
        float damage)
    {
        if (target == null ||
            target.IsDead ||
            !target.isActiveAndEnabled)
        {
            return;
        }

        target.TakeDamage(damage);
    }

    private static void ApplyDamageAndLog(
        EnemyHealth target,
        Vector3 impactPosition,
        float damage)
    {
        if (target == null ||
            target.IsDead ||
            !target.isActiveAndEnabled)
        {
            return;
        }

        target.TakeDamage(damage);

        Debug.Log(
            $"Arrow hit {target.name} | " +
            $"Damage: {damage} | " +
            $"HP: {target.CurrentHealth}/" +
            $"{target.MaxHealth}");
    }
}
