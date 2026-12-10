using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth))]
public class EnemyStatusEffects : MonoBehaviour
{
    private static readonly Unity.Profiling.ProfilerMarker PerformanceMarker = new Unity.Profiling.ProfilerMarker("ED.StatusRefresh");

    [SerializeField] private GameObject slowIndicator;

    // Each strength keeps its own expiry so a weaker application cannot replace a stronger one.
    private readonly Dictionary<float, float> slows = new Dictionary<float, float>();
    private readonly List<float> expiredStrengths = new List<float>();
    private EnemyHealth health;
    private EnemyMovement movement;
    private uint lifeVersion;
    private float movementSpeedMultiplier = 1f;

    public float MovementSpeedMultiplier
    {
        get
        {
            RefreshEffects();
            return movementSpeedMultiplier;
        }
    }

    public bool IsSlowed => MovementSpeedMultiplier < 1f;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        movement = GetComponent<EnemyMovement>();
    }

    private void OnEnable()
    {
        lifeVersion = health.LifeVersion;
        health.OnHealthChanged += HandleHealthChanged;
        if (movement != null)
            movement.OnReachedEnd += HandleReachedEnd;
        ClearEffects();
    }

    private void OnDisable()
    {
        health.OnHealthChanged -= HandleHealthChanged;
        if (movement != null)
            movement.OnReachedEnd -= HandleReachedEnd;
        ClearEffects();
    }

    public void ApplySlow(float strength, float duration)
    {
        if (!isActiveAndEnabled || health.IsDead ||
            (movement != null && movement.HasReachedEnd) || duration <= 0f)
            return;

        strength = Mathf.Clamp01(strength);
        if (strength <= 0f)
            return;

        float expiresAt = Time.time + duration;
        if (slows.TryGetValue(strength, out float currentExpiry))
            expiresAt = Mathf.Max(currentExpiry, expiresAt);

        slows[strength] = expiresAt;
        RefreshEffects();
    }

    public void ClearEffects()
    {
        slows.Clear();
        expiredStrengths.Clear();
        movementSpeedMultiplier = 1f;
        if (slowIndicator != null)
            slowIndicator.SetActive(false);
    }

    private void Update()
    {
        RefreshEffects();
    }

    private void RefreshEffects()
    {
        using var performanceSample = PerformanceMarker.Auto();
        float strongest = 0f;
        expiredStrengths.Clear();
        foreach (var slow in slows)
        {
            if (Time.time >= slow.Value)
                expiredStrengths.Add(slow.Key);
            else
                strongest = Mathf.Max(strongest, slow.Key);
        }
        foreach (float strength in expiredStrengths)
            slows.Remove(strength);

        movementSpeedMultiplier = 1f - strongest;
        if (slowIndicator != null && slowIndicator.activeSelf != (strongest > 0f))
            slowIndicator.SetActive(strongest > 0f);
    }

    private void HandleHealthChanged(EnemyHealth enemy)
    {
        if (enemy.IsDead || enemy.LifeVersion != lifeVersion)
            ClearEffects();
        lifeVersion = enemy.LifeVersion;
    }

    private void HandleReachedEnd(EnemyMovement enemy)
    {
        ClearEffects();
    }
}
