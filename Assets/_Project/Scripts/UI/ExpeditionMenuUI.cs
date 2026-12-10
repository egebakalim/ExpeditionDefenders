using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Presentation observes the authoritative manager. It never writes Time.timeScale or game state.
public sealed class ExpeditionMenuUI : MonoBehaviour
{
    [Header("Existing systems")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private ExpeditionStatistics statistics;
    [SerializeField] private CastleHealth castleHealth;
    [SerializeField] private TowerPlacement placement;
    [SerializeField] private TowerSelection selection;
    [SerializeField] private CameraController cameraController;
    [Header("HUD")]
    [SerializeField] private Button pauseButton, normalButton, doubleButton;
    [SerializeField] private TMP_Text pauseLabel, castleLabel;
    [Header("Modal layer")]
    [SerializeField] private GameObject modalRoot, resultsCard, pauseCard, confirmationCard;
    [SerializeField] private CanvasGroup modalFade;
    [SerializeField] private Image resultPanel, resultFrame, resultRule;
    [SerializeField] private ExpeditionEmblem emblem;
    [SerializeField] private TMP_Text resultHeading, resultSubtitle, themeName, seedText;
    [SerializeField] private TMP_Text[] resultValues;
    [Header("Results")]
    [SerializeField] private Button resultRestartButton, resultQuitButton;
    [SerializeField] private Button resultMainMenuButton, retrySaveButton;
    [SerializeField] private ExpeditionRewardManager rewardManager;
    [SerializeField] private TMP_Text rewardBreakdown, earnedCrystals, crystalWallet, settlementStatus;
    [Header("Pause")]
    [SerializeField] private Button resumeButton, pauseRestartButton, pauseQuitButton, pauseNormalButton, pauseDoubleButton;
    [SerializeField] private TMP_Text pauseSpeed;
    [SerializeField] private Button pauseMainMenuButton, settingsButton;
    [SerializeField] private AudioSettingsUI settings;
    [Header("Confirmation")]
    [SerializeField] private Button confirmButton, cancelButton;
    [SerializeField] private TMP_Text confirmationHeading, confirmationBody, confirmLabel;

    private enum Page { Hidden, Pause, Results, Confirmation, Settings }
    private enum PendingAction { None, Restart, Quit, MainMenu }
    public event System.Action<string> PageChanged;
    private Page page;
    private PendingAction pending;
    private GameState shownResult = GameState.Playing;
    private bool cameraHeld, cameraWasEnabled;
    private float transition;
    private bool settingsOpen, confirmUnsaved, allowDiscard, leaving;
    private bool UnsavedResult => gameManager.IsFinished && (rewardManager == null || !rewardManager.HasSavedResult);
    private static readonly Color Green = new Color(.055f, .13f, .11f);
    private static readonly Color Gold = new Color(.89f, .75f, .43f);
    public bool IsModalVisible => modalRoot != null && modalRoot.activeSelf;
    public bool IsShowingResults => page == Page.Results;
    public bool IsConfirming => page == Page.Confirmation;

    private void Awake()
    {
        if (gameManager == null || statistics == null || castleHealth == null || placement == null || selection == null || modalRoot == null || resultValues == null || resultValues.Length != 8)
        { Debug.LogError("ExpeditionMenuUI references are missing.", this); enabled = false; }
    }
    private void OnEnable()
    {
        page = Page.Hidden; pending = PendingAction.None; shownResult = GameState.Playing;
        settingsOpen = confirmUnsaved = allowDiscard = leaving = false;
        modalRoot.SetActive(false); modalFade.alpha = 0;
        gameManager.OnStateChanged += StateChanged; gameManager.OnTimeControlChanged += Refresh;
        castleHealth.OnHealthChanged += CastleChanged;
        pauseButton.onClick.AddListener(gameManager.TogglePause);
        normalButton.onClick.AddListener(gameManager.SetNormalSpeed); doubleButton.onClick.AddListener(gameManager.SetDoubleSpeed);
        pauseNormalButton.onClick.AddListener(gameManager.SetNormalSpeed); pauseDoubleButton.onClick.AddListener(gameManager.SetDoubleSpeed);
        resumeButton.onClick.AddListener(gameManager.Resume);
        pauseRestartButton.onClick.AddListener(RequestRestart); pauseQuitButton.onClick.AddListener(RequestQuit);
        resultRestartButton.onClick.AddListener(RestartFinished); resultQuitButton.onClick.AddListener(QuitFinished);
        confirmButton.onClick.AddListener(Confirm); cancelButton.onClick.AddListener(Cancel);
        resultMainMenuButton.onClick.AddListener(ReturnToMenu); pauseMainMenuButton.onClick.AddListener(ReturnToMenu);
        retrySaveButton.onClick.AddListener(RetrySave); settingsButton.onClick.AddListener(OpenSettings); settings.Closed += CloseSettings;
        rewardManager.SettlementChanged += SettlementChanged; ProgressionSaveSystem.Changed += SettlementChanged;
        gameManager.BeforeRestart += GuardRestart;
        Refresh();
    }
    private void Start() { Refresh(); }
    private void OnDisable()
    {
        if (gameManager != null)
        {
            gameManager.OnStateChanged -= StateChanged; gameManager.OnTimeControlChanged -= Refresh;
            pauseButton.onClick.RemoveListener(gameManager.TogglePause);
            normalButton.onClick.RemoveListener(gameManager.SetNormalSpeed); doubleButton.onClick.RemoveListener(gameManager.SetDoubleSpeed);
            pauseNormalButton.onClick.RemoveListener(gameManager.SetNormalSpeed); pauseDoubleButton.onClick.RemoveListener(gameManager.SetDoubleSpeed);
            resumeButton.onClick.RemoveListener(gameManager.Resume);
        }
        if (castleHealth != null) castleHealth.OnHealthChanged -= CastleChanged;
        pauseRestartButton.onClick.RemoveListener(RequestRestart); pauseQuitButton.onClick.RemoveListener(RequestQuit);
        resultRestartButton.onClick.RemoveListener(RestartFinished); resultQuitButton.onClick.RemoveListener(QuitFinished);
        confirmButton.onClick.RemoveListener(Confirm); cancelButton.onClick.RemoveListener(Cancel);
        resultMainMenuButton.onClick.RemoveListener(ReturnToMenu); pauseMainMenuButton.onClick.RemoveListener(ReturnToMenu);
        retrySaveButton.onClick.RemoveListener(RetrySave); settingsButton.onClick.RemoveListener(OpenSettings); settings.Closed -= CloseSettings;
        if (rewardManager != null) rewardManager.SettlementChanged -= SettlementChanged;
        ProgressionSaveSystem.Changed -= SettlementChanged;
        if (gameManager != null) gameManager.BeforeRestart -= GuardRestart;
        RestoreCamera();
        if (modalRoot != null) modalRoot.SetActive(false);
    }
    private void StateChanged(GameState state) { pending = PendingAction.None; settingsOpen = confirmUnsaved = false; Refresh(); }
    private void CastleChanged(CastleHealth health) { castleLabel.SetText("CASTLE {0} / {1}", health.CurrentHealth, health.MaxHealth); }
    private void Refresh()
    {
        bool finished = gameManager.IsFinished;
        pauseButton.interactable = normalButton.interactable = doubleButton.interactable = !finished;
        pauseNormalButton.interactable = pauseDoubleButton.interactable = !finished;
        pauseLabel.text = gameManager.IsPaused ? "RESUME  P" : "PAUSE  P";
        SpeedStyle(normalButton, gameManager.SelectedSpeed == 1); SpeedStyle(doubleButton, gameManager.SelectedSpeed == 2);
        SpeedStyle(pauseNormalButton, gameManager.SelectedSpeed == 1); SpeedStyle(pauseDoubleButton, gameManager.SelectedSpeed == 2);
        pauseSpeed.SetText("CURRENT SPEED  {0}x", gameManager.SelectedSpeed);
        CastleChanged(castleHealth);
        if (!finished && !gameManager.IsPaused) { pending = PendingAction.None; settingsOpen = false; }
        if (AudioManager.Instance != null) AudioManager.Instance.SetGameplayPaused(finished || gameManager.IsPaused);
        Page next = finished ? (pending != PendingAction.None && confirmUnsaved ? Page.Confirmation : Page.Results) : gameManager.IsPaused ? (settingsOpen ? Page.Settings : pending == PendingAction.None ? Page.Pause : Page.Confirmation) : Page.Hidden;
        if (next == Page.Results && shownResult != gameManager.CurrentState) PopulateResults();
        RefreshSettlement();
        if (next == page) return;
        bool opening = page == Page.Hidden && next != Page.Hidden;
        page = next; transition = 0;
        PageChanged?.Invoke(page.ToString());
        if (next != Page.Hidden)
        {
            modalRoot.SetActive(true); modalRoot.transform.SetAsLastSibling();
            resultsCard.SetActive(next == Page.Results); pauseCard.SetActive(next == Page.Pause); confirmationCard.SetActive(next == Page.Confirmation);
            settings.gameObject.SetActive(next == Page.Settings);
            if (opening) { placement.CancelPlacement(); selection.ClearSelection(); HoldCamera(); }
            modalFade.blocksRaycasts = true; modalFade.interactable = true;
            if (EventSystem.current != null && next != Page.Settings)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject((next == Page.Results ? resultRestartButton : next == Page.Pause ? resumeButton : cancelButton).gameObject);
            }
        }
        else
        {
            // Retain the full-screen raycast shield through the short exit fade.
            modalFade.interactable = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
    }
    private void PopulateResults()
    {
        shownResult = gameManager.CurrentState;
        bool victory = shownResult == GameState.Victory;
        Color accent = victory ? Gold : new Color(.86f, .49f, .46f);
        resultPanel.color = victory ? Green : new Color(.16f, .075f, .09f);
        resultFrame.color = victory ? new Color(.48f, .42f, .26f) : new Color(.43f, .23f, .25f);
        resultRule.color = resultHeading.color = accent;
        resultHeading.text = victory ? "VICTORY" : "DEFEAT";
        resultSubtitle.text = victory ? "Expedition Complete" : "Your castle has fallen";
        emblem.SetVictory(victory);
        themeName.text = statistics.ThemeName.ToUpperInvariant();
        resultValues[0].SetText("{0} / {1}", statistics.WavesCompleted, statistics.TotalWaves);
        resultValues[1].SetText("{0} / {1}", statistics.CastleHealthRemaining, statistics.CastleMaxHealth);
        resultValues[2].SetText("{0}", statistics.TotalKills); resultValues[3].SetText("{0}", statistics.TotalEscaped);
        resultValues[4].SetText("{0}", statistics.BossesKilled); resultValues[5].SetText("{0}", statistics.BossesEscaped);
        resultValues[6].SetText("{0}", statistics.GoldRemaining);
        int seconds = Mathf.Max(0, Mathf.FloorToInt(statistics.ElapsedRealTime)); resultValues[7].text = $"{seconds / 60:00}:{seconds % 60:00}";
        seedText.text = statistics.ExpeditionSeed.HasValue ? $"EXPEDITION SEED  {statistics.ExpeditionSeed.Value}" : "AUTHORED BATTLEFIELD";
    }
    private static void SpeedStyle(Button button, bool selected)
    {
        var colors = button.colors;
        colors.normalColor = colors.selectedColor = selected ? new Color(.37f, .48f, .31f) : new Color(.1f, .23f, .2f);
        colors.highlightedColor = selected ? new Color(.46f, .58f, .37f) : new Color(.18f, .34f, .28f);
        colors.pressedColor = new Color(.27f, .36f, .23f); colors.disabledColor = new Color(.11f, .16f, .15f, .55f);
        button.colors = colors;
    }
    private void RequestRestart() { Request(PendingAction.Restart); }
    private void RequestQuit() { Request(PendingAction.Quit); }
    private void Request(PendingAction action)
    {
        if (leaving || (!gameManager.IsFinished && !gameManager.IsPaused)) return;
        if (gameManager.IsFinished && !UnsavedResult) { Execute(action); return; }
        confirmUnsaved = gameManager.IsFinished;
        pending = action;
        confirmationHeading.text = confirmUnsaved ? "UNSAVED EXPEDITION RESULT" : action == PendingAction.Restart ? "RESTART EXPEDITION?" : "LEAVE EXPEDITION?";
        confirmationBody.text = confirmUnsaved ? "Your crystals and expedition statistics have not been saved. Keep this result and retry saving, or leave without saving." : "Your active expedition will be lost. No rewards or completed defeat will be recorded.";
        confirmLabel.text = confirmUnsaved ? "LEAVE WITHOUT SAVING" : action == PendingAction.Restart ? "RESTART EXPEDITION" : action == PendingAction.MainMenu ? "RETURN TO MAIN MENU" : "QUIT GAME";
        Refresh();
    }
    private void Cancel() { pending = PendingAction.None; confirmUnsaved = false; Refresh(); }
    private void Confirm()
    {
        if ((!gameManager.IsFinished && !gameManager.IsPaused) || pending == PendingAction.None) { Cancel(); return; }
        var action = pending; pending = PendingAction.None;
        allowDiscard = confirmUnsaved; confirmUnsaved = false;
        try { Execute(action); } finally { allowDiscard = false; }
    }
    private void RestartFinished() { if (gameManager.IsFinished) Request(PendingAction.Restart); }
    private void QuitFinished() { if (gameManager.IsFinished) Request(PendingAction.Quit); }
    private void ReturnToMenu() { Request(PendingAction.MainMenu); }
    private bool GuardRestart()
    {
        if (allowDiscard || !UnsavedResult) return true;
        Request(PendingAction.Restart); return false;
    }
    private void Execute(PendingAction action)
    {
        if (leaving) return;
        leaving = true;
        try
        {
            if (action == PendingAction.Restart) gameManager.RestartExpedition();
            else if (action == PendingAction.MainMenu) SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
            else if (action == PendingAction.Quit) Quit();
        }
        catch (System.Exception ex) { leaving = false; Refresh(); settlementStatus.text = "Could not leave expedition. " + ex.Message; }
    }
    private void OpenSettings() { if (!gameManager.IsFinished && gameManager.IsPaused) { settingsOpen = true; Refresh(); } }
    private void CloseSettings() { settingsOpen = false; Refresh(); }
    private void RetrySave() { if (rewardManager != null) rewardManager.TrySaveResult(); }
    private void SettlementChanged()
    {
        if (confirmUnsaved && rewardManager.HasSavedResult) { pending = PendingAction.None; confirmUnsaved = false; Refresh(); }
        else RefreshSettlement();
    }
    private void RefreshSettlement()
    {
        if (rewardManager == null) return;
        var amount = rewardManager.Breakdown;
        rewardBreakdown.text = $"VICTORY REWARD   {amount.Base}\nCASTLE BONUS       {amount.Castle}\nENEMY KILL BONUS   {amount.Kills}";
        earnedCrystals.text = rewardManager.HasCalculatedReward ? $"{rewardManager.EarnedCrystals} CRYSTALS" : "CALCULATING...";
        crystalWallet.text = ProgressionSaveSystem.TryGetSnapshot(out var save, out _) ? "WALLET  " + save.crystals + " CRYSTALS" : "WALLET UNAVAILABLE";
        settlementStatus.text = rewardManager.HasSavedResult ? "SAVED  /  Expedition result and wallet are up to date." : rewardManager.IsSaving || !rewardManager.HasCalculatedReward ? "Saving expedition result..." : "SAVE FAILED  /  Nothing credited. Retry before leaving.";
        settlementStatus.color = rewardManager.HasSavedResult ? new Color(.67f, .83f, .61f) : new Color(.92f, .68f, .57f);
        retrySaveButton.gameObject.SetActive(!rewardManager.HasSavedResult);
        retrySaveButton.interactable = rewardManager.HasCalculatedReward && !rewardManager.IsSaving;
        var first = resultRestartButton.navigation; first.selectOnUp = retrySaveButton.gameObject.activeSelf ? retrySaveButton : resultQuitButton; resultRestartButton.navigation = first;
        var last = resultQuitButton.navigation; last.selectOnDown = retrySaveButton.gameObject.activeSelf ? retrySaveButton : resultRestartButton; resultQuitButton.navigation = last;
    }
    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    private void HoldCamera()
    {
        if (cameraHeld || cameraController == null) return;
        cameraWasEnabled = cameraController.enabled; cameraController.enabled = false; cameraHeld = true;
    }
    private void RestoreCamera()
    {
        if (cameraHeld && cameraController != null) cameraController.enabled = cameraWasEnabled;
        cameraHeld = false;
    }
    private void Update()
    {
        if (!modalRoot.activeSelf || (page != Page.Hidden && transition >= 1 && modalFade.alpha >= 1)) return;
        float dt = Time.unscaledDeltaTime;
        transition = Mathf.Min(1, transition + dt / .2f);
        modalFade.alpha = Mathf.MoveTowards(modalFade.alpha, page == Page.Hidden ? 0 : 1, dt / .18f);
        var card = resultsCard.activeSelf ? resultsCard.transform : pauseCard.activeSelf ? pauseCard.transform : confirmationCard.activeSelf ? confirmationCard.transform : settings.transform;
        float ease = 1 - Mathf.Pow(1 - transition, 3); card.localScale = Vector3.one * Mathf.Lerp(.975f, 1, ease);
        if (resultsCard.activeSelf) emblem.rectTransform.localScale = Vector3.one * Mathf.Lerp(.78f, 1, ease);
        if (page == Page.Hidden && modalFade.alpha <= 0)
        { modalRoot.SetActive(false); modalFade.blocksRaycasts = false; RestoreCamera(); }
    }
}
