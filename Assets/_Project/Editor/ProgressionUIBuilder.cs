using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static FantasyUIAuthoring;

public static partial class ProgressionUIBuilder
{
    const string GamePath = "Assets/_Project/Scenes/GameScene.unity", MainPath = "Assets/_Project/Scenes/MainMenu.unity", Prefabs = "Assets/_Project/Prefabs/UI/";
    static TowerData[] towers;
    static GameObject settingsPrefab, cardPrefab, choicePrefab, audioPrefab, eventPrefab;
    [MenuItem("Tools/ExpeditionDefenders/Milestones 24-25/Build Main Menu and Progression UI")]
    public static void Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || (scene.path != GamePath && scene.path != MainPath)) throw new Exception("Open saved GameScene or MainMenu in Edit Mode before authoring progression UI.");
        if (scene.path != GamePath) EditorSceneManager.OpenScene(GamePath);
        var canvas = Object.FindFirstObjectByType<WaveHUD>().GetComponentInParent<Canvas>(); Typeface = canvas.GetComponentInChildren<TMP_Text>(true).font;
        towers = new[] { "Archer", "Cannon", "Frost", "Arcane", "WarBanner", "Storm" }.Select(n => AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_" + n + ".asset")).ToArray();
        if (Typeface == null || !TowerPresentation.ValidCatalog(towers)) throw new Exception("Existing SDF font and all six configured towers are required.");
        Directory.CreateDirectory(Prefabs); Directory.CreateDirectory("Assets/_Project/Art/UI"); AssetDatabase.Refresh();
        settingsPrefab = BuildSettingsPrefab(); cardPrefab = BuildCardPrefab(); choicePrefab = BuildChoicePrefab();
        var audio = Object.FindFirstObjectByType<AudioManager>(); if (audio == null) throw new Exception("GameScene must contain its configured AudioManager.");
        audioPrefab = SavePrefab(Object.Instantiate(audio.gameObject), "AudioService");
        var events = Object.FindFirstObjectByType<EventSystem>(); if (events == null || events.GetComponent<InputSystemUIInputModule>() == null) throw new Exception("Existing Input System EventSystem is required.");
        events.sendNavigationEvents = true;
        var eventCopy = Object.Instantiate(events.gameObject);
        // Scene-local action-reference objects cannot be persisted in a prefab.
        // Bind the imported action subassets so every menu instance retains working input.
        var module = eventCopy.GetComponent<InputSystemUIInputModule>();
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        var references = AssetDatabase.LoadAllAssetsAtPath("Assets/InputSystem_Actions.inputactions").OfType<InputActionReference>().ToArray();
        InputActionReference Action(string name) => references.First(r => r.action.id == actions.FindAction("UI/" + name, true).id);
        module.actionsAsset = actions;
        // The package setter treats two references to the same action as equal.
        // Clear the copied scene references before replacing them with asset references.
        module.point = module.leftClick = module.rightClick = module.middleClick = module.scrollWheel = module.move = module.submit = module.cancel = null;
        module.point = Action("Point"); module.leftClick = Action("Click"); module.rightClick = Action("RightClick");
        module.middleClick = Action("MiddleClick"); module.scrollWheel = Action("ScrollWheel"); module.move = Action("Navigate"); module.submit = Action("Submit"); module.cancel = Action("Cancel");
        eventPrefab = SavePrefab(eventCopy, "UI_EventSystem");
        ConfigureGameplay(canvas); RestoreProduction(); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene); EditorSceneManager.SaveScene(canvas.gameObject.scene);
        BuildMainMenu();
        var others = EditorBuildSettings.scenes.Where(s => s.path != MainPath && s.path != GamePath).ToArray();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainPath, true), new EditorBuildSettingsScene(GamePath, true) }.Concat(others).ToArray();
        AssetDatabase.SaveAssets(); Debug.Log("Milestones24-25: scene-authored main menu, reusable progression/settings views, construction HUD and result settlement UI saved.");
    }
    static GameObject SavePrefab(GameObject temporary, string name)
    { temporary.name = name; var prefab = PrefabUtility.SaveAsPrefabAsset(temporary, Prefabs + name + ".prefab"); Object.DestroyImmediate(temporary); return prefab; }
    static RectTransform Instance(GameObject prefab, Transform parent, string name)
    { var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent); go.name = name; return go.GetComponent<RectTransform>(); }
    static GameObject BuildSettingsPrefab()
    {
        var r = Card("AudioSettings", null, 0, 0, 640, 480); Center(r); var component = r.gameObject.AddComponent<AudioSettingsUI>();
        Text("Heading", r, 0, -24, 580, 40, "AUDIO SETTINGS", 28, Gold, true);
        Text("Subtitle", r, 0, -67, 580, 22, "Set the sound of your expedition", 14, Muted);
        string[] names = { "Master", "Music", "SFX", "UI" }; var labels = new TMP_Text[4];
        for (int i = 0; i < names.Length; i++)
        {
            float y = -104 - i * 68;
            LeftText(names[i] + " Label", r, 48, y, 400, 20, names[i].ToUpperInvariant(), 14, Muted, true);
            labels[i] = Text(names[i] + " Percent", r, 0, y, 85, 20, "--", 14, Gold); Right(labels[i].rectTransform); labels[i].rectTransform.anchoredPosition = new Vector2(-48, y); labels[i].alignment = TextAlignmentOptions.Right;
            var sliderRect = Rect(names[i] + " Slider", r, 0, y - 26, 544, 28); var slider = sliderRect.gameObject.AddComponent<Slider>(); slider.minValue = 0; slider.maxValue = 1;
            var background = Rect("Track", sliderRect, 0, -11, 544, 6); Image(background, new Color(.15f, .22f, .2f), true);
            var fill = Rect("Fill", sliderRect, 0, 0, 0, 0); Stretch(fill, 0, 11, 0, 11); Image(fill, new Color(.68f, .59f, .38f)); slider.fillRect = fill;
            var area = Rect("Handle Area", sliderRect, 0, 0, 0, 0); Stretch(area, 7, 0, 7, 0);
            var handle = Rect("Handle", area, 0, 0, 14, 24); Center(handle); var image = Image(handle, Gold, true); slider.handleRect = handle; slider.targetGraphic = image;
            Ref(component, names[i].ToLowerInvariant(), slider);
        }
        Refs(component, "percentages", labels);
        Ref(component, "status", Text("Status", r, 0, -382, 570, 20, "Changes are saved automatically.", 12, Muted));
        var close = Button("Close", r, 0, -414, 544, 42, "DONE", 15, true); Ref(component, "closeButton", close);
        var sliders = r.GetComponentsInChildren<Slider>();
        for (int i = 0; i < sliders.Length; i++) { var n = sliders[i].navigation; n.mode = Navigation.Mode.Explicit; n.selectOnUp = i == 0 ? close : sliders[i - 1]; n.selectOnDown = i == 3 ? close : sliders[i + 1]; sliders[i].navigation = n; }
        var navigation = close.navigation; navigation.mode = Navigation.Mode.Explicit; navigation.selectOnUp = sliders[3]; navigation.selectOnDown = sliders[0]; close.navigation = navigation;
        return SavePrefab(r.gameObject, "UI_AudioSettings");
    }
    static GameObject BuildCardPrefab()
    {
        var r = Card("TowerCard", null, 0, 0, 352, 282); var card = r.gameObject.AddComponent<TowerCardUI>(); Ref(card, "data", towers[0]);
        Sigil("Sigil", r, -144, -16, 44, "archer");
        Ref(card, "title", LeftText("Name", r, 72, -18, 264, 25, "Archer Tower", 19, Gold, true));
        Ref(card, "ownership", LeftText("Ownership", r, 72, -46, 230, 18, "OWNED", 11, Muted, true));
        Ref(card, "ownershipMark", Image(Rect("Ownership Mark", r, -164, -68, 24, 2), Gold));
        Ref(card, "role", LeftText("Role", r, 18, -79, 200, 20, "SINGLE TARGET", 11, Muted, true));
        var cost = Text("Cost", r, 0, -77, 120, 24, "100 GOLD", 14, Gold, true); Right(cost.rectTransform); cost.rectTransform.anchoredPosition = new Vector2(-18, -77); cost.alignment = TextAlignmentOptions.Right; Ref(card, "cost", cost);
        Ref(card, "stats", LeftText("Stats", r, 18, -106, 316, 22, "", 12, Color.white));
        Ref(card, "mechanic", LeftText("Mechanic", r, 18, -136, 316, 48, "", 12, Muted, false, true));
        Image(Rect("Upgrade Divider", r, 0, -190, 316, 1), new Color(.25f, .32f, .26f));
        Ref(card, "level2", LeftText("Level2", r, 18, -199, 316, 34, "", 11.5f, Muted));
        Ref(card, "level3", LeftText("Level3", r, 18, -239, 316, 34, "", 11.5f, Muted));
        card.Refresh(null); return SavePrefab(r.gameObject, "UI_TowerCard");
    }
    static GameObject BuildChoicePrefab()
    {
        var b = Button("TowerChoice", null, 0, 0, 146, 80, "", 12); Object.DestroyImmediate(b.GetComponentInChildren<TMP_Text>().gameObject);
        var r = b.GetComponent<RectTransform>(); var choice = r.gameObject.AddComponent<TowerChoiceUI>(); Ref(choice, "data", towers[0]); Ref(choice, "button", b);
        Sigil("Sigil", r, -48, -24, 38, "archer");
        Text("Shortcut", r, -59, -4, 22, 18, "1", 11, Gold, true);
        Ref(choice, "title", LeftText("Name", r, 54, -23, 88, 20, "Archer", 12, Gold, true));
        Ref(choice, "cost", LeftText("Cost", r, 54, -43, 88, 17, "100 GOLD", 11, Color.white));
        Ref(choice, "state", Text("State", r, 0, -64, 138, 14, "OWNED", 9, Muted, true));
        var selection = Image(Rect("Selected", r, 0, -78, 146, 2), Gold); selection.enabled = false; Ref(choice, "selection", selection);
        return SavePrefab(r.gameObject, "UI_TowerChoice");
    }
    static void BuildMainMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MainMenuDioramaBuilder.Build(); PrefabUtility.InstantiatePrefab(audioPrefab); PrefabUtility.InstantiatePrefab(eventPrefab);
        var go = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); go.layer = 5;
        var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.pixelPerfect = true;
        var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 1000); scaler.matchWidthOrHeight = .5f;
        var controller = go.AddComponent<MainMenuUI>(); Refs(controller, "towers", towers);
        var nav = Rect("Navigation", go.transform, 0, 0, 410, 0); nav.anchorMin = Vector2.zero; nav.anchorMax = new Vector2(0, 1); nav.pivot = new Vector2(0, .5f); nav.sizeDelta = new Vector2(410, 0); Image(nav, new Color(.025f, .055f, .045f, .97f), true);
        LeftText("Eyebrow", nav, 48, -35, 330, 22, "A ROGUELITE TOWER DEFENSE", 12, Muted, true);
        LeftText("Title", nav, 48, -73, 336, 118, "EXPEDITION\nDEFENDERS", 44, Gold, true);
        LeftText("Subtitle", nav, 48, -218, 320, 48, "Build your defenses.\nBring your expedition home.", 16, Muted);
        string[] fields = { "startButton", "collectionButton", "summoningButton", "statisticsButton", "settingsButton", "quitButton" };
        string[] titles = { "START EXPEDITION", "TOWER COLLECTION", "TOWER SUMMONING", "LIFETIME STATISTICS", "SETTINGS", "QUIT GAME" };
        for (int i = 0; i < fields.Length; i++) { var button = Button(titles[i], nav, 48, -300 - 75 * i, 330, 58, titles[i], 15, i == 0); Left(button.GetComponent<RectTransform>()); Ref(controller, fields[i], button); }
        var edition = LeftText("Footer", nav, 48, 0, 330, 50, "THE EMERALD FRONTIER\nVictory earns crystals. Every tower has a role.", 11, Muted, false, true); edition.rectTransform.anchorMin = edition.rectTransform.anchorMax = new Vector2(0, 0); edition.rectTransform.pivot = Vector2.zero; edition.rectTransform.anchoredPosition = new Vector2(48, 36);
        var wallet = Text("Wallet", go.transform, 0, -36, 510, 32, "CRYSTALS  --", 22, Gold, true); Right(wallet.rectTransform); wallet.rectTransform.anchoredPosition = new Vector2(-48, -36); wallet.alignment = TextAlignmentOptions.Right; Ref(controller, "wallet", wallet);
        var completion = Text("Collection Progress", go.transform, 0, -76, 510, 24, "3 / 6 DEFENDERS", 13, Muted); Right(completion.rectTransform); completion.rectTransform.anchoredPosition = new Vector2(-48, -76); completion.alignment = TextAlignmentOptions.Right; Ref(controller, "collectionProgress", completion);
        var back = Button("BackToCamp", go.transform, 424, -65, 220, 38, "<  BACK TO CAMP", 12); Left(back.GetComponent<RectTransform>()); Ref(controller, "homeButton", back);
        var content = Rect("Content", go.transform, 0, 0, 0, 0); Stretch(content, 424, 76, 48, 142);
        var home = Rect("Home", content, 0, 0, 0, 0); Stretch(home); Ref(controller, "home", home.gameObject);
        Text("Expedition Brief", home, 0, -6, 1000, 26, "20 WAVES   /   3 WILDERNESSES   /   6 DEFENDERS", 13, Gold, true);
        var caption = Card("Hero Caption", home, 0, 0, 900, 90); caption.anchorMin = caption.anchorMax = new Vector2(.5f, 0); caption.pivot = new Vector2(.5f, 0); caption.anchoredPosition = new Vector2(0, 24);
        Text("Heading", caption, 0, -18, 840, 28, "A NEW ROUTE. A NEW DEFENSE.", 21, Gold, true); Text("Description", caption, 0, -52, 840, 24, "Gather your defenders and face the wilds beyond the castle.", 14, Muted);
        var collection = ContentPanel("Collection", content, "TOWER COLLECTION", "Inspect every defender. Summon locked towers to take them into battle."); var collectionUI = collection.gameObject.AddComponent<TowerCollectionUI>(); Ref(controller, "collection", collection.gameObject);
        var cards = new TowerCardUI[6];
        for (int i = 0; i < cards.Length; i++)
        { var r = Instance(cardPrefab, collection, towers[i].TowerName); r.anchoredPosition = new Vector2((i % 3 - 1) * 368, -86 - i / 3 * 296); cards[i] = r.GetComponent<TowerCardUI>(); Ref(cards[i], "data", towers[i]); RefString(r.GetComponentInChildren<TowerSigilGraphic>(), "towerId", towers[i].TowerId); cards[i].Refresh(null); }
        Refs(collectionUI, "cards", cards); Ref(collectionUI, "status", Text("Status", collection, 0, -688, 1090, 38, "", 12, Muted, false, true));
        var summoning = BuildSummoning(content); Ref(controller, "summoning", summoning.gameObject);
        var statistics = BuildStatistics(content); Ref(controller, "statistics", statistics.gameObject);
        var settingsHost = ContentPanel("Settings", content, "SETTINGS", "Tune your volume preferences for the next expedition."); var settings = Instance(settingsPrefab, settingsHost, "AudioSettings"); Center(settings); Ref(controller, "settings", settings.GetComponent<AudioSettingsUI>()); Ref(controller, "settingsRoot", settingsHost.gameObject);
        var status = LeftText("Progression Status", go.transform, 0, 0, 0, 56, "", 12, Muted, false, true); status.rectTransform.anchorMin = Vector2.zero; status.rectTransform.anchorMax = new Vector2(1, 0); status.rectTransform.offsetMin = new Vector2(424, 12); status.rectTransform.offsetMax = new Vector2(-200, 70); Ref(controller, "status", status);
        var retry = Button("RetryLoad", go.transform, 0, 0, 140, 34, "RETRY SAVE LOAD", 11); retry.GetComponent<RectTransform>().anchorMin = retry.GetComponent<RectTransform>().anchorMax = Vector2.one; retry.GetComponent<RectTransform>().pivot = Vector2.one; retry.GetComponent<RectTransform>().anchoredPosition = new Vector2(-48, 0); retry.GetComponent<RectTransform>().anchorMin = retry.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0); retry.GetComponent<RectTransform>().anchoredPosition = new Vector2(-48, 60); Ref(controller, "retryButton", retry); retry.gameObject.SetActive(false);
        collection.gameObject.SetActive(false); summoning.gameObject.SetActive(false); statistics.gameObject.SetActive(false); settingsHost.gameObject.SetActive(false); back.gameObject.SetActive(false);
        EditorSceneManager.SaveScene(scene, MainPath);
    }
    static RectTransform ContentPanel(string name, Transform parent, string heading, string description)
    {
        var r = Rect(name, parent, 0, 0, 0, 0); Stretch(r); Image(r, new Color(.025f, .055f, .048f, .97f), true);
        Text("Heading", r, 0, -18, 1090, 35, heading, 27, Gold, true); Text("Description", r, 0, -58, 1090, 22, description, 13, Muted); return r;
    }
    static RectTransform BuildSummoning(Transform parent)
    {
        var r = ContentPanel("Summoning", parent, "TOWER SUMMONING", "Only unowned defenders enter the draw. Every successful pull unlocks someone new."); var ui = r.gameObject.AddComponent<TowerSummoningUI>(); Refs(ui, "unlockableTowers", towers.Skip(3).ToArray());
        Sigil("Summoning Crystal", r, -245, -125, 180, "crystal");
        Ref(ui, "wallet", Text("Wallet", r, -245, -336, 440, 30, "CRYSTALS  --", 23, Gold, true));
        var pull = Button("Summon", r, -245, -389, 430, 58, "SUMMON  /  100 CRYSTALS", 16, true); Ref(ui, "summonButton", pull); Ref(ui, "pullLabel", pull.GetComponentInChildren<TMP_Text>());
        Ref(ui, "status", Text("Status", r, -245, -470, 430, 122, "", 15, Muted, false, true));
        Text("Eligibility", r, 245, -126, 420, 28, "REMAINING DEFENDERS", 16, Gold, true);
        var odds = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        { var row = Card(towers[i + 3].TowerName, r, 245, -181 - i * 82, 430, 68); Sigil("Sigil", row, -170, -12, 44, towers[i + 3].TowerId); LeftText("Name", row, 76, -13, 330, 25, towers[i + 3].TowerName, 18, Color.white, true); odds[i] = LeftText("Chance", row, 76, -40, 320, 20, "", 12, Purple, true); }
        Refs(ui, "odds", odds); Ref(ui, "progress", Text("Progress", r, 245, -460, 430, 80, "", 19, Muted, true)); Text("No Purchases", r, 245, -566, 430, 52, "Earn crystals in expeditions.\nNo real-money purchases.", 14, Muted);
        var reveal = Rect("UnlockReveal", r, 0, 0, 0, 0); Stretch(reveal); Image(reveal, new Color(.025f, .045f, .04f, .99f), true); var fade = reveal.gameObject.AddComponent<CanvasGroup>(); Ref(ui, "revealRoot", reveal.gameObject); Ref(ui, "revealFade", fade);
        Ref(ui, "revealHeading", Text("Heading", reveal, 0, -70, 1000, 40, "DEFENDER UNLOCKED", 28, Gold, true)); Ref(ui, "revealIcon", Sigil("RevealSigil", reveal, 0, -145, 190, "crystal"));
        Ref(ui, "revealName", Text("Name", reveal, 0, -377, 1000, 48, "", 32, Gold, true)); Ref(ui, "revealMechanic", Text("Mechanic", reveal, 0, -440, 760, 80, "", 17, Muted, false, true));
        Text("Saved", reveal, 0, -540, 800, 26, "PERMANENT UNLOCK  /  SUCCESSFULLY SAVED", 13, Purple, true);
        var close = Button("Continue", reveal, 0, -590, 480, 54, "CONTINUE", 16, true); Ref(ui, "continueButton", close); Loop(close); reveal.gameObject.SetActive(false); return r;
    }
    static RectTransform BuildStatistics(Transform parent)
    {
        var r = ContentPanel("Statistics", parent, "LIFETIME STATISTICS", "Your record across completed expeditions."); var ui = r.gameObject.AddComponent<LifetimeStatisticsUI>(); var values = new TMP_Text[7];
        string[] names = { "FINISHED EXPEDITIONS", "VICTORIES", "DEFEATS", "WIN RATE", "LIFETIME ENEMIES DEFEATED", "DEFENDERS OWNED", "CRYSTAL BALANCE" };
        for (int i = 0; i < values.Length; i++) { var cell = Card(names[i], r, i % 2 == 0 ? -268 : 268, -104 - i / 2 * 126, 516, 106); Text("Label", cell, 0, -15, 490, 22, names[i], 12, Muted, true); values[i] = Text("Value", cell, 0, -43, 490, 50, "--", 34, i == 6 ? Gold : Color.white, true); }
        Refs(ui, "values", values); Ref(ui, "status", Text("Status", r, 0, -634, 1070, 50, "", 13, Muted, false, true)); return r;
    }
}
