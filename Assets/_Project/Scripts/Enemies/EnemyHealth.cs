using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(1f)]
    private float maxHealth = 100f;

    // Keep the prefab default separate from the current spawn's health.
    private float runtimeMaxHealth;
    private bool initialized;
    private BossAbilityController bossAbility;

    public float MaxHealth => initialized
        ? runtimeMaxHealth
        : Mathf.Max(1f, maxHealth);

    public float CurrentHealth { get; private set; }

    public bool IsDead => CurrentHealth <= 0f;

    public float HealthPercentage =>
        CurrentHealth / MaxHealth;

    public uint LifeVersion { get; private set; }

    public event Action<EnemyHealth> OnHealthChanged;
    public event Action<EnemyHealth> OnDied;

    private void Awake()
    {
        bossAbility = GetComponent<BossAbilityController>();
        // A pooled enemy can be initialized before its first Awake.
        if (!initialized)
            ResetHealth();
    }

    public void TakeDamage(float damage)
    {
        if (IsDead || damage <= 0f)
            return;

        // Resistance is evaluated on impact, not when a tower fires.
        float multiplier = bossAbility != null
            ? bossAbility.IncomingDamageMultiplier : 1f;

        uint damageLifeVersion = LifeVersion;
        CurrentHealth = Mathf.Max(
            CurrentHealth - damage * multiplier, 0f);

        OnHealthChanged?.Invoke(this);

        if (LifeVersion == damageLifeVersion && IsDead)
        {
            Die();
        }
    }

    private void Die()
    {
        OnDied?.Invoke(this);
    }

    public void ResetHealth()
    {
        ResetHealth(maxHealth);
    }

    public void ResetHealth(float newMaxHealth)
    {
        runtimeMaxHealth = Mathf.Max(1f, newMaxHealth);
        initialized = true;
        LifeVersion++;
        CurrentHealth = runtimeMaxHealth;

        OnHealthChanged?.Invoke(this);
    }
}
