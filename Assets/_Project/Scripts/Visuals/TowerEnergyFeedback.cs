using UnityEngine;

// Consumes successful, value-only attack events. Damage/chain selection remain in the attack behaviours.
[DisallowMultipleComponent]
public sealed class TowerEnergyFeedback : MonoBehaviour
{
    [SerializeField] private PooledCombatEffect beam, impact, bossImpact;
    private ArcaneAttack arcane;
    private StormAttack storm;
    private CombatEffectPool pool;
    private void Awake() { arcane = GetComponent<ArcaneAttack>(); storm = GetComponent<StormAttack>(); pool = FindFirstObjectByType<CombatEffectPool>(); }
    private void OnEnable() { if (arcane != null) arcane.BeamFired += Arcane; if (storm != null) storm.LightningSegmentFired += Storm; }
    private void OnDisable() { if (arcane != null) arcane.BeamFired -= Arcane; if (storm != null) storm.LightningSegmentFired -= Storm; }
    private void Arcane(Vector3 from, Vector3 to, bool boss) => Play(from, to, boss && bossImpact != null ? bossImpact : impact);
    private void Storm(Vector3 from, Vector3 to) => Play(from, to, impact);
    private void Play(Vector3 from, Vector3 to, PooledCombatEffect hit)
    {
        if (pool == null) return;
        pool.PlaySegment(beam, from, to);
        pool.Play(hit, to, Quaternion.identity);
    }
}
