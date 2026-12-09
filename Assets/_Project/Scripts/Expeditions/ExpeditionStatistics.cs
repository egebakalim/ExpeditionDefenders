using UnityEngine;

public class ExpeditionStatistics : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private CastleHealth castleHealth;
    [SerializeField] private GoldManager goldManager;
    [SerializeField] private GameManager gameManager;

    [SerializeField] private ExpeditionMapGenerator mapGenerator;

    public int TotalKills => enemySpawner != null ? enemySpawner.TotalKills : 0;
    public int TotalEscaped => enemySpawner != null ? enemySpawner.TotalEscaped : 0;
    public int BossesKilled => enemySpawner != null ? enemySpawner.BossesKilled : 0;
    public int BossesEscaped => enemySpawner != null ? enemySpawner.BossesEscaped : 0;
    public int TotalWaves => waveManager != null ? waveManager.TotalWaves : 0;
    public string ThemeName => mapGenerator != null ? mapGenerator.CurrentThemeName : "Unknown";
    public int? ExpeditionSeed => mapGenerator != null && mapGenerator.IsGenerated
        ? (int?)mapGenerator.CurrentSeed : null;

    public float ElapsedGameTime { get; private set; }

    public float ElapsedRealTime { get; private set; }

    public int WavesCompleted =>
        waveManager != null
            ? waveManager.CompletedWaveCount : 0;

    public int CastleHealthRemaining =>
        castleHealth != null
            ? castleHealth.CurrentHealth : 0;

    public int CastleMaxHealth =>
        castleHealth != null
            ? castleHealth.MaxHealth : 0;

    public int GoldRemaining =>
        goldManager != null
            ? goldManager.CurrentGold : 0;

    private void Awake()
    {
        if (enemySpawner == null ||
            waveManager == null ||
            castleHealth == null ||
            goldManager == null ||
            gameManager == null)
        {
            Debug.LogError(
                "ExpeditionStatistics references are missing.",
                this);

            enabled = false;
        }
    }

    private void Update()
    {
        if (gameManager.CurrentState != GameState.Playing ||
            waveManager.CurrentState == WaveState.Finished ||
            waveManager.CurrentState == WaveState.Stopped ||
            Time.timeScale <= 0f)
        {
            return;
        }

        ElapsedGameTime += Time.deltaTime;
        ElapsedRealTime += Time.unscaledDeltaTime;
    }

    [ContextMenu("Log Expedition Statistics")]
    public void LogStatistics()
    {
        Debug.Log(
            $"Expedition Statistics\n" +
            $"Kills: {TotalKills}\n" +
            $"Escaped: {TotalEscaped}\n" +
            $"Bosses killed: {BossesKilled} | Bosses escaped: {BossesEscaped}\n" +
            $"Waves completed: {WavesCompleted}/{TotalWaves}\n" +
            $"Theme: {ThemeName} | Seed: {ExpeditionSeed?.ToString() ?? "N/A"}\n" +
            $"Castle HP: {CastleHealthRemaining}/{CastleMaxHealth}\n" +
            $"Gold remaining: {GoldRemaining}\n" +
            $"Game time: {ElapsedGameTime:F1}s\n" +
            $"Real play time: {ElapsedRealTime:F1}s",
            this);
    }
}
