using UnityEngine;

// One indicator per receiver queries the authoritative strongest-banner result; visuals never stack buffs.
[DisallowMultipleComponent]
[RequireComponent(typeof(TowerInstance))]
public sealed class TowerSupportVisual : MonoBehaviour
{
    [SerializeField] private LineRenderer ring;
    [SerializeField] private MeshRenderer emblem;
    [SerializeField] private PooledCombatEffect gainedEffect, lostEffect;
    private TowerInstance tower;
    private WarBannerAura banner;
    private CombatEffectPool pool;
    private readonly Vector3[] points = new Vector3[64];
    private MaterialPropertyBlock block;
    private float radius = -1, phase, timer, multiplier = 1;
    public float DisplayedRadius => radius;
    public float DisplayedMultiplier => multiplier;
    private void Awake() { block = new MaterialPropertyBlock(); tower = GetComponent<TowerInstance>(); banner = GetComponent<WarBannerAura>(); pool = FindFirstObjectByType<CombatEffectPool>(); ring.useWorldSpace = false; ring.loop = true; }
    private void OnEnable() { tower.StatisticsChanged += Changed; Refresh(); }
    private void OnDisable() { tower.StatisticsChanged -= Changed; ring.enabled = false; if (emblem != null) emblem.enabled = false; multiplier = 1; }
    private void Changed(TowerInstance value) => Refresh();
    private void Refresh()
    {
        bool available = tower.IsConstructed && !tower.IsSold && tower.isActiveAndEnabled;
        float next = available && banner == null ? WarBannerAura.GetAttackSpeedMultiplier(tower) : 1;
        if (!Mathf.Approximately(next, multiplier) && pool != null)
            pool.Play(next > multiplier ? gainedEffect : lostEffect, transform.position + Vector3.up * .3f, Quaternion.identity);
        multiplier = next;
        ring.enabled = available && (banner != null ? banner.isActiveAndEnabled : next > 1);
        if (emblem != null) emblem.enabled = ring.enabled && banner == null;
        // Receiver halos sit beyond the foundation's corners so opaque plinths cannot hide the buff.
        // This is collider-free artwork; the placement footprint remains unchanged.
        float nextRadius = banner != null ? banner.Radius : tower.Data.Footprint.magnitude * .5f + .07f;
        if (!Mathf.Approximately(radius, nextRadius))
        {
            radius = nextRadius;
            for (int i = 0; i < points.Length; i++) { float a = i * Mathf.PI * 2 / points.Length; points[i] = new Vector3(Mathf.Cos(a) * radius, .08f, Mathf.Sin(a) * radius); }
            ring.positionCount = points.Length; ring.SetPositions(points);
        }
    }
    private void Update()
    {
        if (Time.deltaTime <= 0) return;
        phase += Time.deltaTime; timer -= Time.deltaTime;
        if (timer <= 0) { timer = .1f; Refresh(); }
        if (!ring.enabled) return;
        float strength = banner != null ? banner.AttackSpeedBonus : multiplier - 1;
        Color color = new Color(1, .8f, .32f, (banner != null ? .25f : .6f) + .09f * Mathf.Sin(phase * 2));
        ring.startColor = ring.endColor = color; ring.widthMultiplier = banner != null ? .035f + strength * .07f : .04f;
        if (emblem != null) { block.SetColor("_EmissionColor", new Color(.7f, .4f, .04f) * (1 + strength)); emblem.SetPropertyBlock(block); }
    }
}
