using System;
using UnityEngine;

public class FrostAttack : MonoBehaviour, ITowerAttackBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private TowerProjectile projectilePrefab;
    [SerializeField, Min(.1f)] private float projectileSpeed = 14f;

    [Header("Slow")]
    [SerializeField, Range(0f, 1f)] private float slowStrength = .4f;
    [SerializeField, Min(.01f)] private float slowDuration = 2f;
    public float SlowStrength => slowStrength;
    public float SlowDuration => slowDuration;

    [Header("Debug")]
    [SerializeField] private bool logImpacts = true;

    private ProjectilePool projectilePool;
    private Action<EnemyHealth, Vector3, float> impactCallback;

    private void Awake()
    {
        projectilePool = FindFirstObjectByType<ProjectilePool>();
        if (projectilePool == null || projectilePrefab == null)
        {
            Debug.LogError("FrostAttack requires a ProjectilePool and projectile prefab.", this);
            enabled = false;
            return;
        }
        var effect = new FrostImpact(slowStrength, slowDuration, logImpacts);
        impactCallback = effect.Apply;
    }

    public bool TryAttack(EnemyHealth target, Vector3 origin, float damage)
    {
        if (!isActiveAndEnabled || projectilePool == null || target == null ||
            target.IsDead || !target.isActiveAndEnabled)
            return false;

        return projectilePool.TryLaunch(projectilePrefab, target, origin,
            damage, projectileSpeed, impactCallback);
    }

    // The projectile owns this callback object, which remains valid if the tower is destroyed.
    private sealed class FrostImpact
    {
        private readonly float strength;
        private readonly float duration;
        private readonly bool logImpacts;

        public FrostImpact(float strength, float duration, bool logImpacts)
        {
            this.strength = strength;
            this.duration = duration;
            this.logImpacts = logImpacts;
        }

        public void Apply(EnemyHealth target, Vector3 impactPosition, float damage)
        {
            if (target == null || !target.isActiveAndEnabled || target.IsDead)
                return;

            uint life = target.LifeVersion;
            target.TakeDamage(damage);

            // Damage events can kill, return and even respawn the same pooled instance.
            if (target == null || !target.isActiveAndEnabled || target.IsDead || target.LifeVersion != life)
                return;

            if (target.TryGetComponent<EnemyStatusEffects>(out var effects))
                effects.ApplySlow(strength, duration);

            if (logImpacts)
                Debug.Log($"Frost hit {target.name} | Damage: {damage} | Slow: {strength:P0} for {duration:F1}s");
        }
    }
}
