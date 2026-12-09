using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Temporary functional presentation. ProgressionSaveSystem owns all transactions.
[DisallowMultipleComponent]
public sealed class MainMenuUI : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private TowerData[] towers = new TowerData[6];
    [SerializeField] private string gameplaySceneName = "GameScene";

    private static readonly string[] RequiredIds =
        { "archer", "cannon", "frost", "arcane", "war_banner", "storm" };
    private static readonly string[] Roles =
        { "Single target", "Area damage", "Slow effects", "Boss damage", "Attack speed aura", "Chain lightning" };
    private readonly Dictionary<string, TowerData> catalog = new();
    private readonly TMP_Text[] ownershipLabels = new TMP_Text[6];
    private readonly TMP_Text[] oddsLabels = new TMP_Text[6];
    private readonly Image[] cards = new Image[6];
    private TMP_Text wallet, collection, status, pullLabel;
    private Button pullButton, startButton, refreshButton;
    private bool catalogValid, busy, loading;

    private static readonly Color Background = new Color32(23, 32, 41, 255);
    private static readonly Color Panel = new Color32(43, 53, 65, 255);
    private static readonly Color Owned = new Color32(44, 67, 55, 255);
    private static readonly Color White = new Color32(240, 242, 246, 255);
    private static readonly Color Muted = new Color32(181, 192, 205, 255);
    private static readonly Color Gold = new Color32(230, 203, 145, 255);
    private static readonly Color Green = new Color32(151, 220, 170, 255);
    private static readonly Color Purple = new Color32(111, 76, 153, 255);

    private void Awake()
    {
        Time.timeScale = 1f;
        if (canvas == null) { Debug.LogError("Assign the Main Menu Canvas.", this); enabled = false; return; }
        if (font == null) font = TMP_Settings.defaultFontAsset;
        if (font == null) { Debug.LogError("Assign a TMP font asset or import TMP Essential Resources.", this); enabled = false; return; }
        catalogValid = ValidateCatalog();
        BuildUI();
        Refresh();
    }

    private bool ValidateCatalog()
    {
        catalog.Clear();
        if (towers == null || towers.Length != RequiredIds.Length) return false;
        foreach (TowerData tower in towers)
        {
            if (tower == null || !ProgressionSaveSystem.IsKnownTowerId(tower.TowerId) ||
                catalog.ContainsKey(tower.TowerId) || tower.TowerPrefab == null || tower.PreviewPrefab == null)
                return false;
            catalog.Add(tower.TowerId, tower);
        }
        foreach (string id in RequiredIds) if (!catalog.ContainsKey(id)) return false;
        return true;
    }

    private void BuildUI()
    {
        RectTransform root = Rect("Generated Main Menu", canvas.transform, 0, 0, 1, 1);
        root.gameObject.AddComponent<Image>().color = Background;
        Label("Title", root, .06f, .89f, .72f, .98f, "EXPEDITION DEFENDERS", 52, Gold, TextAlignmentOptions.MidlineLeft);
        Label("Subtitle", root, .06f, .835f, .72f, .89f, "Prepare for your next expedition", 27, Muted, TextAlignmentOptions.MidlineLeft);
        wallet = Label("Wallet", root, .72f, .87f, .94f, .97f, "CRYSTALS: --", 32, Gold);
        collection = Label("Collection", root, .06f, .765f, .94f, .83f, "TOWER COLLECTION", 34, White, TextAlignmentOptions.MidlineLeft);

        for (int i = 0; i < RequiredIds.Length; i++)
        {
            float x = .06f + (i % 3) * .30f;
            float top = .745f - (i / 3) * .205f;
            RectTransform card = Rect("Tower " + RequiredIds[i], root, x, top - .185f, x + .28f, top);
            cards[i] = card.gameObject.AddComponent<Image>();
            cards[i].color = Panel;
            string id = RequiredIds[i];
            TowerData tower = catalog.TryGetValue(id, out TowerData found) ? found : null;
            string displayName = tower != null ? tower.TowerName : id;
            Label("Name", card, .04f, .66f, .96f, .98f, displayName, 32, Gold);
            string details = tower == null ? Roles[i] : Roles[i] + "  |  " + tower.Cost + " gold";
            Label("Role", card, .04f, .40f, .96f, .66f, details, 23, Muted);
            ownershipLabels[i] = Label("Ownership", card, .04f, .18f, .96f, .40f, "--", 26, White);
            oddsLabels[i] = Label("Odds", card, .04f, .02f, .96f, .18f, "", 20, Muted);
        }

        status = Label("Status", root, .06f, .262f, .94f, .346f, "", 23, White);
        pullButton = MakeButton("Pull", root, .06f, .175f, .94f, .255f,
            "UNLOCK RANDOM TOWER", Purple, Pull, out pullLabel);
        startButton = MakeButton("Start", root, .06f, .075f, .64f, .155f,
            "START EXPEDITION", new Color32(66, 104, 70, 255), StartExpedition, out _);
        refreshButton = MakeButton("Refresh", root, .66f, .075f, .79f, .155f,
            "REFRESH", Panel, () => Refresh(), out _);
        MakeButton("Quit", root, .81f, .075f, .94f, .155f, "QUIT", Panel, Quit, out _);
    }

    private void Refresh(string message = null)
    {
        if (loading) return;
        bool loaded = ProgressionSaveSystem.TryGetSnapshot(out ProgressionSaveData save, out string error);
        int ownedCount = 0;
        if (loaded)
            foreach (string id in RequiredIds)
                if (save.unlockedTowerIds.Contains(id)) ownedCount++;
        int remaining = RequiredIds.Length - ownedCount;
        wallet.text = loaded ? "CRYSTALS: " + save.crystals : "CRYSTALS: --";
        collection.text = loaded ? $"TOWER COLLECTION  /  {ownedCount} OF 6" : "TOWER COLLECTION  /  UNAVAILABLE";
        for (int i = 0; i < RequiredIds.Length; i++)
        {
            bool owned = loaded && save.unlockedTowerIds.Contains(RequiredIds[i]);
            cards[i].color = owned ? Owned : Panel;
            ownershipLabels[i].text = !loaded ? "UNAVAILABLE" : owned ? "UNLOCKED" : "LOCKED";
            ownershipLabels[i].color = owned ? Green : Muted;
            oddsLabels[i].text = loaded && !owned && remaining > 0 ? $"{100f / remaining:0.#}% per pull" : "";
        }
        bool valid = loaded && catalogValid;
        bool sceneAvailable = !string.IsNullOrWhiteSpace(gameplaySceneName) && Application.CanStreamedLevelBeLoaded(gameplaySceneName);
        pullButton.interactable = valid && !busy && remaining > 0 && save.crystals >= ProgressionSaveSystem.GachaCost;
        startButton.interactable = valid && !busy && sceneAvailable;
        refreshButton.interactable = !busy;
        pullLabel.text = loaded && remaining == 0 ? "COLLECTION COMPLETE" : $"UNLOCK RANDOM TOWER  -  {ProgressionSaveSystem.GachaCost} CRYSTALS";
        status.text = !catalogValid ? "Assign all six distinct TowerData assets with their prefabs." :
            !loaded ? "Save unavailable: " + error :
            !sceneAvailable ? "Add GameScene to the enabled Build Profiles scene list." :
            message ?? (remaining == 0 ? "All six towers unlocked." : save.crystals < ProgressionSaveSystem.GachaCost ?
                "Earn crystals by winning expeditions." : "Every pull guarantees a new tower.");
    }

    private void Pull()
    {
        if (busy || loading || !catalogValid) return;
        busy = true;
        pullButton.interactable = false;
        string message;
        try
        {
            if (ProgressionSaveSystem.TryPullTower(out string id, out string error))
                message = "Unlocked: " + (catalog.TryGetValue(id, out TowerData tower) ? tower.TowerName : id);
            else message = "Unlock refused: " + error;
        }
        finally { busy = false; }
        Refresh(message);
    }

    private void StartExpedition()
    {
        if (busy || loading || !catalogValid) return;
        if (!ProgressionSaveSystem.TryGetSnapshot(out _, out string error)) { Refresh(error); return; }
        if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName)) { Refresh(); return; }
        loading = true;
        startButton.interactable = false;
        pullButton.interactable = false;
        refreshButton.interactable = false;
        Time.timeScale = 1f;
        try { SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single); }
        catch (Exception ex) { loading = false; Refresh("Scene load failed: " + ex.Message); }
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static RectTransform Rect(string name, Transform parent, float left, float bottom, float right, float top)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private TMP_Text Label(string name, Transform parent, float left, float bottom, float right, float top,
        string value, float size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        RectTransform rect = Rect(name, parent, left, bottom, right, top);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.color = color;
        text.alignment = alignment;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * .55f;
        text.fontSizeMax = size;
        text.fontSize = size;
        text.raycastTarget = false;
        text.richText = false;
        return text;
    }

    private Button MakeButton(string name, Transform parent, float left, float bottom, float right, float top,
        string value, Color color, UnityEngine.Events.UnityAction clicked, out TMP_Text label)
    {
        RectTransform rect = Rect(name, parent, left, bottom, right, top);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        colors.pressedColor = new Color(.8f, .8f, .8f, 1f);
        colors.disabledColor = new Color(.55f, .55f, .55f, .7f);
        button.colors = colors;
        button.onClick.AddListener(clicked);
        label = Label("Label", rect, .03f, .05f, .97f, .95f, value, 30, White);
        return button;
    }
}
