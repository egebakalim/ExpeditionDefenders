using System;
using UnityEngine;

[DisallowMultipleComponent]
public class ExpeditionRewardManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private ExpeditionStatistics statistics;

    public int EarnedCrystals { get; private set; }
    public bool HasCalculatedReward { get; private set; }
    public bool HasSavedResult { get; private set; }
    public string SaveError { get; private set; }
    public bool IsSaving { get; private set; }
    public ExpeditionRewardBreakdown Breakdown { get; private set; }
    public event Action SettlementChanged;

    public event Action<int> OnRewardCalculated;
    public event Action<int> OnRewardSaved;

    private string expeditionId;
    private bool resultWasVictory;
    private int resultKills;

    private void Awake()
    {
        expeditionId = Guid.NewGuid().ToString("N");
        if (gameManager == null || statistics == null)
        {
            Debug.LogError("ExpeditionRewardManager references are missing.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (gameManager == null || statistics == null) return;
        gameManager.OnStateChanged += HandleStateChanged;
        HandleStateChanged(gameManager.CurrentState);
    }

    private void Start()
    {
        LogProgression();
    }

    private void OnDisable()
    {
        if (gameManager != null)
            gameManager.OnStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(GameState state)
    {
        if (HasCalculatedReward ||
            (state != GameState.Victory && state != GameState.Defeat)) return;

        resultWasVictory = state == GameState.Victory;
        resultKills = statistics.TotalKills;
        Breakdown = ExpeditionRewardCalculator.Breakdown(resultWasVictory, statistics.CastleHealthRemaining, resultKills);
        EarnedCrystals = Breakdown.Total;
        HasCalculatedReward = true;

        Debug.Log($"Expedition Reward | Result: {state} | Crystals earned: {EarnedCrystals}", this);
        TrySaveResult();
        OnRewardCalculated?.Invoke(EarnedCrystals);
    }

    public bool TrySaveResult()
    {
        if (!HasCalculatedReward) return false;
        if (HasSavedResult) return true;
        if (IsSaving) return false;
        IsSaving = true;
        SettlementChanged?.Invoke();
        try
        {
            if (!ProgressionSaveSystem.TryRecordExpedition(expeditionId,
                resultWasVictory, EarnedCrystals, resultKills, out string error))
            {
                SaveError = error;
                Debug.LogError("Expedition result NOT saved. " + error +
                    " Retry before restarting or quitting.", this);
                return false;
            }

            HasSavedResult = true;
            SaveError = null;
            Debug.Log($"Expedition result saved | Crystals credited: {EarnedCrystals}", this);
            LogProgression();
            OnRewardSaved?.Invoke(EarnedCrystals);
            return true;
        }
        finally { IsSaving = false; SettlementChanged?.Invoke(); }
    }

    [ContextMenu("Log Progression")]
    private void LogProgression()
    {
        if (!Application.isPlaying)
        {
            Debug.Log("Enter Play Mode to inspect the progression save.", this);
            return;
        }
        if (!ProgressionSaveSystem.TryGetSnapshot(out var data, out string error))
        {
            Debug.LogError(error, this);
            return;
        }
        Debug.Log($"Progression | Crystals: {data.crystals} | " +
            $"Expeditions: {data.expeditionsCompleted} | Wins: {data.victories} | " +
            $"Losses: {data.defeats} | Lifetime kills: {data.lifetimeKills}\n" +
            $"Unlocked: {string.Join(", ", data.unlockedTowerIds)}\n" +
            $"Save: {ProgressionSaveSystem.SavePath}", this);
    }

    [ContextMenu("Retry Save Result")]
    private void RetrySaveResult()
    {
        if (!Application.isPlaying || !HasCalculatedReward)
        {
            Debug.Log("No finished expedition to save.", this);
            return;
        }
        if (HasSavedResult)
        {
            Debug.Log("This expedition was already saved. No duplicate credit.", this);
            return;
        }
        TrySaveResult();
    }

#if UNITY_EDITOR
    // Temporary Inspector-only test entry point. Not included in player builds.
    [ContextMenu("Test Gacha Pull (100 Crystals)")]
    private void TestGachaPull()
    {
        if (!Application.isPlaying)
        {
            Debug.Log("Enter Play Mode to test gacha.", this);
            return;
        }
        if (!ProgressionSaveSystem.TryPullTower(out string towerId, out string error))
        {
            Debug.LogWarning("Gacha refused: " + error, this);
            return;
        }
        Debug.Log("Gacha unlocked: " + towerId, this);
        LogProgression();
    }
#endif

    [ContextMenu("Test Reward Formula")]
    private void TestRewardFormula()
    {
        Debug.Log("Victory, 20 HP, 300 kills: " + ExpeditionRewardCalculator.Calculate(true, 20, 300));
        Debug.Log("Victory, 10 HP, 250 kills: " + ExpeditionRewardCalculator.Calculate(true, 10, 250));
        Debug.Log("Defeat, 0 HP, 200 kills: " + ExpeditionRewardCalculator.Calculate(false, 0, 200));
    }
}
