
using System;
using UnityEngine;

public class CastleHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(1)]
    private int maxHealth = 20;

    public int MaxHealth => maxHealth;

    public int CurrentHealth { get; private set; }

    public bool IsDestroyed => CurrentHealth <= 0;

    public float HealthPercentage =>
        (float)CurrentHealth / maxHealth;

    public event Action<CastleHealth> OnHealthChanged;
    public event Action<CastleHealth> OnDestroyed;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (IsDestroyed || damage <= 0)
            return;

        CurrentHealth = Mathf.Max(
            CurrentHealth - damage, 0);

        OnHealthChanged?.Invoke(this);

        if (IsDestroyed)
        {
            OnDestroyed?.Invoke(this);
        }
    }
}
