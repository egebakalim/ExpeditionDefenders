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
    static IEnumerator PersistenceAndFailureCases()
    {
        var persisted = Snapshot();
        Check(persisted.crystals == SessionState.GetInt("M2425.ExpectedCrystals", -1) && persisted.unlockedTowerIds.Count == 6 && persisted.expeditionsCompleted == 4 && persisted.lifetimeKills == 24, "A fresh Play Mode session cold-loads the saved wallet, ownership and lifetime totals from disk");
        Check(Mathf.Approximately(AudioManager.Instance.MasterVolume, .37f) && Mathf.Approximately(AudioManager.Instance.UIVolume, .64f), "Volume preferences survive another cold service initialization");
        string settledDirectory = Path.GetDirectoryName(ProgressionSaveSystem.SavePath);
        // Explicitly discarding an unsaved defeat is a player decision, never a silent navigation side effect.
        foreach (var x in Click(Button(Find<MainMenuUI>(), "startButton"))) yield return x; foreach (var x in Until(() => Find<GameManager>() != null, "unsaved discard fixture")) yield return x;
        var game = Find<GameManager>(); int priorCompleted = Snapshot().expeditionsCompleted;
        SetDirectory(Path.Combine(Root, "not-a-directory")); expectedSaveError = true;
        var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset").GetBoss(20); var titan = Find<EnemySpawner>().SpawnBoss(definition, EnemyDifficulty.Calculate(definition.EnemyData, 20), null); Escape(titan);
        foreach (var x in Until(() => game.CurrentState == GameState.Defeat, "unsaved defeat")) yield return x; expectedSaveError = false; foreach (var x in Wait(.25f)) yield return x;
        var menus = Find<ExpeditionMenuUI>(); Check(!Find<ExpeditionRewardManager>().HasSavedResult && Snapshot().expeditionsCompleted == priorCompleted, "Failed defeat settlement does not mutate lifetime counters");
        foreach (var x in Click(Button(menus, "resultMainMenuButton"))) yield return x; Check(menus.IsConfirming && Field<TMP_Text>(menus, "confirmLabel").text == "LEAVE WITHOUT SAVING", "Unsaved navigation offers an explicit discard decision");
        foreach (var x in Click(Button(menus, "confirmButton"))) yield return x; foreach (var x in Until(() => Find<MainMenuUI>() != null, "explicit unsaved discard")) yield return x; SetDirectory(settledDirectory);
        Check(game == null && Snapshot().expeditionsCompleted == priorCompleted && Snapshot().crystals == persisted.crystals && Disk().expeditionsCompleted == priorCompleted, "Explicit discard returns safely to menu without falsely crediting or recording the lost result"); Services("Explicit discard");
        // Isolated primary/backup fixtures; no production file is touched.
        var valid = ProgressionSaveData.CreateDefault(); valid.crystals = 500; valid.unlockedTowerIds.Add("arcane");
        var older = ProgressionSaveData.CreateDefault(); older.crystals = 100;
        Case("valid-primary", valid, older); string primaryBytes = File.ReadAllText(ProgressionSaveSystem.SavePath); string backupBytes = File.ReadAllText(ProgressionSaveSystem.BackupPath);
        Check(Snapshot().crystals == 500 && Snapshot().unlockedTowerIds.Contains("arcane") && File.ReadAllText(ProgressionSaveSystem.SavePath) == primaryBytes && File.ReadAllText(ProgressionSaveSystem.BackupPath) == backupBytes, "A valid primary takes precedence over an older backup without rewriting either");
        Case("backup-recovery", valid, valid); File.WriteAllText(ProgressionSaveSystem.SavePath, "{broken-json"); ColdCache(); backupBytes = File.ReadAllText(ProgressionSaveSystem.BackupPath);
        Check(Snapshot().crystals == 500 && ProgressionSaveSystem.RecoveryNotice != null && File.ReadAllText(ProgressionSaveSystem.SavePath) == "{broken-json", "Backup recovery preserves damaged primary and exposes a player-facing recovery notice");
        Check(ProgressionSaveSystem.TryPullTower(out string recoveredId, out _) && Snapshot().crystals == 400 && Snapshot().unlockedTowerIds.Contains(recoveredId) && File.ReadAllText(ProgressionSaveSystem.BackupPath) == backupBytes, "First transaction after recovery preserves the valid backup instead of overwriting it with damaged primary");
        ColdCache(); Check(Snapshot().crystals == 400 && Snapshot().unlockedTowerIds.Count == 5, "Recovered transaction persists across a cold disk reload");
        var baseData = ProgressionSaveData.CreateDefault(); baseData.crystals = 300; Case("idempotence", baseData);
        string id = Guid.NewGuid().ToString("N"); Check(ProgressionSaveSystem.TryRecordExpedition(id.ToUpperInvariant(), true, 135, 12, out _), "Settlement accepts and normalizes a valid expedition ID"); var once = Snapshot();
        Check(ProgressionSaveSystem.TryRecordExpedition(id, true, 135, 12, out _) && Snapshot().crystals == once.crystals && Snapshot().expeditionsCompleted == once.expeditionsCompleted && Snapshot().lifetimeKills == once.lifetimeKills, "Persisted expedition ID makes repeated settlement exactly-once");
        Check(ProgressionSaveSystem.TryPullTower(out _, out _) && ProgressionSaveSystem.TryRecordExpedition(id, true, 135, 12, out _) && Snapshot().crystals == once.crystals - 100 && Snapshot().expeditionsCompleted == 1, "A gacha transaction between settlement retries does not duplicate expedition credit");
        Check(!ProgressionSaveSystem.TryRecordExpedition(Guid.NewGuid().ToString("N"), false, 1, 0, out _) && !ProgressionSaveSystem.TryRecordExpedition("bad-id", true, 10, 0, out _), "Invalid settlement IDs and nonzero defeat rewards are rejected without mutation");
        Case("write-failure", baseData); var before = Snapshot(); string correctDirectory = Path.GetDirectoryName(ProgressionSaveSystem.SavePath); primaryBytes = File.ReadAllText(ProgressionSaveSystem.SavePath); SetDirectory(Path.Combine(Root, "not-a-directory"));
        bool bought = ProgressionSaveSystem.TryPullTower(out string failedId, out string error); Check(!bought && failedId == null && error != null && Snapshot().crystals == before.crystals && Snapshot().unlockedTowerIds.SequenceEqual(before.unlockedTowerIds), "Failed atomic gacha write returns no result and preserves in-memory currency/ownership");
        Check(!ProgressionSaveSystem.TryRecordExpedition(Guid.NewGuid().ToString("N"), true, 135, 12, out _) && Snapshot().expeditionsCompleted == 0 && Snapshot().crystals == 300, "Failed result write leaves every lifetime counter and wallet unchanged"); SetDirectory(correctDirectory); Check(File.ReadAllText(ProgressionSaveSystem.SavePath) == primaryBytes, "Both failed write paths preserve the original isolated primary bytes");
        var unsupported = ProgressionSaveData.CreateDefault(); unsupported.schemaVersion = 999; Case("unsupported", unsupported); primaryBytes = File.ReadAllText(ProgressionSaveSystem.SavePath);
        Check(!ProgressionSaveSystem.TryGetSnapshot(out _, out error) && error.Contains("unsupported") && File.ReadAllText(ProgressionSaveSystem.SavePath) == primaryBytes, "Unsupported schema is refused with an explicit error and original file preserved");
        SceneManager.LoadScene("MainMenu"); foreach (var x in Frames(6)) yield return x;
        var menu = Find<MainMenuUI>(); Check(!Button(menu, "startButton").interactable && Field<TMP_Text>(menu, "status").text.Contains("unavailable") && Button(menu, "retryButton").gameObject.activeSelf, "Invalid progression has a clear player-facing error and safe retry-load action");
        foreach (var x in Click(Button(menu, "summoningButton"))) yield return x; var summon = Find<TowerSummoningUI>(); Check(!Button(summon, "summonButton").interactable && Field<TMP_Text>(summon, "status").text.Contains("unavailable"), "Invalid save cannot summon or claim a false successful unlock");
        foreach (var x in Capture("Save-Unavailable-2560x1440")) yield return x;
        var unknown = ProgressionSaveData.CreateDefault(); unknown.unlockedTowerIds.Add("unsupported_tower"); Case("unknown-id", unknown); Check(!ProgressionSaveSystem.TryGetSnapshot(out _, out _), "Unknown permanent tower IDs are rejected as unsupported save data");
        var missingStarter = ProgressionSaveData.CreateDefault(); missingStarter.unlockedTowerIds.Remove("frost"); Case("missing-starter", missingStarter); Check(!ProgressionSaveSystem.TryGetSnapshot(out _, out _), "A save missing a mandatory starter tower is rejected");
        var negative = ProgressionSaveData.CreateDefault(); negative.crystals = -1; Case("negative", negative); Check(!ProgressionSaveSystem.TryGetSnapshot(out _, out _), "Negative crystal balances cannot be loaded");
        var mismatched = ProgressionSaveData.CreateDefault(); mismatched.victories = 1; Case("invalid-counters", mismatched); Check(!ProgressionSaveSystem.TryGetSnapshot(out _, out _), "Inconsistent finished-expedition counters cannot be loaded");
        SetDirectory(settledDirectory, true); SceneManager.LoadScene("MainMenu"); foreach (var x in Frames(6)) yield return x;
        Check(Snapshot().crystals == persisted.crystals && Snapshot().unlockedTowerIds.Count == 6 && Snapshot().expeditionsCompleted == 4, "Corrupt/failure fixtures never contaminate the completed integration save"); Services("Final main menu");
    }
    static void Case(string name, ProgressionSaveData primary, ProgressionSaveData backup = null)
    {
        string directory = Path.Combine(Root, name); Directory.CreateDirectory(directory); SetDirectory(directory, true);
        File.WriteAllText(ProgressionSaveSystem.SavePath, JsonUtility.ToJson(primary, true)); if (backup != null) File.WriteAllText(ProgressionSaveSystem.BackupPath, JsonUtility.ToJson(backup, true));
    }
}
