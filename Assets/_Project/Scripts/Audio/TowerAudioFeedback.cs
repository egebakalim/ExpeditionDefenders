using UnityEngine;

// Observes confirmed attacks only. No targets, damage, timers or AudioSources are owned here.
[DisallowMultipleComponent]
public sealed class TowerAudioFeedback : MonoBehaviour
{
    private TowerAttack attack;
    private TowerInstance tower;
    private ArcaneAttack arcane;
    private StormAttack storm;
    private bool bannerActivated;
    private int lastStormFrame = -1;
    private void Awake()
    { attack = GetComponent<TowerAttack>(); tower = GetComponent<TowerInstance>(); arcane = GetComponent<ArcaneAttack>(); storm = GetComponent<StormAttack>(); }
    private void OnEnable()
    {
        if (attack != null) attack.AttackSucceeded += Fired;
        if (tower != null) tower.StatisticsChanged += Statistics;
        if (arcane != null) arcane.BeamFired += Beam;
        if (storm != null) storm.LightningSegmentFired += Lightning;
    }
    private void OnDisable()
    {
        if (attack != null) attack.AttackSucceeded -= Fired;
        if (tower != null) tower.StatisticsChanged -= Statistics;
        if (arcane != null) arcane.BeamFired -= Beam;
        if (storm != null) storm.LightningSegmentFired -= Lightning;
    }
    private void Fired(EnemyHealth target)
    {
        if (attack.Data == null) return;
        switch (attack.Data.TowerId)
        {
            case "archer": Play(AudioCue.ArcherFire); break;
            case "cannon": Play(AudioCue.CannonFire); break;
            case "frost": Play(AudioCue.FrostFire); break;
        }
    }
    private void Beam(Vector3 origin, Vector3 impact, bool boss) { Play(AudioCue.ArcaneFire); Play(AudioCue.ArcaneImpact); }
    private void Lightning(Vector3 origin, Vector3 impact)
    { if (lastStormFrame != Time.frameCount) { lastStormFrame = Time.frameCount; Play(AudioCue.StormFire); } Play(AudioCue.StormImpact); }
    private void Statistics(TowerInstance value)
    { if (!bannerActivated && value.IsConstructed && !value.IsSold && value.Data.TowerId == "war_banner") { bannerActivated = true; Play(AudioCue.BannerActivate); } }
    private static void Play(AudioCue cue) { if (AudioManager.Instance != null) AudioManager.Instance.PlayCue(cue); }
}
