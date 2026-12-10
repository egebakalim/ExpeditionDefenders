using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Scene-authored presentation. Services own progression, transactions and audio preferences.
[DisallowMultipleComponent]
public sealed class MainMenuUI : MonoBehaviour
{
    [SerializeField] private TowerData[] towers = new TowerData[6];
    [SerializeField] private string gameplaySceneName = "GameScene";
    [SerializeField] private Button startButton, collectionButton, summoningButton, statisticsButton, settingsButton, quitButton, retryButton, homeButton;
    [SerializeField] private GameObject home, collection, summoning, statistics, settingsRoot;
    [SerializeField] private AudioSettingsUI settings;
    [SerializeField] private TMP_Text wallet, collectionProgress, status;
    private bool loading, catalogValid;
    private int openedFrame;
    private enum Page { Home, Collection, Summoning, Statistics, Settings }
    private Page page;
    public event System.Action<string> PageChanged;
    public string CurrentPage => page.ToString();
    private void Awake() { Time.timeScale = 1; openedFrame = Time.frameCount; catalogValid = TowerPresentation.ValidCatalog(towers); }
    private void OnEnable()
    {
        startButton.onClick.AddListener(StartExpedition); collectionButton.onClick.AddListener(Collection); summoningButton.onClick.AddListener(Summoning);
        statisticsButton.onClick.AddListener(Statistics); settingsButton.onClick.AddListener(Settings); quitButton.onClick.AddListener(Quit); retryButton.onClick.AddListener(Refresh);
        settings.Closed += Home; ProgressionSaveSystem.Changed += Refresh;
        homeButton.onClick.AddListener(Home);
        Show(Page.Home); Refresh();
    }
    private void Start() { Refresh(); if (startButton.interactable && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(startButton.gameObject); }
    private void OnDisable()
    {
        startButton.onClick.RemoveListener(StartExpedition); collectionButton.onClick.RemoveListener(Collection); summoningButton.onClick.RemoveListener(Summoning);
        statisticsButton.onClick.RemoveListener(Statistics); settingsButton.onClick.RemoveListener(Settings); quitButton.onClick.RemoveListener(Quit); retryButton.onClick.RemoveListener(Refresh);
        settings.Closed -= Home; ProgressionSaveSystem.Changed -= Refresh;
        homeButton.onClick.RemoveListener(Home);
    }
    private void Refresh()
    {
        bool valid = ProgressionSaveSystem.TryGetSnapshot(out var save, out string error);
        wallet.text = valid ? "CRYSTALS  " + save.crystals : "CRYSTALS  --";
        collectionProgress.text = valid ? save.unlockedTowerIds.Count + " / 6 DEFENDERS" : "COLLECTION UNAVAILABLE";
        bool scene = Application.CanStreamedLevelBeLoaded(gameplaySceneName);
        startButton.interactable = !loading && valid && catalogValid && scene;
        status.text = !catalogValid ? "Tower catalog unavailable. Assign all six tower data assets." : !valid ? "Progression unavailable. " + error : !scene ? "Gameplay scene is unavailable." : ProgressionSaveSystem.RecoveryNotice ?? "Earn crystals through victory. Every summon unlocks a new defender.";
        retryButton.gameObject.SetActive(!valid);
    }
    private void Home() { Show(Page.Home); }
    private void Collection() { Show(Page.Collection); }
    private void Summoning() { Show(Page.Summoning); }
    private void Statistics() { Show(Page.Statistics); }
    private void Settings() { Show(Page.Settings); }
    private void Show(Page next)
    {
        if (loading) return;
        bool changed = page != next;
        page = next; home.SetActive(next == Page.Home); collection.SetActive(next == Page.Collection); summoning.SetActive(next == Page.Summoning); statistics.SetActive(next == Page.Statistics); settingsRoot.SetActive(next == Page.Settings); homeButton.gameObject.SetActive(next != Page.Home);
        Style(collectionButton, next == Page.Collection); Style(summoningButton, next == Page.Summoning); Style(statisticsButton, next == Page.Statistics); Style(settingsButton, next == Page.Settings);
        if (changed) PageChanged?.Invoke(CurrentPage);
    }
    private static void Style(Button b, bool selected)
    { var c = b.colors; c.normalColor = c.selectedColor = selected ? new Color(.25f, .34f, .25f) : new Color(.075f, .13f, .12f); b.colors = c; }
    private void StartExpedition()
    {
        if (loading || Time.frameCount <= openedFrame + 1 || !startButton.interactable) return;
        loading = true; startButton.interactable = false;
        try { SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single); }
        catch (System.Exception ex) { loading = false; Refresh(); status.text = "Could not start expedition. " + ex.Message; }
    }
    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
