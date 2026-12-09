using UnityEngine;

[RequireComponent(typeof(TowerProjectile))]
public class ProjectileVisuals : MonoBehaviour
{
    [SerializeField] private PooledCombatEffect impactEffect;
    private TowerProjectile projectile;
    private CombatEffectPool effectPool;
    private TrailRenderer[] trails;
    private ParticleSystem[] systems;
    private bool flying;

    private void Awake()
    {
        projectile = GetComponent<TowerProjectile>();
        effectPool = FindFirstObjectByType<CombatEffectPool>();
        trails = GetComponentsInChildren<TrailRenderer>(true);
        systems = GetComponentsInChildren<ParticleSystem>(true);
        // Launch occurs while the pooled object is inactive.
        projectile.Launched += HandleLaunch;
        projectile.Finished += HandleFinish;
    }

    private void HandleLaunch(Vector3 origin)
    {
        Clear();
        flying = true;
    }

    private void OnEnable()
    {
        if (trails == null) return;
        foreach (var trail in trails)
        {
            trail.Clear();
            trail.emitting = flying;
        }
        if (flying)
            foreach (var system in systems) system.Play(false);
    }

    private void HandleFinish(bool hit, Vector3 position)
    {
        flying = false;
        if (hit && effectPool != null)
            effectPool.Play(impactEffect, position, Quaternion.identity);
    }

    private void OnDisable()
    {
        Clear();
        flying = false;
    }

    private void Clear()
    {
        if (trails != null)
            foreach (var trail in trails)
            {
                trail.emitting = false;
                trail.Clear();
            }
        if (systems != null)
            foreach (var system in systems)
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDestroy()
    {
        if (projectile == null) return;
        projectile.Launched -= HandleLaunch;
        projectile.Finished -= HandleFinish;
    }
}
