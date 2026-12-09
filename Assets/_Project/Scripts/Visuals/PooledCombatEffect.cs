using UnityEngine;

public class PooledCombatEffect : MonoBehaviour
{
    [SerializeField, Min(.1f)] private float maxLifetime = 4f;
    private ParticleSystem[] systems;
    private CombatEffectPool owner;
    private bool playing;
    private float elapsed;

    public PooledCombatEffect SourcePrefab { get; private set; }

    private void Awake()
    {
        systems = GetComponentsInChildren<ParticleSystem>(true);
    }

    public void Initialize(CombatEffectPool pool, PooledCombatEffect prefab)
    {
        owner = pool;
        SourcePrefab = prefab;
    }

    public void Play(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        elapsed = 0;
        playing = true;
        gameObject.SetActive(true);
        foreach (var system in systems)
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            system.Play(false);
        }
    }

    private void Update()
    {
        if (!playing || Time.deltaTime <= 0) return;
        elapsed += Time.deltaTime;
        bool alive = false;
        foreach (var system in systems) alive |= system.IsAlive(false);
        if (alive && elapsed < maxLifetime) return;
        playing = false;
        if (owner != null) owner.Release(this);
        else gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        playing = false;
        if (systems == null) return;
        foreach (var system in systems)
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
