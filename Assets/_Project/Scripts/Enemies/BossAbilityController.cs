
using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(EnemyMovement))]
public class BossAbilityController : MonoBehaviour
{
    private BossDefinition definition;

    private EnemyHealth health;
    private EnemyMovement movement;

    private Action<EnemyData, int> summonCallback;

    private uint lifeVersion;

    private float abilityTimer;
    private float burstRemaining;

    private int triggeredThresholds;

    // Presentation observes authoritative activations; it never runs ability timers.
    public event Action<BossAbilityController> AbilityActivated;
    public BossDefinition Definition => definition;

    public bool IsInitialized =>
        definition != null;

    public bool IsSpeedBurstActive =>
        IsCurrentLife() &&
        definition.Ability == BossAbilityType.SpeedBurst &&
        burstRemaining > 0f;

    public float MovementSpeedMultiplier =>
        IsSpeedBurstActive
            ? Mathf.Max(1f, definition.SpeedMultiplier)
            : 1f;

    public float IncomingDamageMultiplier =>
        IsCurrentLife() &&
        definition.Ability ==
            BossAbilityType.DamageResistance
                ? 1f - Mathf.Clamp(
                    definition.DamageResistance,
                    0f,
                    0.95f)
                : 1f;

    public void Initialize(
        BossDefinition bossDefinition,
        Action<EnemyData, int> onSummonRequested)
    {
        ResetAbility();

        if (bossDefinition == null ||
            !isActiveAndEnabled)
        {
            return;
        }

        health = GetComponent<EnemyHealth>();
        movement = GetComponent<EnemyMovement>();

        definition = bossDefinition;

        summonCallback = onSummonRequested;

        lifeVersion = health.LifeVersion;

        abilityTimer = Mathf.Max(
            0.1f,
            definition.AbilityInterval);

        burstRemaining = 0f;
        triggeredThresholds = 0;

        health.OnHealthChanged +=
            HandleHealthChanged;
    }

    private void Update()
    {
        if (!IsCurrentLife() ||
            Time.deltaTime <= 0f)
        {
            return;
        }

        switch (definition.Ability)
        {
            case BossAbilityType.PeriodicSummon:

                UpdatePeriodicSummon();
                break;

            case BossAbilityType.SpeedBurst:

                UpdateSpeedBurst();
                break;
        }
    }

    private void UpdatePeriodicSummon()
    {
        abilityTimer -= Time.deltaTime;

        if (abilityTimer > 0f)
            return;

        abilityTimer = Mathf.Max(
            0.1f,
            definition.AbilityInterval);

        RequestSummon(definition.SummonCount);
    }

    private void UpdateSpeedBurst()
    {
        burstRemaining = Mathf.Max(
            0f,
            burstRemaining - Time.deltaTime);

        abilityTimer -= Time.deltaTime;

        if (abilityTimer > 0f)
            return;

        abilityTimer = Mathf.Max(
            0.1f,
            definition.AbilityInterval);

        burstRemaining = Mathf.Max(
            0.1f,
            definition.BurstDuration);

        AbilityActivated?.Invoke(this);

        Debug.Log(
            $"{gameObject.name} activated speed burst.");
    }

    private void HandleHealthChanged(
        EnemyHealth changedHealth)
    {
        if (!IsCurrentLife() ||
            definition.Ability !=
                BossAbilityType.HealthThresholdSummon)
        {
            return;
        }

        int newlyCrossedThresholds = 0;

        float percentage =
            changedHealth.HealthPercentage;

        if (CrossThreshold(
            percentage, 0.75f, 1))
        {
            newlyCrossedThresholds++;
        }

        if (CrossThreshold(
            percentage, 0.50f, 2))
        {
            newlyCrossedThresholds++;
        }

        if (CrossThreshold(
            percentage, 0.25f, 4))
        {
            newlyCrossedThresholds++;
        }

        if (newlyCrossedThresholds > 0)
        {
            RequestSummon(
                newlyCrossedThresholds *
                definition.SummonCount);
        }
    }

    private bool CrossThreshold(
        float percentage,
        float threshold,
        int flag)
    {
        bool alreadyTriggered =
            (triggeredThresholds & flag) != 0;

        if (alreadyTriggered ||
            percentage > threshold)
        {
            return false;
        }

        triggeredThresholds |= flag;

        Debug.Log(
            $"{gameObject.name} crossed " +
            $"{threshold * 100f}% health.");

        return true;
    }

    private void RequestSummon(int count)
    {
        if (!IsCurrentLife() ||
            Time.timeScale <= 0f ||
            definition.ReinforcementData == null ||
            summonCallback == null ||
            count <= 0)
        {
            return;
        }

        summonCallback.Invoke(
            definition.ReinforcementData,
            count);

        AbilityActivated?.Invoke(this);
    }

    private bool IsCurrentLife()
    {
        return isActiveAndEnabled &&
               definition != null &&
               health != null &&
               movement != null &&
               health.LifeVersion == lifeVersion &&
               !health.IsDead &&
               !movement.HasReachedEnd;
    }

    private void OnDisable()
    {
        ResetAbility();
    }

    private void ResetAbility()
    {
        if (health != null)
        {
            health.OnHealthChanged -=
                HandleHealthChanged;
        }

        definition = null;
        summonCallback = null;

        abilityTimer = 0f;
        burstRemaining = 0f;
        triggeredThresholds = 0;
    }
}
