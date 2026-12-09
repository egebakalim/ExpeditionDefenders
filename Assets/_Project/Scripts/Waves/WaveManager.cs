using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class WaveManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private ExpeditionWaveData waveData;

    [SerializeField]
    private EnemySpawner enemySpawner;

    [SerializeField]
    private GameManager gameManager;

    [SerializeField]
    private GoldManager goldManager;

    [Header("Enemy Selection")]
    [SerializeField] private EnemyRoster enemyRoster;
    [SerializeField] private BossRoster bossRoster;
    [SerializeField] private bool useFixedSeed;
    [SerializeField] private int fixedSeed = 12345;

    private System.Random enemyRandom;
    private int? expeditionEnemySeed;
    public int RandomSeed { get; private set; }

    [Header("Build Phase")]
    [SerializeField, Min(1f)]
    private float buildPhaseDuration = 20f;

    [Header("Testing")]
    [SerializeField]
    private bool enableManualWaveInput = true;

    private int lastReportedCountdown = -1;

    public WaveState CurrentState { get; private set; }
        = WaveState.WaitingToStart;

    public int CurrentWaveNumber { get; private set; }

    public int CompletedWaveCount { get; private set; }

    // Scheduled enemies, including the boss, but excluding reinforcements.
    public int SpawnedThisWave { get; private set; }

    public int ReinforcementsSpawnedThisWave { get; private set; }

    public float BuildTimeRemaining { get; private set; }

    public int BuildCountdown =>
        Mathf.CeilToInt(BuildTimeRemaining);

    public int TotalWaves =>
        waveData != null ? waveData.WaveCount : 0;

    public bool IsBuildPhase =>
        CurrentState == WaveState.WaitingToStart;

    public bool IsWaveActive =>
        CurrentState == WaveState.Spawning ||
        CurrentState == WaveState.Clearing;

    public bool CanStartWave =>
        isActiveAndEnabled &&
        IsGameRunning() &&
        Time.timeScale > 0f &&
        IsBuildPhase &&
        enemySpawner != null &&
        enemySpawner.ActiveCount == 0 &&
        CurrentWaveNumber < TotalWaves;

    public int DisplayedWaveNumber
    {
        get
        {
            if (TotalWaves == 0)
                return 0;

            int number = IsBuildPhase
                ? CurrentWaveNumber + 1
                : CurrentWaveNumber;

            return Mathf.Clamp(
                number, 1, TotalWaves);
        }
    }

    public bool IsDisplayedWaveBoss
    {
        get
        {
            WaveDefinition wave =
                waveData != null
                    ? waveData.GetWave(
                        DisplayedWaveNumber)
                    : null;

            return wave != null && wave.IsBossWave;
        }
    }

    // Emitted for successful reinforcement spawns, never for scheduled enemies.
    public event Action<EnemyMovement> ReinforcementSpawned;

    public event Action<int> OnWaveStarted;

    public event Action<int> OnWaveCompleted;

    public event Action<WaveState> OnWaveStateChanged;

    public event Action<int> OnBuildCountdownChanged;

    private void Awake()
    {
        if (waveData == null ||
            enemySpawner == null ||
            gameManager == null ||
            goldManager == null ||
            enemyRoster == null ||
            waveData.WaveCount == 0)
        {
            Debug.LogError(
                "WaveManager references are missing " +
                "or wave data is empty.",
                this);

            CurrentState = WaveState.Stopped;
            enabled = false;
            return;
        }

        RandomSeed = expeditionEnemySeed ??
            (useFixedSeed ? fixedSeed : Guid.NewGuid().GetHashCode());
        enemyRandom = new System.Random(RandomSeed);

        BuildTimeRemaining =
            Mathf.Max(1f, buildPhaseDuration);
    }

    // Called at expedition startup, before any wave can consume randomness.
    public bool ConfigureExpeditionSeed(int seed)
    {
        if (CurrentWaveNumber != 0 || CurrentState != WaveState.WaitingToStart)
            return false;

        expeditionEnemySeed = seed;
        RandomSeed = seed;
        enemyRandom = new System.Random(seed);
        return true;
    }

    private void OnEnable()
    {
        if (gameManager != null)
        {
            gameManager.OnStateChanged +=
                HandleGameStateChanged;
        }
    }

    private void Start()
    {
        Debug.Log($"Enemy random seed: {RandomSeed}");
        PublishCountdown();

        Debug.Log(
            $"Prepare for Wave 1. " +
            $"Build time: {BuildCountdown}s.");
    }

    private void OnDisable()
    {
        if (gameManager != null)
        {
            gameManager.OnStateChanged -=
                HandleGameStateChanged;
        }

        StopAllCoroutines();

        if (IsWaveActive)
        {
            SetState(WaveState.Stopped);
        }
    }

    private void Update()
    {
        if (!IsGameRunning() ||
            Time.timeScale <= 0f ||
            !IsBuildPhase)
        {
            return;
        }

        if (enableManualWaveInput)
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null &&
                keyboard.nKey.wasPressedThisFrame)
            {
                if (StartNextWave())
                    return;
            }
        }

        UpdateBuildPhase();
    }

    private void UpdateBuildPhase()
    {
        BuildTimeRemaining = Mathf.Max(
            0f,
            BuildTimeRemaining - Time.deltaTime);

        PublishCountdown();

        if (BuildTimeRemaining <= 0f)
        {
            StartNextWave();
        }
    }

    public bool StartNextWave()
    {
        if (!CanStartWave)
            return false;

        int nextWaveNumber =
            CurrentWaveNumber + 1;

        WaveDefinition wave =
            waveData.GetWave(nextWaveNumber);

        if (wave == null ||
            wave.EnemyCount < 1 ||
            wave.SpawnDuration <= 0f ||
            wave.CompletionReward < 0)
        {
            Debug.LogError(
                $"Invalid configuration for wave " +
                $"{nextWaveNumber}.",
                this);

            StopWaves();

            return false;
        }

        BossDefinition boss = null;
        if (wave.IsBossWave)
        {
            boss = bossRoster != null ? bossRoster.GetBoss(nextWaveNumber) : null;
            if (!IsValidBoss(boss))
            {
                Debug.LogError(
                    $"Missing or invalid boss configuration for wave {nextWaveNumber}. " +
                    "Check Boss Roster and boss prefab.", this);
                StopWaves();
                return false;
            }
        }

        CurrentWaveNumber = nextWaveNumber;

        SpawnedThisWave = 0;
        ReinforcementsSpawnedThisWave = 0;

        BuildTimeRemaining = 0f;

        SetState(WaveState.Spawning);

        PublishCountdown();

        Debug.Log(
            $"Wave {CurrentWaveNumber}/{TotalWaves} " +
            $"started | Enemies: {wave.EnemyCount} | " +
            $"Boss wave: {wave.IsBossWave}");

        OnWaveStarted?.Invoke(CurrentWaveNumber);

        if (isActiveAndEnabled &&
            IsGameRunning() &&
            CurrentState == WaveState.Spawning)
        {
            StartCoroutine(RunWave(wave, boss));
        }

        return true;
    }

    private static bool IsValidBoss(BossDefinition boss)
    {
        if (boss == null || boss.EnemyData == null ||
            boss.EnemyData.EnemyPrefab == null || boss.CastleDamage < 1)
            return false;

        var ability = boss.EnemyData.EnemyPrefab.GetComponent<BossAbilityController>();
        if (ability == null || !ability.enabled ||
            !boss.EnemyData.EnemyPrefab.gameObject.activeSelf ||
            !Enum.IsDefined(typeof(BossAbilityType), boss.Ability))
            return false;

        bool summons = boss.Ability == BossAbilityType.PeriodicSummon ||
                       boss.Ability == BossAbilityType.HealthThresholdSummon;

        if (!summons)
            return true;

        if (boss.ReinforcementData == null ||
            boss.ReinforcementData.EnemyPrefab == null || boss.SummonCount < 1)
            return false;

        // Reinforcements must be ordinary enemies, not recursively spawning bosses.
        return boss.ReinforcementData.EnemyPrefab.GetComponent<BossAbilityController>() == null;
    }

    private IEnumerator RunWave(WaveDefinition wave, BossDefinition boss)
    {
        int waveNumber = CurrentWaveNumber;
        float interval = wave.SpawnInterval;

        WaitForSeconds spawnDelay =
            interval > 0f
                ? new WaitForSeconds(interval)
                : null;

        for (int i = 0; i < wave.EnemyCount; i++)
        {
            while (IsGameRunning() &&
                   CurrentState == WaveState.Spawning &&
                   Time.timeScale <= 0f)
            {
                yield return null;
            }

            if (!IsGameRunning() ||
                CurrentState != WaveState.Spawning)
            {
                yield break;
            }

            // A boss occupies the last scheduled spawn slot.
            bool spawnBoss = boss != null && i == wave.EnemyCount - 1;
            EnemyData data = spawnBoss
                ? boss.EnemyData
                : enemyRoster.SelectEnemy(waveNumber, enemyRandom);

            if (data == null)
            {
                Debug.LogError(
                    $"No eligible enemy in roster for wave {waveNumber}.", this);
                SetState(WaveState.Stopped);
                yield break;
            }

            EnemySpawnStats stats = EnemyDifficulty.Calculate(data, waveNumber);

            EnemyMovement enemy = spawnBoss
                ? enemySpawner.SpawnBoss(boss, stats,
                    (reinforcement, count) => SpawnReinforcements(
                        waveNumber, reinforcement, count))
                : enemySpawner.SpawnEnemy(data, stats);

            if (enemy == null)
            {
                Debug.LogError(
                    $"Enemy spawning failed in wave " +
                    $"{CurrentWaveNumber}.",
                    this);

                SetState(WaveState.Stopped);

                yield break;
            }

            SpawnedThisWave++;

            bool isLastEnemy =
                i == wave.EnemyCount - 1;

            if (!isLastEnemy)
            {
                yield return spawnDelay;
            }
        }

        if (!IsGameRunning() ||
            CurrentState != WaveState.Spawning)
        {
            yield break;
        }

        SetState(WaveState.Clearing);

        Debug.Log(
            $"Wave {CurrentWaveNumber}: " +
            $"all {SpawnedThisWave} enemies spawned. " +
            $"Remaining: {enemySpawner.ActiveCount}");

        while (enemySpawner.ActiveCount > 0 ||
               Time.timeScale <= 0f)
        {
            if (!IsGameRunning() ||
                CurrentState != WaveState.Clearing)
            {
                yield break;
            }

            yield return null;
        }

        if (!IsGameRunning() ||
            CurrentState != WaveState.Clearing)
        {
            yield break;
        }

        CompleteWave(wave);
    }

    private bool CanSpawnReinforcements(int waveNumber)
    {
        return isActiveAndEnabled &&
               IsGameRunning() &&
               Time.timeScale > 0f &&
               IsWaveActive &&
               CurrentWaveNumber == waveNumber;
    }

    private void SpawnReinforcements(int waveNumber, EnemyData data, int count)
    {
        if (!CanSpawnReinforcements(waveNumber) || data == null || count <= 0)
            return;

        EnemySpawnStats stats = EnemyDifficulty.Calculate(data, waveNumber);
        int spawned = 0;

        for (int i = 0; i < count; i++)
        {
            if (!CanSpawnReinforcements(waveNumber))
                break;

            EnemyMovement enemy = enemySpawner.SpawnEnemy(data, stats);
            if (enemy == null)
            {
                Debug.LogError($"Boss reinforcement spawning failed in wave {waveNumber}.", this);
                StopWaves();
                break;
            }

            ReinforcementSpawned?.Invoke(enemy);
            ReinforcementsSpawnedThisWave++;
            spawned++;
        }

        if (spawned > 0)
        {
            Debug.Log($"Wave {waveNumber}: summoned {spawned} {data.EnemyName} " +
                $"reinforcements. Total summoned: {ReinforcementsSpawnedThisWave}.");
        }
    }

    private void CompleteWave(WaveDefinition wave)
    {
        int completedWave = CurrentWaveNumber;

        CompletedWaveCount++;

        goldManager.AddGold(
            wave.CompletionReward);

        Debug.Log(
            $"Wave {completedWave} completed! " +
            $"Reward: {wave.CompletionReward} gold.");

        if (!IsGameRunning() ||
            CurrentState != WaveState.Clearing)
        {
            return;
        }

        if (CompletedWaveCount >= TotalWaves)
        {
            SetState(WaveState.Finished);

            Debug.Log(
                "All expedition waves completed!");
        }
        else
        {
            BeginBuildPhase();
        }

        OnWaveCompleted?.Invoke(completedWave);

        // The final reward and completion notification precede the result.
        if (CurrentState == WaveState.Finished)
            gameManager.TryCompleteExpedition(this);
    }

    private void BeginBuildPhase()
    {
        BuildTimeRemaining =
            Mathf.Max(1f, buildPhaseDuration);

        lastReportedCountdown = -1;

        SetState(WaveState.WaitingToStart);

        PublishCountdown();

        Debug.Log(
            $"Prepare for Wave {DisplayedWaveNumber}. " +
            $"Build time: {BuildCountdown}s.");
    }

    private void PublishCountdown()
    {
        int currentCountdown = BuildCountdown;

        if (currentCountdown == lastReportedCountdown)
            return;

        lastReportedCountdown = currentCountdown;

        OnBuildCountdownChanged?.Invoke(
            currentCountdown);
    }

    private bool IsGameRunning()
    {
        return gameManager != null &&
               gameManager.CurrentState ==
                   GameState.Playing;
    }

    private void HandleGameStateChanged(
        GameState newState)
    {
        if (newState != GameState.Playing)
        {
            StopWaves();
        }
    }

    public void StopWaves()
    {
        StopAllCoroutines();

        if (CurrentState == WaveState.Finished ||
            CurrentState == WaveState.Stopped)
        {
            return;
        }

        BuildTimeRemaining = 0f;

        SetState(WaveState.Stopped);

        PublishCountdown();

        Debug.Log("Wave system stopped.");
    }

    private void SetState(WaveState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;

        OnWaveStateChanged?.Invoke(
            CurrentState);
    }
}
