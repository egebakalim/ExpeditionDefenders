using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static partial class ProgressionUIRegression
{
    static IEnumerator SummoningAndGameplay()
    {
        Check(Find<GameManager>() != null && Snapshot().crystals == 300 && Snapshot().unlockedTowerIds.Count == 3, "Direct GameScene startup initializes one audio service and isolated funded starter save");
        Check(Mathf.Approximately(AudioManager.Instance.MasterVolume, .37f) && Mathf.Approximately(AudioManager.Instance.MusicVolume, .28f) && Mathf.Approximately(AudioManager.Instance.SFXVolume, .56f) && Mathf.Approximately(AudioManager.Instance.UIVolume, .64f), "Audio preferences survive a new Play Mode session and direct gameplay startup");
        var abandon = Abandon(); while (abandon.MoveNext()) yield return abandon.Current;
        var menu = Find<MainMenuUI>(); foreach (var x in Click(Button(menu, "summoningButton"))) yield return x; var summon = Find<TowerSummoningUI>();
        string funded = ProgressionSaveSystem.SavePath; string originalDirectory = Path.GetDirectoryName(funded); string blocked = Path.Combine(Root, "not-a-directory"); File.WriteAllText(blocked, "isolated write-failure fixture"); SetDirectory(blocked);
        Button(summon, "summonButton").onClick.Invoke();
        Check(!summon.IsRevealing && Snapshot().crystals == 300 && Snapshot().unlockedTowerIds.Count == 3 && Field<TMP_Text>(summon, "status").text.Contains("not saved"), "Gacha write failure gives a clear error, no debit, no ownership and no false reveal");
        SetDirectory(originalDirectory); Check(JsonUtility.FromJson<ProgressionSaveData>(File.ReadAllText(funded)).crystals == 300, "Failed gacha leaves the persisted wallet unchanged");
        foreach (var x in Click(Button(menu, "homeButton"))) yield return x; foreach (var x in Click(Button(menu, "summoningButton"))) yield return x;
        Resolution(1920, 1080); foreach (var x in Frames(6)) yield return x;
        for (int pull = 0; pull < 3; pull++)
        {
            var before = Snapshot(); foreach (var x in Click(Button(summon, "summonButton"))) yield return x;
            for (int repeat = 0; repeat < 5; repeat++) Button(summon, "summonButton").onClick.Invoke();
            var after = Snapshot(); string id = summon.LastUnlockedTowerId;
            Check(summon.IsRevealing && id != null && !before.unlockedTowerIds.Contains(id) && after.unlockedTowerIds.Contains(id) && after.crystals == before.crystals - 100 && after.unlockedTowerIds.Count == before.unlockedTowerIds.Count + 1, "Pull" + (pull + 1) + ": exactly100 crystals purchases one previously unowned tower despite rapid repeated input");
            Check(Disk().crystals == after.crystals && Disk().unlockedTowerIds.Contains(id), "Pull" + (pull + 1) + ": transaction is committed to disk before reveal completion");
            foreach (var x in Until(() => Button(summon, "continueButton").interactable, "unscaled summon reveal")) yield return x;
            Check(Field<TMP_Text>(summon, "revealName").text == Data(id == "war_banner" ? "WarBanner" : id == "arcane" ? "Arcane" : "Storm").TowerName, "Reveal uses the authoritative returned ID, never a second random result");
            if (pull == 0) { Layout("Unlock reveal1920"); foreach (var x in Capture("UnlockReveal-1920x1080")) yield return x; }
            foreach (var x in Click(Button(summon, "continueButton"))) yield return x;
            if (pull < 2) Check(Field<TMP_Text[]>(summon, "odds").Count(t => t.text.Contains(pull == 0 ? "50%" : "100%")) == 2 - pull, "Remaining eligible probabilities refresh equally after the saved unlock");
        }
        Check(Snapshot().crystals == 0 && Snapshot().unlockedTowerIds.Count == 6 && !Button(summon, "summonButton").interactable && !ProgressionSaveSystem.TryPullTower(out _, out _) && Snapshot().crystals == 0, "Three successful pulls complete collection; further pulls are disabled and cannot deduct crystals");
        foreach (var x in Capture("Summoning-Complete-1920x1080")) yield return x;
        foreach (var x in Click(Button(menu, "startButton"))) yield return x; foreach (var x in Until(() => Find<GameManager>() != null, "owned tower gameplay")) yield return x; Services("All-owned gameplay");
        var game = Find<GameManager>(); var wave = Find<WaveManager>(); typeof(WaveManager).GetProperty("BuildTimeRemaining").SetValue(wave, 1000f);
        var placement = Find<TowerPlacement>(); var gold = Find<GoldManager>(); var choices = Field<TowerChoiceUI[]>(Find<TowerConstructionUI>(), "choices");
        for (int i = 0; i < 6; i++)
        {
            foreach (var x in Key((UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + i))) yield return x;
            Check(placement.SelectedTower == choices[i].Data && placement.IsPlacing && Field<TMP_Text>(choices[i], "state").text == "SELECTED", "Owned shortcut" + (i + 1) + " selects the correct tower and updates HUD feedback");
        }
        placement.CancelPlacement(); foreach (var x in Key(UnityEngine.InputSystem.Key.B)) yield return x; Check(placement.SelectedTower == Data("Archer"), "Existing B Archer shortcut remains available"); placement.CancelPlacement();
        foreach (var x in Click(Button(choices[3], "button"))) yield return x; Check(placement.SelectedTower == Data("Arcane") && gold.CurrentGold == 350 && Object.FindObjectsByType<TowerInstance>(FindObjectsSortMode.None).Length == 0, "Available HUD click enters the actual placement system without placing or selecting through UI"); placement.CancelPlacement();
        TowerInstance banner = null, archer = null; placement.TowerConstructed += t => { if (t.Data.TowerId == "war_banner") banner = t; else if (t.Data.TowerId == "archer") archer = t; };
        var bannerSite = Site(Data("WarBanner")); foreach (var x in Click(Camera.main.WorldToScreenPoint(bannerSite))) yield return x; placement.CancelPlacement();
        Check(banner != null && gold.CurrentGold == 190, "Actual world mouse construction purchases War Banner for160");
        var archerSite = Site(Data("Archer"), bannerSite); foreach (var x in Click(Camera.main.WorldToScreenPoint(archerSite))) yield return x; placement.CancelPlacement();
        Check(archer != null && gold.CurrentGold == 90, "Actual free-form mouse construction purchases Archer for100");
        var selection = Find<TowerSelection>(); var management = Find<TowerManagementUI>(); selection.Select(banner); foreach (var x in Frames()) yield return x;
        Check(Field<TMP_Text>(management, "statsLabel").text.Contains("Support radius") && !Field<TMP_Text>(management, "statsLabel").text.Contains("Damage"), "War Banner selection displays support radius/bonus instead of zero-damage combat stats");
        selection.Select(archer); foreach (var x in Wait(.25f)) yield return x;
        Check(Mathf.Approximately(archer.GetComponent<TowerAttack>().AttackSpeedMultiplier, 1.2f) && Field<TMP_Text>(management, "statsLabel").text.Contains("20% support"), "Selected offensive tower displays the actual strongest banner attack-speed bonus");
        foreach (var x in Click(Button(management, "upgradeButton"))) yield return x;
        Check(archer.Level == 2 && gold.CurrentGold == 15 && Find<TowerRangeIndicators>() != null && GameObject.Find("SelectedRange").GetComponent<RangeIndicator>().DisplayedRadius == archer.AttackRange, "Actual Upgrade button spends75, updates level and preserves effective range indicator");
        foreach (var x in Click(Button(management, "sellButton"))) yield return x;
        Check(gold.CurrentGold == 137 && selection.SelectedTower == null && archer == null, "Actual Sell button refunds exactly122 and clears selection");
        Check(!Button(choices[5], "button").interactable && Field<TMP_Text>(choices[5], "state").text == "NEED MORE GOLD", "Gold events update unaffordable Storm state without changing ownership");
        Resolution(2560, 1440); foreach (var x in Frames(6)) yield return x; Layout("Construction2560x1440"); foreach (var x in Capture("Construction-Owned-2560x1440")) yield return x;
        game.SetDoubleSpeed(); game.Pause(); var menus = Find<ExpeditionMenuUI>(); foreach (var x in Wait(.25f)) yield return x;
        Check(Time.timeScale == 0 && game.SelectedSpeed == 2 && !Find<CameraController>().enabled && !banner.TryUpgrade() && !banner.TrySell(), "Pause retains selected2x, freezes camera and blocks tower mutations");
        Mouse(new Vector2(Camera.main.pixelWidth * .2f, Camera.main.pixelHeight * .3f)); foreach (var x in Frames()) yield return x; Check(UIInputGuard.IsPointerOverUI(), "Full-screen modal shields gameplay raycasts");
        foreach (var x in Capture("Pause-2560x1440")) yield return x; foreach (var x in Click(Button(menus, "settingsButton"))) yield return x; var settings = Find<AudioSettingsUI>(); foreach (var x in Until(() => settings != null && settings.IsReady, "paused settings")) yield return x;
        Check(Time.timeScale == 0 && Mathf.Approximately(Field<Slider>(settings, "master").value, .37f), "Settings remains responsive at zero time scale and initializes persisted volume"); foreach (var x in Capture("Pause-Settings-2560x1440")) yield return x;
        foreach (var x in Click(Button(settings, "closeButton"))) yield return x; foreach (var x in Click(Button(menus, "resumeButton"))) yield return x; foreach (var x in Wait(.25f)) yield return x;
        Check(!game.IsPaused && Time.timeScale == 2 && Find<CameraController>().enabled, "Resume from settings/pause restores selected2x and camera");
        game.Pause(); foreach (var x in Click(Button(menus, "pauseRestartButton"))) yield return x; Check(menus.IsConfirming, "Active Restart requires confirmation"); foreach (var x in Click(Button(menus, "cancelButton"))) yield return x;
        Check(Find<GameManager>() == game && banner != null, "Cancel Restart preserves current objects"); foreach (var x in Click(Button(menus, "pauseRestartButton"))) yield return x;
        var old = game; var meshes = OwnedMeshes(); var audio = AudioManager.Instance;
        foreach (var x in Click(Button(menus, "confirmButton"))) yield return x; foreach (var x in Until(() => old == null && Find<GameManager>() != null, "active scene restart")) yield return x;
        Check(SceneManager.GetActiveScene().buildIndex == 1 && Find<GameManager>().SelectedSpeed == 1 && Time.timeScale == 1 && Find<GoldManager>().CurrentGold == 350 && Find<CastleHealth>().CurrentHealth == 20 && Find<WaveManager>().BuildTimeRemaining > 18, "Confirmed restart reloads GameScene1, resets gold/castle/build countdown and1x rather than loading MainMenu0");
        Check(banner == null && meshes.All(m => m == null) && AudioManager.Instance == audio && Snapshot().crystals == 0 && Snapshot().unlockedTowerIds.Count == 6, "Restart clears scene-owned towers/map meshes while preserving progression and the persistent audio service"); Services("Active restart");
        var firstWin = Victory(true); while (firstWin.MoveNext()) yield return firstWin.Current;
        menus = Find<ExpeditionMenuUI>(); old = Find<GameManager>(); foreach (var x in Click(Button(menus, "resultRestartButton"))) yield return x; foreach (var x in Until(() => old == null && Find<GameManager>() != null, "victory restart")) yield return x;
        Check(Snapshot().crystals == 135 && Snapshot().victories == 1 && !Find<ExpeditionRewardManager>().HasCalculatedReward, "Victory Restart preserves saved reward once and begins a new unsettled expedition");
        var secondWin = Victory(false); while (secondWin.MoveNext()) yield return secondWin.Current;
        menus = Find<ExpeditionMenuUI>(); foreach (var x in Click(Button(menus, "resultMainMenuButton"))) yield return x; foreach (var x in Until(() => Find<MainMenuUI>() != null, "victory main menu")) yield return x;
        Check(Snapshot().crystals == 270 && Field<TMP_Text>(Find<MainMenuUI>(), "wallet").text.Contains("270"), "Victory Return to Main Menu shows the same successfully persisted wallet"); Services("Victory main menu");
        foreach (var x in Click(Button(Find<MainMenuUI>(), "startButton"))) yield return x; foreach (var x in Until(() => Find<GameManager>() != null, "defeat expedition")) yield return x;
        var loss = Defeat(); while (loss.MoveNext()) yield return loss.Current;
        menus = Find<ExpeditionMenuUI>(); old = Find<GameManager>(); foreach (var x in Click(Button(menus, "resultRestartButton"))) yield return x; foreach (var x in Until(() => old == null && Find<GameManager>() != null, "defeat restart")) yield return x;
        Check(Snapshot().crystals == 270 && Snapshot().defeats == 1 && Find<GameManager>().CurrentState == GameState.Playing, "Defeat Restart resets gameplay without granting crystals or recording another result");
        loss = Defeat(); while (loss.MoveNext()) yield return loss.Current; menus = Find<ExpeditionMenuUI>(); foreach (var x in Click(Button(menus, "resultMainMenuButton"))) yield return x; foreach (var x in Until(() => Find<MainMenuUI>() != null, "defeat main menu")) yield return x;
        Check(Snapshot().crystals == 270 && Snapshot().expeditionsCompleted == 4 && Snapshot().victories == 2 && Snapshot().defeats == 2 && Snapshot().lifetimeKills == 24, "Defeat Return to Main Menu preserves accurate final lifetime totals and zero defeat rewards");
        foreach (var x in Click(Button(Find<MainMenuUI>(), "statisticsButton"))) yield return x; Check(Field<TMP_Text[]>(Find<LifetimeStatisticsUI>(), "values")[3].text == "50%", "Lifetime panel displays actual50% win rate after two victories/two defeats");
        SessionState.SetInt("M2425.ExpectedCrystals", Snapshot().crystals); Services("Completed transitions");
    }
    static Vector3 Site(TowerData data, Vector3? near = null)
    {
        var placement = Find<TowerPlacement>(); placement.BeginPlacement(data); typeof(GroundPointer).GetProperty("GroundNormal").SetValue(Find<GroundPointer>(), Vector3.up); Physics.SyncTransforms();
        if (near.HasValue)
            for (float radius = 2.75f; radius <= 4.5f; radius += .5f) for (int i = 0; i < 24; i++)
            { float a = i * Mathf.PI / 12; var p = near.Value + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius; if (Visible(p) && (bool)Call(placement, "IsPlacementValid", p)) return p; }
        else
            for (float z = -14; z <= 14; z += 2) for (float x = -14; x <= 14; x += 2)
            { var p = new Vector3(x, 0, z); if (Visible(p) && (bool)Call(placement, "IsPlacementValid", p)) return p; }
        throw new Exception("No visible valid site for " + data.TowerName);
    }
    static bool Visible(Vector3 point)
    { var p = Camera.main.WorldToScreenPoint(point); return p.x > Camera.main.pixelWidth * .25f && p.x < Camera.main.pixelWidth * .68f && p.y > Camera.main.pixelHeight * .25f && p.y < Camera.main.pixelHeight * .67f; }
    static Mesh[] OwnedMeshes()
    { var map = Find<ExpeditionMapGenerator>(); return Field<System.Collections.Generic.List<Mesh>>(map, "ownedMeshes").Concat(new[] { Field<Mesh>(map, "roadMesh") }).ToArray(); }
    static IEnumerator Abandon()
    {
        var game = Find<GameManager>(); game.Pause(); foreach (var x in Wait(.22f)) yield return x; var menus = Find<ExpeditionMenuUI>();
        foreach (var x in Click(Button(menus, "pauseMainMenuButton"))) yield return x; Check(menus.IsConfirming, "Abandonment confirmation is presented"); foreach (var x in Click(Button(menus, "confirmButton"))) yield return x;
        foreach (var x in Until(() => Find<MainMenuUI>() != null, "return to camp")) yield return x;
    }
    static void Escape(EnemyMovement enemy)
    { var path = Find<WaypointPath>(); enemy.enabled = true; enemy.transform.position = Vector3.MoveTowards(path.GetWaypoint(path.Count - 1), path.GetWaypoint(path.Count - 2), .005f); Field(enemy, "waypointIndex", path.Count - 1); Field(enemy, "distanceTravelled", path.TotalLength - .005f); }
    static IEnumerator Victory(bool failFirstSave)
    {
        var game = Find<GameManager>(); var wave = Find<WaveManager>(); var spawner = Find<EnemySpawner>(); var rewards = Find<ExpeditionRewardManager>(); var menus = Find<ExpeditionMenuUI>();
        // Exercise both subscriber orders; all conditions below are real wave/castle/spawner transitions.
        if (failFirstSave) { rewards.enabled = false; rewards.enabled = true; } else { menus.enabled = false; menus.enabled = true; }
        var data = Object.Instantiate(Field<ExpeditionWaveData>(wave, "waveData")); temporary.Add(data); Field(data, "waves", new[] { new WaveDefinition(15, .12f, 7) }); Field(wave, "waveData", data); Field(wave, "buildPhaseDuration", 1000f);
        Check(wave.StartNextWave(), "Victory fixture starts actual short wave"); foreach (var x in Until(() => wave.CurrentState == WaveState.Clearing, "all15 scheduled enemies")) yield return x;
        var enemies = Object.FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None); foreach (var e in enemies) e.enabled = false;
        foreach (var e in enemies.Take(3)) Escape(e); foreach (var x in Until(() => spawner.TotalEscaped == 3, "three real regular escapes")) yield return x;
        Check(Find<CastleHealth>().CurrentHealth == 17 && game.CurrentState == GameState.Playing, "Three actual escapes leave17HP without ending expedition");
        string directory = Path.GetDirectoryName(ProgressionSaveSystem.SavePath);
        if (failFirstSave) { SetDirectory(Path.Combine(Root, "not-a-directory")); expectedSaveError = true; }
        foreach (var h in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) h.TakeDamage(1000000);
        foreach (var x in Until(() => game.CurrentState == GameState.Victory, "authoritative victory")) yield return x; expectedSaveError = false; foreach (var x in Wait(.25f)) yield return x;
        Check(rewards.HasCalculatedReward && rewards.EarnedCrystals == 135 && rewards.Breakdown.Base == 100 && rewards.Breakdown.Castle == 34 && rewards.Breakdown.Kills == 1 && Find<ExpeditionStatistics>().TotalKills == 12 && Find<GoldManager>().CurrentGold == 477, "Real Victory includes final gold and authoritative100+34+1 crystal breakdown from12 kills/17HP");
        if (failFirstSave)
        {
            Check(!rewards.HasSavedResult && rewards.SaveError != null && Snapshot().crystals == 0 && Field<TMP_Text>(menus, "settlementStatus").text.Contains("SAVE FAILED"), "Failed settlement displays unsaved status and does not announce credited crystals");
            foreach (var x in Key(UnityEngine.InputSystem.Key.R)) yield return x; Check(menus.IsConfirming && game != null, "R cannot silently discard a failed reward settlement"); foreach (var x in Click(Button(menus, "cancelButton"))) yield return x;
            foreach (var x in Click(Button(menus, "resultMainMenuButton"))) yield return x; Check(menus.IsConfirming && Field<TMP_Text>(menus, "confirmationHeading").text.Contains("UNSAVED"), "Leaving a failed result requires an explicit loss warning"); foreach (var x in Click(Button(menus, "cancelButton"))) yield return x;
            SetDirectory(directory); foreach (var x in Click(Button(menus, "retrySaveButton"))) yield return x;
            Check(rewards.HasSavedResult && Snapshot().crystals == 135 && Disk().crystals == 135, "Retry Save persists exactly135 crystals after write access is restored");
        }
        var snapshot = Snapshot(); rewards.TrySaveResult(); rewards.TrySaveResult();
        Check(Snapshot().crystals == snapshot.crystals && Snapshot().expeditionsCompleted == snapshot.expeditionsCompleted && rewards.HasSavedResult, "Repeated settlement retries cannot duplicate crystals or lifetime counters");
        Check(menus.IsShowingResults && Field<TMP_Text>(menus, "earnedCrystals").text.Contains("135") && Field<TMP_Text>(menus, "crystalWallet").text.Contains(Snapshot().crystals.ToString()) && Field<TMP_Text>(menus, "settlementStatus").text.StartsWith("SAVED"), "Results show final persisted wallet and reward despite either subscriber order");
        Layout("Victory results"); if (failFirstSave) foreach (var x in Capture("Victory-Rewards-2560x1440")) yield return x;
    }
    static IEnumerator Defeat()
    {
        var game = Find<GameManager>(); int wallet = Snapshot().crystals; Find<WaveManager>().StartNextWave();
        var definition = AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset").GetBoss(20); var titan = Find<EnemySpawner>().SpawnBoss(definition, EnemyDifficulty.Calculate(definition.EnemyData, 20), null); Escape(titan);
        foreach (var x in Until(() => game.CurrentState == GameState.Defeat, "fatal Titan escape")) yield return x; foreach (var x in Wait(.25f)) yield return x;
        var rewards = Find<ExpeditionRewardManager>(); var stats = Find<ExpeditionStatistics>(); var menus = Find<ExpeditionMenuUI>();
        Check(rewards.HasSavedResult && rewards.EarnedCrystals == 0 && Snapshot().crystals == wallet && stats.TotalEscaped == 1 && stats.BossesEscaped == 1 && stats.CastleHealthRemaining == 0, "Fatal Titan escape records final enemy/boss statistics and saved defeat with zero crystals");
        Check(menus.IsShowingResults && Field<TMP_Text>(menus, "earnedCrystals").text == "0 CRYSTALS" && Field<TMP_Text>(menus, "crystalWallet").text.Contains(wallet.ToString()), "Defeat UI agrees with the successfully saved unchanged wallet");
        Layout("Defeat results"); foreach (var x in Capture("Defeat-2560x1440")) yield return x;
    }
}
