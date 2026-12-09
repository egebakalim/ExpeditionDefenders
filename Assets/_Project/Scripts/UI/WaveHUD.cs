
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaveHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private WaveManager waveManager;

    [Header("UI Elements")]
    [SerializeField]
    private TMP_Text waveText;

    [SerializeField]
    private TMP_Text phaseText;

    [SerializeField]
    private Button startWaveButton;

    private void Awake()
    {
        if (waveManager == null ||
            waveText == null ||
            phaseText == null ||
            startWaveButton == null)
        {
            Debug.LogError(
                "WaveHUD references are missing.",
                this);

            enabled = false;
        }
    }

    private void OnEnable()
    {
        waveManager.OnWaveStateChanged +=
            HandleStateChanged;

        waveManager.OnBuildCountdownChanged +=
            HandleCountdownChanged;

        startWaveButton.onClick.AddListener(
            HandleStartWaveClicked);

        Refresh();
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDisable()
    {
        if (waveManager != null)
        {
            waveManager.OnWaveStateChanged -=
                HandleStateChanged;

            waveManager.OnBuildCountdownChanged -=
                HandleCountdownChanged;
        }

        if (startWaveButton != null)
        {
            startWaveButton.onClick.RemoveListener(
                HandleStartWaveClicked);
        }
    }

    private void Update()
    {
        // Detect pause or resume without rebuilding
        // the HUD text every frame.

        if (startWaveButton.gameObject.activeSelf)
        {
            bool canStart = waveManager.CanStartWave;

            if (startWaveButton.interactable != canStart)
            {
                startWaveButton.interactable = canStart;
            }
        }
    }

    private void HandleStateChanged(WaveState state)
    {
        Refresh();
    }

    private void HandleCountdownChanged(int seconds)
    {
        if (waveManager.IsBuildPhase)
        {
            phaseText.text =
                $"Build phase: {seconds}s";
        }
    }

    private void HandleStartWaveClicked()
    {
        waveManager.StartNextWave();
    }

    private void Refresh()
    {
        string bossLabel =
            waveManager.IsDisplayedWaveBoss
                ? " - BOSS"
                : "";

        waveText.text =
            $"WAVE {waveManager.DisplayedWaveNumber}" +
            $" / {waveManager.TotalWaves}" +
            bossLabel;

        switch (waveManager.CurrentState)
        {
            case WaveState.WaitingToStart:
                phaseText.text =
                    $"Build phase: " +
                    $"{waveManager.BuildCountdown}s";
                break;

            case WaveState.Spawning:
                phaseText.text =
                    "Enemies incoming!";
                break;

            case WaveState.Clearing:
                phaseText.text =
                    "Defeat remaining enemies";
                break;

            case WaveState.Finished:
                phaseText.text =
                    "Expedition complete!";
                break;

            case WaveState.Stopped:
                phaseText.text =
                    "Expedition stopped";
                break;
        }

        bool showStartButton =
            waveManager.IsBuildPhase;

        startWaveButton.gameObject.SetActive(
            showStartButton);

        startWaveButton.interactable =
            waveManager.CanStartWave;
    }
}
