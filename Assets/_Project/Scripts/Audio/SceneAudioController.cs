using System.Collections.Generic;
using UnityEngine;

// One scene observer. All gameplay decisions and transactions remain in their existing owners.
[DefaultExecutionOrder(300), DisallowMultipleComponent]
public sealed class SceneAudioController : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private WaveManager waves;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private CastleHealth castle;
    [SerializeField] private TowerPlacement placement;
    [SerializeField] private MainMenuUI mainMenu;
    [SerializeField] private ExpeditionMenuUI expeditionMenu;
    [SerializeField] private TowerSummoningUI summoning;
    private readonly HashSet<TowerInstance> towers = new HashSet<TowerInstance>();
    private BossAbilityController boss;
    private int previousCastleHealth;
    private bool started;
    private void OnEnable()
    {
        if (game != null) { game.OnStateChanged += State; game.OnTimeControlChanged += TimeControl; }
        if (waves != null) { waves.OnWaveStarted += WaveStarted; waves.OnWaveCompleted += WaveCompleted; }
        if (spawner != null) { spawner.EnemyKilled += Death; spawner.BossSpawned += BossSpawned; spawner.BossReturned += BossReturned; }
        if (castle != null) { previousCastleHealth = castle.CurrentHealth; castle.OnHealthChanged += CastleChanged; }
        if (placement != null) { placement.TowerConstructed += Constructed; placement.PlacementRejected += Rejected; }
        if (mainMenu != null) mainMenu.PageChanged += PageChanged;
        if (expeditionMenu != null) expeditionMenu.PageChanged += PageChanged;
        if (summoning != null) { summoning.SummonCommitted += Summon; summoning.UnlockRevealed += Reveal; summoning.SummonFailed += Failed; }
        if (started) BindCurrentState();
    }
    private void Start() { started = true; BindCurrentState(); }
    private void BindCurrentState()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SelectSceneMusic(game != null);
        if (castle != null) previousCastleHealth = castle.CurrentHealth;
        TimeControl();
        if (game != null && game.IsFinished) State(game.CurrentState);
        // Rebinding a presentation observer must not replay construction/arrival sounds.
        foreach (var tower in FindObjectsByType<TowerInstance>(FindObjectsSortMode.None))
            if (tower.IsConstructed && !tower.IsSold && tower.gameObject.scene == gameObject.scene && towers.Add(tower))
            { tower.Upgraded += Upgraded; tower.Sold += Sold; }
        if (spawner != null && spawner.ActiveBoss != null) BindBoss(spawner.ActiveBoss);
    }
    private void OnDisable()
    {
        if (game != null) { game.OnStateChanged -= State; game.OnTimeControlChanged -= TimeControl; }
        if (waves != null) { waves.OnWaveStarted -= WaveStarted; waves.OnWaveCompleted -= WaveCompleted; }
        if (spawner != null) { spawner.EnemyKilled -= Death; spawner.BossSpawned -= BossSpawned; spawner.BossReturned -= BossReturned; }
        if (castle != null) castle.OnHealthChanged -= CastleChanged;
        if (placement != null) { placement.TowerConstructed -= Constructed; placement.PlacementRejected -= Rejected; }
        if (mainMenu != null) mainMenu.PageChanged -= PageChanged;
        if (expeditionMenu != null) expeditionMenu.PageChanged -= PageChanged;
        if (summoning != null) { summoning.SummonCommitted -= Summon; summoning.UnlockRevealed -= Reveal; summoning.SummonFailed -= Failed; }
        UnbindBoss();
        foreach (var tower in towers) if (tower != null) { tower.Upgraded -= Upgraded; tower.Sold -= Sold; }
        towers.Clear();
    }
    private static void Play(AudioCue cue) { if (AudioManager.Instance != null) AudioManager.Instance.PlayCue(cue); }
    private void State(GameState state)
    { if (state != GameState.Playing && AudioManager.Instance != null) AudioManager.Instance.EndExpedition(state == GameState.Victory); }
    private void TimeControl() { if (game != null && AudioManager.Instance != null) AudioManager.Instance.SetGameplayPaused(game.IsPaused || game.IsFinished); }
    private void WaveStarted(int wave) { Play(AudioCue.WaveStart); }
    private void WaveCompleted(int wave) { Play(AudioCue.WaveComplete); }
    private void Death() { Play(AudioCue.EnemyDeath); }
    private void CastleChanged(CastleHealth value)
    { if (value.CurrentHealth < previousCastleHealth) Play(AudioCue.CastleDamage); previousCastleHealth = value.CurrentHealth; }
    private void Constructed(TowerInstance tower)
    { if (towers.Add(tower)) { tower.Upgraded += Upgraded; tower.Sold += Sold; } Play(AudioCue.Build); }
    private void Upgraded(TowerInstance tower) { Play(AudioCue.Upgrade); }
    private void Sold(TowerInstance tower)
    { Play(AudioCue.Sell); tower.Upgraded -= Upgraded; tower.Sold -= Sold; towers.Remove(tower); }
    private void Rejected(bool insufficient) { Play(insufficient ? AudioCue.InsufficientGold : AudioCue.Invalid); }
    private void PageChanged(string page) { if (page != "Hidden" && page != "Results") Play(AudioCue.UINavigate); }
    private void Summon() { Play(AudioCue.SummonAnticipation); }
    private void Reveal() { Play(AudioCue.UnlockReveal); }
    private void Failed() { Play(AudioCue.UIFail); }
    private void BossSpawned(EnemyMovement enemy, BossDefinition definition)
    {
        BindBoss(enemy);
        Play(AudioCue.BossArrival);
        // The Golem's resistance is passive, not a fabricated timed ability.
        if (boss != null && boss.IncomingDamageMultiplier < 1) Play(AudioCue.GolemShield);
    }
    private void BindBoss(EnemyMovement enemy)
    { UnbindBoss(); boss = enemy.GetComponent<BossAbilityController>(); if (boss != null) boss.AbilityActivated += Ability; }
    private void BossReturned(EnemyMovement enemy) { if (boss != null && boss.gameObject == enemy.gameObject) UnbindBoss(); }
    private void UnbindBoss() { if (boss != null) boss.AbilityActivated -= Ability; boss = null; }
    private void Ability(BossAbilityController value)
    {
        if (value.Definition == null) return;
        switch (value.Definition.Ability)
        {
            case BossAbilityType.PeriodicSummon: Play(AudioCue.KingSummon); break;
            case BossAbilityType.SpeedBurst: Play(AudioCue.AlphaBurst); break;
            case BossAbilityType.HealthThresholdSummon: Play(AudioCue.TitanSummon); break;
        }
    }
}
