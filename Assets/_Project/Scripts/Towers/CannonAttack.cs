
using System;
using System.Collections.Generic;
using UnityEngine;

public class CannonAttack :
    MonoBehaviour, ITowerAttackBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField]
    private TowerProjectile projectilePrefab;

    [SerializeField, Min(0.1f)]
    private float projectileSpeed = 12f;

    [Header("Explosion Settings")]
    [SerializeField, Min(0.1f)]
    private float explosionRadius = 2.5f;
    public float ExplosionRadius => explosionRadius;

    [SerializeField]
    private LayerMask enemyMask;

    [Header("Debug")]
    [SerializeField]
    private bool logImpacts = true;

    private ProjectilePool projectilePool;

    private Action<EnemyHealth, Vector3, float>
        impactCallback;

    private void Awake()
    {
        projectilePool =
            FindFirstObjectByType<ProjectilePool>();

        if (projectilePool == null ||
            projectilePrefab == null ||
            enemyMask.value == 0)
        {
            Debug.LogError(
                "CannonAttack references are missing.",
                this);

            enabled = false;
            return;
        }

        ExplosionEffect explosion = new ExplosionEffect(
            explosionRadius,
            enemyMask,
            logImpacts);

        impactCallback = explosion.Apply;
    }

    public bool TryAttack(
        EnemyHealth target,
        Vector3 origin,
        float damage)
    {
        if (!isActiveAndEnabled ||
            projectilePool == null ||
            target == null ||
            target.IsDead ||
            !target.isActiveAndEnabled)
        {
            return false;
        }

        return projectilePool.TryLaunch(
            projectilePrefab,
            target,
            origin,
            damage,
            projectileSpeed,
            impactCallback);
    }

    private sealed class ExplosionEffect
    {
        private readonly float radius;
        private readonly LayerMask mask;
        private readonly bool logImpacts;

        private Collider[] hitBuffer =
            new Collider[32];

        private readonly Dictionary<EnemyHealth, uint>
            affectedEnemies =
                new Dictionary<EnemyHealth, uint>();

        public ExplosionEffect(
            float radius,
            LayerMask mask,
            bool logImpacts)
        {
            this.radius = radius;
            this.mask = mask;
            this.logImpacts = logImpacts;
        }

        public void Apply(
            EnemyHealth primaryTarget,
            Vector3 impactPosition,
            float damage)
        {
            if (primaryTarget == null ||
                primaryTarget.IsDead ||
                !primaryTarget.isActiveAndEnabled)
            {
                return;
            }

            Vector3 center =
                primaryTarget.transform.position;

            Physics.SyncTransforms();

            int hitCount;

            while (true)
            {
                hitCount =
                    Physics.OverlapSphereNonAlloc(
                        center,
                        radius,
                        hitBuffer,
                        mask,
                        QueryTriggerInteraction.Collide);

                if (hitCount < hitBuffer.Length)
                    break;

                Array.Resize(
                    ref hitBuffer,
                    hitBuffer.Length * 2);
            }

            affectedEnemies.Clear();

            affectedEnemies.Add(
                primaryTarget,
                primaryTarget.LifeVersion);

            float radiusSquared = radius * radius;

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = hitBuffer[i];

                if (hit == null)
                    continue;

                EnemyHealth enemy =
                    hit.GetComponentInParent<EnemyHealth>();

                if (enemy == null ||
                    enemy.IsDead ||
                    !enemy.isActiveAndEnabled)
                {
                    continue;
                }

                float distanceSquared =
                    (enemy.transform.position -
                     center).sqrMagnitude;

                if (distanceSquared > radiusSquared)
                    continue;

                if (!affectedEnemies.ContainsKey(enemy))
                {
                    affectedEnemies.Add(
                        enemy,
                        enemy.LifeVersion);
                }
            }

            int damagedEnemies = 0;

            foreach (var entry in affectedEnemies)
            {
                EnemyHealth enemy = entry.Key;

                if (enemy == null ||
                    enemy.IsDead ||
                    !enemy.isActiveAndEnabled ||
                    enemy.LifeVersion != entry.Value)
                {
                    continue;
                }

                enemy.TakeDamage(damage);

                damagedEnemies++;

                if (logImpacts)
                {
                    Debug.Log(
                        $"Cannon hit {enemy.name} | " +
                        $"Damage: {damage} | " +
                        $"HP: {enemy.CurrentHealth}/" +
                        $"{enemy.MaxHealth}");
                }
            }

            affectedEnemies.Clear();

            if (logImpacts)
            {
                Debug.Log(
                    $"Cannon explosion | " +
                    $"Enemies damaged: {damagedEnemies} | " +
                    $"Radius: {radius}");
            }

            DrawExplosionCircle(center);
        }

        private void DrawExplosionCircle(Vector3 center)
        {
            const int segments = 24;

            center += Vector3.up * 0.05f;

            Vector3 previous =
                center + Vector3.right * radius;

            for (int i = 1; i <= segments; i++)
            {
                float angle =
                    i * Mathf.PI * 2f / segments;

                Vector3 next = center + new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);

                Debug.DrawLine(
                    previous,
                    next,
                    Color.red,
                    0.4f);

                previous = next;
            }
        }
    }
}
