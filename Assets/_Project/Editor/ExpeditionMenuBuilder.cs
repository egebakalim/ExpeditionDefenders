using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ExpeditionMenuBuilder
{
    static TMP_FontAsset font;
    static Color Ink = new Color(.045f, .095f, .085f, .98f), Gold = new Color(.89f, .75f, .43f), Muted = new Color(.69f, .79f, .74f);
    [MenuItem("Tools/ExpeditionDefenders/Milestone 19.3/Build Expedition UI")]
    public static void Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/_Project/Scenes/GameScene.unity")
            throw new Exception("Save GameScene in Edit Mode before configuring the expedition UI.");
        var canvas = Object.FindFirstObjectByType<WaveHUD>().GetComponentInParent<Canvas>();
        font = canvas.GetComponentInChildren<TMP_Text>(true).font;
        if (font == null) throw new Exception("The existing SDF HUD font is required.");
        var previous = canvas.transform.Find("ExpeditionMenus"); if (previous != null) Object.DestroyImmediate(previous.gameObject);
        var root = Rect("ExpeditionMenus", canvas.transform, Vector2.zero, Vector2.zero); Stretch(root);
        var ui = root.gameObject.AddComponent<ExpeditionMenuUI>();
        Ref(ui, "gameManager", Object.FindFirstObjectByType<GameManager>()); Ref(ui, "statistics", Object.FindFirstObjectByType<ExpeditionStatistics>());
        Ref(ui, "castleHealth", Object.FindFirstObjectByType<CastleHealth>()); Ref(ui, "placement", Object.FindFirstObjectByType<TowerPlacement>());
        Ref(ui, "selection", Object.FindFirstObjectByType<TowerSelection>()); Ref(ui, "cameraController", Object.FindFirstObjectByType<CameraController>());
        // Below the original gold panel; separate from the centered WavePanel and boss bar.
        var controls = Rect("TimeControls", root, new Vector2(18, -108), new Vector2(240, 82)); TopLeft(controls);
        Image(controls, new Color(.055f, .13f, .11f, .94f));
        var castle = Label("CastleHealth", controls, new Vector2(12, -8), new Vector2(216, 20), "CASTLE 20 / 20", 14, Muted); TopLeft(castle.rectTransform); castle.alignment = TextAlignmentOptions.Left;
        var pause = Button("PauseButton", controls, new Vector2(12, -34), new Vector2(100, 36), "PAUSE  P", 12);
        var normal = Button("NormalSpeed", controls, new Vector2(120, -34), new Vector2(48, 36), "1x", 16);
        var twice = Button("DoubleSpeed", controls, new Vector2(176, -34), new Vector2(48, 36), "2x", 16);
        foreach (var b in new[] { pause, normal, twice }) { var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n; }
        Ref(ui, "pauseButton", pause); Ref(ui, "normalButton", normal); Ref(ui, "doubleButton", twice);
        Ref(ui, "pauseLabel", pause.GetComponentInChildren<TMP_Text>()); Ref(ui, "castleLabel", castle);
        var modal = Rect("ModalLayer", root, Vector2.zero, Vector2.zero); Stretch(modal); var fade = modal.gameObject.AddComponent<CanvasGroup>(); fade.alpha = 0;
        Image(modal, new Color(.015f, .03f, .03f, .84f), true);
        Ref(ui, "modalRoot", modal.gameObject); Ref(ui, "modalFade", fade);
        var results = Card("Results", modal, new Vector2(640, 600), out var panel, out var frame);
        Ref(ui, "resultsCard", results.gameObject); Ref(ui, "resultPanel", panel); Ref(ui, "resultFrame", frame);
        var emblemRect = Rect("ResultEmblem", results, new Vector2(0, -20), new Vector2(86, 86)); var emblem = emblemRect.gameObject.AddComponent<ExpeditionEmblem>(); emblem.raycastTarget = false;
        Ref(ui, "emblem", emblem);
        Ref(ui, "resultHeading", Label("Heading", results, new Vector2(0, -112), new Vector2(600, 44), "VICTORY", 38, Gold, true));
        Ref(ui, "resultSubtitle", Label("Subtitle", results, new Vector2(0, -160), new Vector2(590, 26), "Expedition Complete", 17, Color.white));
        Ref(ui, "themeName", Label("Theme", results, new Vector2(0, -199), new Vector2(590, 22), "ENVIRONMENT", 14, Muted, true));
        var rule = Image(Rect("ThemeDivider", results, new Vector2(0, -228), new Vector2(572, 1)), Gold); Ref(ui, "resultRule", rule);
        string[] labels = { "WAVES COMPLETED", "CASTLE REMAINING", "ENEMIES DEFEATED", "ENEMIES ESCAPED", "BOSSES DEFEATED", "BOSSES ESCAPED", "GOLD REMAINING", "ACTIVE PLAY TIME" };
        var values = new TMP_Text[8];
        for (int i = 0; i < 8; i++)
        {
            float x = i % 2 == 0 ? -146 : 146; float y = -238 - i / 2 * 56;
            var cell = Rect(labels[i], results, new Vector2(x, y), new Vector2(280, 50)); Image(cell, new Color(.24f, .34f, .29f, .16f));
            Label("Label", cell, new Vector2(0, -5), new Vector2(264, 16), labels[i], 11, Muted, true);
            values[i] = Label("Value", cell, new Vector2(0, -21), new Vector2(264, 27), "--", 24, Color.white, true);
        }
        var array = new SerializedObject(ui); var fields = array.FindProperty("resultValues"); fields.arraySize = 8;
        for (int i = 0; i < values.Length; i++) fields.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; array.ApplyModifiedPropertiesWithoutUndo();
        Ref(ui, "seedText", Label("Seed", results, new Vector2(0, -471), new Vector2(590, 20), "EXPEDITION SEED", 12, Muted));
        var restart = Button("RestartExpedition", results, new Vector2(-146, -510), new Vector2(280, 44), "RESTART EXPEDITION", 15, true);
        var quit = Button("QuitGame", results, new Vector2(146, -510), new Vector2(280, 44), "QUIT GAME", 15);
        Label("Shortcut", results, new Vector2(0, -568), new Vector2(590, 18), "R  Restart expedition", 12, Muted);
        Ref(ui, "resultRestartButton", restart); Ref(ui, "resultQuitButton", quit); NavigationLoop(restart, quit);
        var paused = Card("Pause", modal, new Vector2(440, 438), out _, out _); Ref(ui, "pauseCard", paused.gameObject);
        Label("Heading", paused, new Vector2(0, -30), new Vector2(400, 48), "PAUSED", 34, Gold, true);
        Label("Subtitle", paused, new Vector2(0, -83), new Vector2(400, 24), "The expedition awaits your command", 14, Muted);
        var resume = Button("Resume", paused, new Vector2(0, -127), new Vector2(360, 46), "RESUME EXPEDITION", 16, true); Ref(ui, "resumeButton", resume);
        Ref(ui, "pauseSpeed", Label("CurrentSpeed", paused, new Vector2(0, -187), new Vector2(400, 22), "CURRENT SPEED  1x", 13, Muted, true));
        var pauseNormal = Button("NormalSpeed", paused, new Vector2(-93, -220), new Vector2(174, 38), "1x  NORMAL", 14);
        var pauseDouble = Button("DoubleSpeed", paused, new Vector2(93, -220), new Vector2(174, 38), "2x  DOUBLE", 14);
        Ref(ui, "pauseNormalButton", pauseNormal); Ref(ui, "pauseDoubleButton", pauseDouble);
        var pauseRestart = Button("Restart", paused, new Vector2(0, -278), new Vector2(360, 40), "RESTART EXPEDITION", 14);
        var pauseQuit = Button("Quit", paused, new Vector2(0, -328), new Vector2(360, 40), "QUIT GAME", 14);
        Ref(ui, "pauseRestartButton", pauseRestart); Ref(ui, "pauseQuitButton", pauseQuit);
        Label("Shortcuts", paused, new Vector2(0, -394), new Vector2(410, 18), "P  Resume     F1  1x     F2  2x", 12, Muted);
        NavigationLoop(resume, pauseNormal, pauseDouble, pauseRestart, pauseQuit);
        var confirm = Card("ConfirmLeave", modal, new Vector2(500, 274), out _, out _); Ref(ui, "confirmationCard", confirm.gameObject);
        Ref(ui, "confirmationHeading", Label("Heading", confirm, new Vector2(0, -35), new Vector2(460, 34), "RESTART EXPEDITION?", 24, Gold, true));
        Ref(ui, "confirmationBody", Label("Body", confirm, new Vector2(0, -96), new Vector2(452, 50), "Your current expedition will be lost.", 17, Color.white));
        var yes = Button("Confirm", confirm, new Vector2(-116, -184), new Vector2(220, 44), "RESTART EXPEDITION", 13, true);
        var no = Button("Cancel", confirm, new Vector2(116, -184), new Vector2(220, 44), "CANCEL", 14);
        Ref(ui, "confirmButton", yes); Ref(ui, "cancelButton", no); Ref(ui, "confirmLabel", yes.GetComponentInChildren<TMP_Text>()); NavigationLoop(yes, no);
        results.gameObject.SetActive(false); paused.gameObject.SetActive(false); confirm.gameObject.SetActive(false); modal.gameObject.SetActive(false);
        RestoreProduction(); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("Milestone19.3: expedition results, pause/confirmation and authoritative speed HUD configured and saved.");
    }
    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.layer = 5; var r = go.GetComponent<RectTransform>(); r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(.5f, 1); r.pivot = new Vector2(.5f, 1); r.anchoredPosition = position; r.sizeDelta = size; return r;
    }
    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    static void TopLeft(RectTransform r) { r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); }
    static Image Image(RectTransform r, Color color, bool raycast = false) { var image = r.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = raycast; return image; }
    static TMP_Text Label(string name, Transform parent, Vector2 pos, Vector2 size, string value, float fontSize, Color color, bool bold = false)
    {
        var r = Rect(name, parent, pos, size); var text = r.gameObject.AddComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = fontSize; text.color = color;
        text.text = value; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.textWrappingMode = TextWrappingModes.NoWrap; return text;
    }
    static RectTransform Card(string name, Transform parent, Vector2 size, out Image panel, out Image frame)
    {
        var r = Rect(name, parent, Vector2.zero, size); r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = new Vector2(.5f, .5f);
        frame = Image(r, new Color(.48f, .42f, .26f));
        var body = Rect("Inner Panel", r, new Vector2(0, -3), size - Vector2.one * 6); panel = Image(body, Ink);
        Image(Rect("Top Rule", r, new Vector2(0, -9), new Vector2(size.x - 18, 1)), Gold);
        Image(Rect("Bottom Rule", r, new Vector2(0, -size.y + 10), new Vector2(size.x - 18, 1)), Gold);
        for (int side = -1; side <= 1; side += 2)
        { var stud = Rect("Frame Stud", r, new Vector2(side * (size.x * .5f - 11), -size.y * .5f), Vector2.one * 5); stud.localRotation = Quaternion.Euler(0, 0, 45); Image(stud, Gold); }
        return r;
    }
    static Button Button(string name, Transform parent, Vector2 pos, Vector2 size, string label, float fontSize, bool primary = false)
    {
        var r = Rect(name, parent, pos, size);
        if (parent.name == "TimeControls") TopLeft(r);
        var image = Image(r, Color.white, true); var button = r.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.normalColor = colors.selectedColor = primary ? new Color(.28f, .4f, .27f) : new Color(.1f, .23f, .2f);
        colors.highlightedColor = primary ? new Color(.39f, .51f, .33f) : new Color(.19f, .34f, .28f); colors.pressedColor = new Color(.07f, .15f, .13f); colors.disabledColor = new Color(.1f, .16f, .14f, .5f); colors.fadeDuration = .1f; button.colors = colors;
        Image(Rect("Top Highlight", r, new Vector2(0, 0), new Vector2(size.x, 1)), new Color(.75f, .71f, .47f, .65f));
        var text = Label("Label", r, new Vector2(0, -2), size - new Vector2(8, 4), label, fontSize, primary ? Gold : Color.white, true);
        return button;
    }
    static void NavigationLoop(params Button[] buttons)
    {
        for (int i = 0; i < buttons.Length; i++)
        { var n = buttons[i].navigation; n.mode = Navigation.Mode.Explicit; n.selectOnUp = n.selectOnLeft = buttons[(i + buttons.Length - 1) % buttons.Length]; n.selectOnDown = n.selectOnRight = buttons[(i + 1) % buttons.Length]; buttons[i].navigation = n; }
    }
    static void Ref(Object target, string field, Object value) { var so = new SerializedObject(target); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void RestoreProduction()
    {
        var wave = Object.FindFirstObjectByType<WaveManager>(); var so = new SerializedObject(wave);
        so.FindProperty("waveData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ExpeditionWaveData>("Assets/_Project/ScriptableObjects/Waves/WD_StandardExpedition.asset");
        so.FindProperty("enemyRoster").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyRoster>("Assets/_Project/ScriptableObjects/Enemies/ER_Standard.asset");
        so.FindProperty("bossRoster").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset"); so.FindProperty("buildPhaseDuration").floatValue = 20; so.ApplyModifiedPropertiesWithoutUndo();
        so = new SerializedObject(Object.FindFirstObjectByType<GoldManager>()); so.FindProperty("startingGold").intValue = 350; so.ApplyModifiedPropertiesWithoutUndo();
        so = new SerializedObject(Object.FindFirstObjectByType<CastleHealth>()); so.FindProperty("maxHealth").intValue = 20; so.ApplyModifiedPropertiesWithoutUndo();
        so = new SerializedObject(Object.FindFirstObjectByType<ExpeditionMapGenerator>()); so.FindProperty("generateOnStart").boolValue = true; so.FindProperty("useFixedSeed").boolValue = false; so.FindProperty("forcedTheme").objectReferenceValue = null; so.ApplyModifiedPropertiesWithoutUndo();
        so = new SerializedObject(Object.FindFirstObjectByType<EnemySpawner>()); so.FindProperty("logSpawnStats").boolValue = false; so.ApplyModifiedPropertiesWithoutUndo();
        // Preserve enabled scene ordering; add GameScene only if it is absent/disabled.
        string path = "Assets/_Project/Scenes/GameScene.unity"; var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        var existing = scenes.Find(s => s.path == path); if (existing != null) existing.enabled = true; else scenes.Add(new EditorBuildSettingsScene(path, true)); EditorBuildSettings.scenes = scenes.ToArray();
    }
}
