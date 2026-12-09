using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth))]
public class EnemyVisualFeedback : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Transform impactPoint;
    [SerializeField] private PooledCombatEffect deathEffect;
    [SerializeField] private Color hitColor = new Color(1, .92f, .72f);
    [SerializeField] private float flashDuration = .13f;
    private EnemyHealth health;
    private CombatEffectPool pool;
    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private ParticleSystem[] particles;
    private Vector3 restScale;
    private float previousHealth;
    private uint life;
    private bool deathPlayed;
    private float flash;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");

    public Vector3 ImpactPosition => impactPoint != null ? impactPoint.position : transform.position + Vector3.up;
    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        pool = FindFirstObjectByType<CombatEffectPool>();
        renderers = visualRoot.GetComponentsInChildren<MeshRenderer>(true);
        particles = visualRoot.GetComponentsInChildren<ParticleSystem>(true);
        block = new MaterialPropertyBlock(); restScale = visualRoot.localScale;
    }
    private void OnEnable()
    {
        life = health.LifeVersion; previousHealth = health.CurrentHealth; deathPlayed = false;
        ResetFeedback();
        health.OnHealthChanged += HandleHealth;
        foreach (var p in particles) p.Play(false);
    }
    private void OnDisable()
    {
        health.OnHealthChanged -= HandleHealth;
        ResetFeedback();
        foreach (var p in particles) p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    private void HandleHealth(EnemyHealth enemy)
    {
        if (enemy.LifeVersion != life)
        {
            life = enemy.LifeVersion; previousHealth = enemy.CurrentHealth; deathPlayed = false;
            ResetFeedback(); return;
        }
        if (enemy.CurrentHealth < previousHealth)
        {
            if (enemy.IsDead && !deathPlayed)
            {
                deathPlayed = true;
                // HealthChanged precedes OnDied/pool return, regardless of death-subscriber ordering.
                if (pool != null) pool.Play(deathEffect, ImpactPosition, transform.rotation);
            }
            else flash = 1;
        }
        previousHealth = enemy.CurrentHealth;
    }
    private void ResetFeedback()
    {
        flash = 0;
        if (renderers == null) return;
        visualRoot.localScale = restScale;
        foreach (var renderer in renderers) renderer.SetPropertyBlock(null);
    }
    private void Update()
    {
        if (Time.deltaTime <= 0 || flash <= 0) return;
        flash = Mathf.MoveTowards(flash, 0, Time.deltaTime / Mathf.Max(.01f, flashDuration));
        for (int i = 0; i < renderers.Length; i++)
        {
            block.Clear();
            // Temporarily replace the palette lookup with a solid flash. Shared materials stay untouched.
            block.SetTexture(BaseMap, Texture2D.whiteTexture);
            block.SetTexture(EmissionMap, Texture2D.whiteTexture);
            block.SetColor(BaseColor, hitColor);
            block.SetColor(EmissionColor, hitColor * (.35f * flash));
            renderers[i].SetPropertyBlock(block);
        }
        visualRoot.localScale = Vector3.Scale(restScale, new Vector3(1 + flash * .035f, 1 - flash * .04f, 1 + flash * .035f));
        if (flash <= 0) ResetFeedback();
    }
}
