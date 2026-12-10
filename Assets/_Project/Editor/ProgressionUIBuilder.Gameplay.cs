using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static FantasyUIAuthoring;

public static partial class ProgressionUIBuilder
{
    static void ConfigureGameplay(Canvas canvas)
    {
        var controller = Object.FindFirstObjectByType<ExpeditionMenuUI>(); var modal = Field<GameObject>(controller, "modalRoot").transform;
        Ref(controller, "rewardManager", Object.FindFirstObjectByType<ExpeditionRewardManager>());
        // Preserve existing card/controller identities and reflow their presentation for progression.
        var results = Field<GameObject>(controller, "resultsCard").GetComponent<RectTransform>(); results.sizeDelta = new Vector2(720, 712);
        Move(results, "Inner Panel", 0, -3, 714, 706); Move(results, "Top Rule", 0, -9, 702, 1); Move(results, "Bottom Rule", 0, -702, 702, 1);
        Move(results, "ResultEmblem", 0, -10, 70, 70); MoveText(results, "Heading", 0, -84, 680, 38, 32); MoveText(results, "Subtitle", 0, -126, 680, 24, 15); MoveText(results, "Theme", 0, -157, 680, 22, 12);
        Move(results, "ThemeDivider", 0, -186, 656, 1);
        string[] stats = { "WAVES COMPLETED", "CASTLE REMAINING", "ENEMIES DEFEATED", "ENEMIES ESCAPED", "BOSSES DEFEATED", "BOSSES ESCAPED", "GOLD REMAINING", "ACTIVE PLAY TIME" };
        for (int i = 0; i < stats.Length; i++)
        { Move(results, stats[i], i % 2 == 0 ? -168 : 168, -197 - i / 2 * 46, 320, 42); var cell = results.Find(stats[i]); MoveText(cell, "Label", 0, -2, 304, 14, 10); MoveText(cell, "Value", 0, -16, 304, 25, 20); }
        MoveText(results, "Seed", 0, -390, 680, 17, 10);
        Remove(results, "Progression"); var progression = Rect("Progression", results, 0, -419, 656, 140); Image(progression, new Color(.2f, .22f, .2f, .3f));
        LeftText("Reward Heading", progression, 14, -9, 620, 18, "EXPEDITION CRYSTALS", 11, Gold, true);
        Ref(controller, "rewardBreakdown", LeftText("Breakdown", progression, 14, -34, 296, 62, "", 12, Muted));
        Ref(controller, "earnedCrystals", Text("Earned", progression, 160, -32, 310, 35, "", 24, Gold, true));
        Ref(controller, "crystalWallet", Text("Wallet", progression, 160, -74, 310, 24, "", 13, Color.white));
        Ref(controller, "settlementStatus", LeftText("Save Status", progression, 14, -108, 480, 28, "", 11, Muted, false, true));
        var retry = Button("Retry Save", progression, 251, -104, 136, 28, "RETRY SAVE", 11, true); Ref(controller, "retrySaveButton", retry);
        var restart = Field<Button>(controller, "resultRestartButton"); var quit = Field<Button>(controller, "resultQuitButton");
        SetButton(restart, -224, -589, 208, 44, "RESTART EXPEDITION", 12); SetButton(quit, 224, -589, 208, 44, "QUIT GAME", 13);
        Remove(results, "ReturnToMainMenu"); var main = Button("ReturnToMainMenu", results, 0, -589, 208, 44, "MAIN MENU", 13, true); Ref(controller, "resultMainMenuButton", main); Loop(restart, main, quit);
        var retryNav = retry.navigation; retryNav.mode = Navigation.Mode.Explicit; retryNav.selectOnDown = restart; retryNav.selectOnUp = quit; retry.navigation = retryNav;
        MoveText(results, "Shortcut", 0, -658, 680, 22, 11);
        foreach (var stud in results.Cast<Transform>().Where(t => t.name == "Frame Stud")) { var r = stud.GetComponent<RectTransform>(); r.anchoredPosition = new Vector2(Mathf.Sign(r.anchoredPosition.x) * 349, -356); }
        var pause = Field<GameObject>(controller, "pauseCard").GetComponent<RectTransform>(); pause.sizeDelta = new Vector2(440, 552); Move(pause, "Inner Panel", 0, -3, 434, 546); Move(pause, "Bottom Rule", 0, -542, 422, 1);
        MoveText(pause, "Heading", 0, -24, 400, 44, 32); MoveText(pause, "Subtitle", 0, -74, 400, 24, 13);
        var resume = Field<Button>(controller, "resumeButton"); SetButton(resume, 0, -110, 360, 44, "RESUME EXPEDITION", 15);
        MoveText(pause, "CurrentSpeed", 0, -168, 400, 22, 12); Move(pause, "NormalSpeed", -93, -198, 174, 36); Move(pause, "DoubleSpeed", 93, -198, 174, 36);
        var pauseRestart = Field<Button>(controller, "pauseRestartButton"); var pauseQuit = Field<Button>(controller, "pauseQuitButton"); SetButton(pauseRestart, 0, -260, 360, 40, "RESTART EXPEDITION", 14); SetButton(pauseQuit, 0, -410, 360, 40, "QUIT GAME", 14);
        Remove(pause, "ReturnToMainMenu"); var pauseMain = Button("ReturnToMainMenu", pause, 0, -310, 360, 40, "RETURN TO MAIN MENU", 14); Ref(controller, "pauseMainMenuButton", pauseMain);
        Remove(pause, "Settings"); var settingsButton = Button("Settings", pause, 0, -360, 360, 40, "SETTINGS", 14); Ref(controller, "settingsButton", settingsButton);
        MoveText(pause, "Shortcuts", 0, -496, 410, 20, 11); Loop(resume, Field<Button>(controller, "pauseNormalButton"), Field<Button>(controller, "pauseDoubleButton"), pauseRestart, pauseMain, settingsButton, pauseQuit);
        foreach (var stud in pause.Cast<Transform>().Where(t => t.name == "Frame Stud")) stud.GetComponent<RectTransform>().anchoredPosition = new Vector2(Mathf.Sign(stud.GetComponent<RectTransform>().anchoredPosition.x) * 209, -276);
        var confirm = Field<GameObject>(controller, "confirmationCard").GetComponent<RectTransform>(); confirm.sizeDelta = new Vector2(580, 322); Move(confirm, "Inner Panel", 0, -3, 574, 316); Move(confirm, "Top Rule", 0, -9, 562, 1); Move(confirm, "Bottom Rule", 0, -312, 562, 1);
        MoveText(confirm, "Heading", 0, -30, 540, 36, 22); var body = MoveText(confirm, "Body", 0, -94, 526, 112, 16); body.textWrappingMode = TextWrappingModes.Normal;
        SetButton(Field<Button>(controller, "confirmButton"), -136, -240, 256, 44, "CONFIRM", 12); SetButton(Field<Button>(controller, "cancelButton"), 136, -240, 256, 44, "KEEP EXPEDITION", 12);
        foreach (var stud in confirm.Cast<Transform>().Where(t => t.name == "Frame Stud")) stud.GetComponent<RectTransform>().anchoredPosition = new Vector2(Mathf.Sign(stud.GetComponent<RectTransform>().anchoredPosition.x) * 279, -161);
        Remove(modal, "AudioSettings"); var settings = Instance(settingsPrefab, modal, "AudioSettings"); Center(settings); Ref(controller, "settings", settings.GetComponent<AudioSettingsUI>()); settings.gameObject.SetActive(false);
        // Existing build hint is preserved but replaced on screen by the six-tower construction panel.
        var old = canvas.transform.Find("BuildControls"); if (old != null) old.gameObject.SetActive(false);
        Remove(canvas.transform, "TowerConstruction"); var construction = Card("TowerConstruction", canvas.transform, 0, 18, 940, 120); construction.anchorMin = construction.anchorMax = new Vector2(.5f, 0); construction.pivot = new Vector2(.5f, 0);
        var hud = construction.gameObject.AddComponent<TowerConstructionUI>(); Ref(hud, "input", Object.FindFirstObjectByType<TowerSelectionInput>()); Ref(hud, "placement", Object.FindFirstObjectByType<TowerPlacement>()); Ref(hud, "gold", Object.FindFirstObjectByType<GoldManager>()); Ref(hud, "game", Object.FindFirstObjectByType<GameManager>());
        Ref(hud, "status", Text("Status", construction, 0, -6, 916, 18, "CHOOSE A DEFENDER", 11, Muted, true));
        var choices = new TowerChoiceUI[6];
        for (int i = 0; i < choices.Length; i++)
        { var r = Instance(choicePrefab, construction, towers[i].TowerName); r.anchoredPosition = new Vector2(-385 + i * 154, -30); choices[i] = r.GetComponent<TowerChoiceUI>(); Ref(choices[i], "data", towers[i]); RefString(r.GetComponentInChildren<TowerSigilGraphic>(), "towerId", towers[i].TowerId); r.Find("Shortcut").GetComponent<TMP_Text>().text = (i + 1).ToString(); }
        Refs(hud, "choices", choices);
        // Ensure existing full-screen overlays remain last, above construction and management controls.
        controller.transform.SetAsLastSibling();
    }
    static void Move(Transform parent, string name, float x, float y, float w, float h)
    { var r = parent.Find(name).GetComponent<RectTransform>(); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); }
    static TMP_Text MoveText(Transform parent, string name, float x, float y, float w, float h, float size)
    { Move(parent, name, x, y, w, h); var t = parent.Find(name).GetComponent<TMP_Text>(); t.fontSize = size; return t; }
    static void SetButton(Button button, float x, float y, float w, float h, string label, float size)
    { var r = button.GetComponent<RectTransform>(); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); var text = button.GetComponentInChildren<TMP_Text>(); text.text = label; text.fontSize = size; text.rectTransform.sizeDelta = new Vector2(w - 12, h - 4); var highlight = r.Find("Top Highlight"); if (highlight != null) highlight.GetComponent<RectTransform>().sizeDelta = new Vector2(w, 1); }
    static void RestoreProduction()
    {
        Set(Object.FindFirstObjectByType<GoldManager>(), "startingGold", 350); Set(Object.FindFirstObjectByType<CastleHealth>(), "maxHealth", 20);
        var wave = Object.FindFirstObjectByType<WaveManager>(); Set(wave, "buildPhaseDuration", 20f);
        Ref(wave, "waveData", AssetDatabase.LoadAssetAtPath<ExpeditionWaveData>("Assets/_Project/ScriptableObjects/Waves/WD_StandardExpedition.asset")); Ref(wave, "enemyRoster", AssetDatabase.LoadAssetAtPath<EnemyRoster>("Assets/_Project/ScriptableObjects/Enemies/ER_Standard.asset")); Ref(wave, "bossRoster", AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset"));
        var map = Object.FindFirstObjectByType<ExpeditionMapGenerator>(); Set(map, "generateOnStart", true); Set(map, "useFixedSeed", false); Ref(map, "forcedTheme", null); Set(Object.FindFirstObjectByType<EnemySpawner>(), "logSpawnStats", false); Set(Object.FindFirstObjectByType<ProjectilePool>(), "logPoolActivity", false);
        foreach (var data in towers)
        {
            string path = AssetDatabase.GetAssetPath(data.TowerPrefab); var root = PrefabUtility.LoadPrefabContents(path);
            try { foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true)) foreach (string field in new[] { "logAttacks", "logImpacts", "logHits" }) { var s = new SerializedObject(component); var p = s.FindProperty(field); if (p != null) { p.boolValue = false; s.ApplyModifiedPropertiesWithoutUndo(); } } PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
    static void Set(Object target, string field, object value)
    { var s = new SerializedObject(target); var p = s.FindProperty(field); if (value is int i) p.intValue = i; else if (value is float f) p.floatValue = f; else if (value is bool b) p.boolValue = b; s.ApplyModifiedPropertiesWithoutUndo(); }
}
