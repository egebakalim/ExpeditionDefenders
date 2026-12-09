
using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(1f)]
    private float maxHealth = 100f;

    public float MaxHealth => maxHealth;

    public float CurrentHealth { get; private set; }

    public bool IsDead => CurrentHealth <= 0f;

    public float HealthPercentage =>
        CurrentHealth / maxHealth;

    public uint LifeVersion { get; private set; }

    public event Action<EnemyHealth> OnHealthChanged;
    public event Action<EnemyHealth> OnDied;

    private void Awake()
    {
        ResetHealth();
    }

    public void TakeDamage(float damage)
    {
        if (IsDead || damage <= 0f)
            return;

        CurrentHealth = Mathf.Max(
            CurrentHealth - damage, 0f);

        OnHealthChanged?.Invoke(this);

        if (IsDead)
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
        LifeVersion++;

        CurrentHealth = maxHealth;

        OnHealthChanged?.Invoke(this);
    }
}
