using UnityEngine;

[DefaultExecutionOrder(110)]
[RequireComponent(typeof(BossAbilityController))]
public sealed class BossVisualFeedback : MonoBehaviour
{
    [SerializeField] private PooledCombatEffect abilityEffect;
    [SerializeField] private PooledCombatEffect shieldImpact;
    [SerializeField] private ParticleSystem persistentEffect;
    [SerializeField] private TrailRenderer[] burstTrails;
    [SerializeField] private Renderer coreRenderer;
    [SerializeField] private Color coreColor = new Color(1, .55f, .1f);
    private BossAbilityController ability;
    private EnemyHealth health;
    private CombatEffectPool pool;
    private EnemyVisualFeedback feedback;
    private MaterialPropertyBlock block;
    private uint life;
    private float lastHealth, corruption;
    private bool burstVisible;
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    public float Corruption => corruption;
    public bool BurstVisible => burstVisible;

    private void Awake()
    {
        ability = GetComponent<BossAbilityController>(); health = GetComponent<EnemyHealth>();
        feedback = GetComponent<EnemyVisualFeedback>(); pool = FindFirstObjectByType<CombatEffectPool>();
        block = new MaterialPropertyBlock();
    }
    private void OnEnable()
    {
        life = health.LifeVersion; lastHealth = health.CurrentHealth; ResetVisuals();
        health.OnHealthChanged += HealthChanged; ability.AbilityActivated += Activated;
    }
    private void OnDisable()
    {
        health.OnHealthChanged -= HealthChanged; ability.AbilityActivated -= Activated; ResetVisuals();
    }
    private void ResetVisuals()
    {
        corruption = 0; burstVisible = false;
        if (persistentEffect != null) persistentEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        foreach (var trail in burstTrails) { trail.emitting = false; trail.enabled = false; trail.Clear(); }
        if (coreRenderer != null) coreRenderer.SetPropertyBlock(null);
    }
    private void Activated(BossAbilityController source)
    {
        // Multi-threshold hits are one controller activation, coalescing overlapping cosmetic pulses.
        if (pool != null) pool.Play(abilityEffect, feedback.ImpactPosition, transform.rotation);
    }
    private void HealthChanged(EnemyHealth source)
    {
        if (life != source.LifeVersion)
        { life = source.LifeVersion; lastHealth = source.CurrentHealth; ResetVisuals(); return; }
        if (!source.IsDead && source.CurrentHealth < lastHealth && ability.IncomingDamageMultiplier < 1 && pool != null)
            pool.Play(shieldImpact, feedback.ImpactPosition, transform.rotation);
        corruption = 1 - source.HealthPercentage;
        lastHealth = source.CurrentHealth;
    }
    private void LateUpdate()
    {
        // Burst state is authoritative, including expiration, escape and pool reset.
        bool burst = ability.IsSpeedBurstActive;
        if (burst != burstVisible)
        {
            burstVisible = burst;
            foreach (var trail in burstTrails) { trail.Clear(); trail.enabled = burst; trail.emitting = burst; }
        }
        var definition = ability.Definition;
        bool titan = definition != null && definition.Ability == BossAbilityType.HealthThresholdSummon;
        bool show = definition != null && (burst || titan || definition.Ability == BossAbilityType.DamageResistance);
        if (persistentEffect != null)
        {
            if (show && !persistentEffect.isPlaying) persistentEffect.Play(true);
            else if (!show && persistentEffect.isPlaying) persistentEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (titan) { var emission = persistentEffect.emission; emission.rateOverTime = 4 + corruption * 8; }
        }
        if (Time.deltaTime <= 0 || coreRenderer == null) return;
        coreRenderer.GetPropertyBlock(block);
        block.SetColor(EmissionColor, coreColor * (titan ? 1.2f + corruption * 2 : 1.2f));
        coreRenderer.SetPropertyBlock(block);
    }
}
