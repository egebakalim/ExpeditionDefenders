using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(TowerProjectile))]
public sealed class ProjectileAudioFeedback : MonoBehaviour
{
    [SerializeField] private AudioCue impactCue;
    private TowerProjectile projectile;
    private void Awake() { projectile = GetComponent<TowerProjectile>(); projectile.Finished += Finished; }
    private void OnDestroy() { if (projectile != null) projectile.Finished -= Finished; }
    // Finished occurs before the pool deactivates this projectile. A sold tower is irrelevant.
    private void Finished(bool hit, Vector3 position)
    { if (hit && AudioManager.Instance != null) AudioManager.Instance.PlayCue(impactCue); }
}
