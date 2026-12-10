using UnityEngine;

public class PooledCombatEffect : MonoBehaviour
{
    [SerializeField, Min(.1f)] private float maxLifetime = 4f;
    [SerializeField, Min(0)] private int minimumPrewarm;
    public int MinimumPrewarm => minimumPrewarm;
    [SerializeField] private LineRenderer segment;
    [SerializeField] private LineRenderer segmentOutline;
    [SerializeField] private bool jagged;
    [SerializeField, Min(.05f)] private float segmentLifetime = .22f;
    private ParticleSystem[] systems;
    private TrailRenderer[] trails;
    private readonly Vector3[] segmentPoints = new Vector3[13];
    private Color segmentColor;
    private Color outlineColor;
    private CombatEffectPool owner;
    private bool playing;
    private float elapsed;

    public PooledCombatEffect SourcePrefab { get; private set; }

    private void Awake()
    {
        systems = GetComponentsInChildren<ParticleSystem>(true);
        trails = GetComponentsInChildren<TrailRenderer>(true);
        if (segment != null) segmentColor = segment.startColor;
        if (segmentOutline != null) outlineColor = segmentOutline.startColor;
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
        if (segment != null) segment.enabled = false;
        if (segmentOutline != null) segmentOutline.enabled = false;
        foreach (var trail in trails) { trail.Clear(); trail.emitting = true; }
        foreach (var system in systems)
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            system.Play(false);
        }
    }

    public void PlaySegment(Vector3 from, Vector3 to)
    {
        Play(from, Quaternion.identity);
        if (segment == null) return;
        segment.useWorldSpace = true;
        Vector3 direction = to - from;
        Vector3 side = Vector3.Cross(direction.normalized, Vector3.up);
        if (side.sqrMagnitude < .01f) side = Vector3.right;
        side.Normalize();
        for (int i = 0; i < segmentPoints.Length; i++)
        {
            float t = i / (float)(segmentPoints.Length - 1);
            float bend = jagged && i > 0 && i < segmentPoints.Length - 1 ? Mathf.Sin(i * 12.9898f + from.x * 3.1f + to.z) * .22f : 0;
            segmentPoints[i] = Vector3.Lerp(from, to, t) + side * bend;
        }
        segment.positionCount = segmentPoints.Length; segment.SetPositions(segmentPoints);
        segment.startColor = segment.endColor = segmentColor; segment.enabled = true;
        if (segmentOutline != null)
        {
            segmentOutline.useWorldSpace = true; segmentOutline.positionCount = segmentPoints.Length; segmentOutline.SetPositions(segmentPoints);
            segmentOutline.startColor = segmentOutline.endColor = outlineColor; segmentOutline.enabled = true;
        }
    }

    private void Update()
    {
        if (!playing || Time.deltaTime <= 0) return;
        elapsed += Time.deltaTime;
        bool alive = false;
        foreach (var system in systems) alive |= system.IsAlive(false);
        if (segment != null && segment.enabled)
        {
            float alpha = Mathf.Clamp01(1 - elapsed / segmentLifetime);
            Color tint = segmentColor; tint.a *= alpha;
            segment.startColor = segment.endColor = tint;
            segment.enabled = elapsed < segmentLifetime;
            if (segmentOutline != null)
            {
                Color outline = outlineColor; outline.a *= alpha;
                segmentOutline.startColor = segmentOutline.endColor = outline;
                segmentOutline.enabled = segment.enabled;
            }
            alive |= segment.enabled;
        }
        if (alive && elapsed < maxLifetime) return;
        playing = false;
        if (segment != null) { segment.enabled = false; segment.positionCount = 0; }
        if (segmentOutline != null) { segmentOutline.enabled = false; segmentOutline.positionCount = 0; }
        if (trails != null) foreach (var trail in trails) { trail.emitting = false; trail.Clear(); }
        if (owner != null) owner.Release(this);
        else gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        playing = false;
        if (segment != null) { segment.enabled = false; segment.positionCount = 0; }
        if (segmentOutline != null) { segmentOutline.enabled = false; segmentOutline.positionCount = 0; }
        if (trails != null) foreach (var trail in trails) { trail.emitting = false; trail.Clear(); }
        if (systems == null) return;
        foreach (var system in systems)
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
