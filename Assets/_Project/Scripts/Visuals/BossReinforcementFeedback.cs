using UnityEngine;

public sealed class BossReinforcementFeedback : MonoBehaviour
{
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private CombatEffectPool effects;
    [SerializeField] private PooledCombatEffect portalEffect;
    private int lastFrame = -1;
    private void OnEnable() { waveManager.ReinforcementSpawned += Spawned; }
    private void OnDisable() { if (waveManager != null) waveManager.ReinforcementSpawned -= Spawned; lastFrame = -1; }
    private void Spawned(EnemyMovement enemy)
    {
        // Reinforcements in a single activation share the spawn portal. One pulse covers the group.
        if (lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        effects.Play(portalEffect, enemy.transform.position + Vector3.up * .1f, Quaternion.identity);
    }
}
