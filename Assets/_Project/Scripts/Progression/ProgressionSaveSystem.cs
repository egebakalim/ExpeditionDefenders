using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Main-thread service. All callers share one loaded snapshot per play session.
public static class ProgressionSaveSystem
{
    private static ProgressionSaveData current;
    private static bool loadedFromBackup;
    private static bool transactionInProgress;
    public static event Action Changed;
    public static string RecoveryNotice { get; private set; }

    public const int GachaCost = 100;
    private static readonly string[] unlockableTowerIds = { "arcane", "war_banner", "storm" };
    private static readonly System.Random gachaRandom = new System.Random();

    public static bool IsKnownTowerId(string towerId)
    {
        return towerId == "archer" || towerId == "cannon" || towerId == "frost" ||
               Array.IndexOf(unlockableTowerIds, towerId) >= 0;
    }

    private static string SaveDirectory
    {
        get
        {
#if UNITY_EDITOR
            // Opt-in integration fixtures never read or write the developer's real progression.
            string isolated = UnityEditor.SessionState.GetString("ExpeditionDefenders.IsolatedSaveDirectory", "");
            if (!string.IsNullOrEmpty(isolated)) return isolated;
#endif
            return Application.persistentDataPath;
        }
    }
    public static string SavePath => Path.Combine(SaveDirectory,
        Application.isEditor ? "progression.editor.json" : "progression.json");
    public static string BackupPath => SavePath + ".bak";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        current = null;
        loadedFromBackup = false;
        transactionInProgress = false;
        RecoveryNotice = null;
        Changed = null;
    }

    // Return a detached copy, so callers cannot mutate the authoritative wallet.
    public static bool TryGetSnapshot(out ProgressionSaveData snapshot, out string error)
    {
        snapshot = null;
        if (!TryLoad(out error)) return false;
        snapshot = current.Copy();
        return true;
    }

    public static bool TryIsTowerUnlocked(string towerId, out bool unlocked, out string error)
    {
        unlocked = false;
        if (!IsKnownTowerId(towerId))
        {
            error = "Missing or unknown tower ID: " + (towerId ?? "<null>");
            return false;
        }
        if (!TryLoad(out error)) return false;
        unlocked = current.unlockedTowerIds.Contains(towerId);
        return true;
    }

    // One transaction: debit crystals and grant ownership together.
    // The selected ID is returned only after the save succeeds.
    public static bool TryPullTower(out string unlockedTowerId, out string error)
    {
        unlockedTowerId = null;
        if (transactionInProgress) { error = "A progression transaction is already in progress."; return false; }
        transactionInProgress = true;
        try { return PullTower(out unlockedTowerId, out error); }
        finally { transactionInProgress = false; }
    }

    private static bool PullTower(out string unlockedTowerId, out string error)
    {
        unlockedTowerId = null;
        if (!TryLoad(out error)) return false;

        var remaining = new List<string>(unlockableTowerIds.Length);
        foreach (string id in unlockableTowerIds)
            if (!current.unlockedTowerIds.Contains(id)) remaining.Add(id);

        if (remaining.Count == 0)
        {
            error = "All towers are already unlocked.";
            return false;
        }
        if (current.crystals < GachaCost)
        {
            error = $"Not enough crystals. Need {GachaCost}; have {current.crystals}.";
            return false;
        }

        string selected = remaining[gachaRandom.Next(remaining.Count)];
        ProgressionSaveData candidate = current.Copy();
        candidate.crystals -= GachaCost;
        candidate.unlockedTowerIds.Add(selected);

        if (!TryWrite(candidate, out error)) return false;
        current = candidate;
        unlockedTowerId = selected;
        Changed?.Invoke();
        return true;
    }

    public static bool TryRecordExpedition(string expeditionId, bool victory,
        int reward, int kills, out string error)
    {
        if (transactionInProgress) { error = "A progression transaction is already in progress."; return false; }
        transactionInProgress = true;
        try { return RecordExpedition(expeditionId, victory, reward, kills, out error); }
        finally { transactionInProgress = false; }
    }

    private static bool RecordExpedition(string expeditionId, bool victory,
        int reward, int kills, out string error)
    {
        error = null;
        if (!Guid.TryParseExact(expeditionId, "N", out Guid parsedId) ||
            reward < 0 || kills < 0 || (!victory && reward != 0))
        {
            error = "Invalid expedition result.";
            return false;
        }
        expeditionId = parsedId.ToString("N");
        if (!TryLoad(out error)) return false;

        // The scene reward manager can only settle its own run once.
        // This persisted key makes retrying the latest settlement idempotent.
        if (current.lastSettledExpeditionId == expeditionId) return true;

        ProgressionSaveData candidate = current.Copy();
        try
        {
            checked
            {
                candidate.crystals += reward;
                candidate.expeditionsCompleted++;
                if (victory) candidate.victories++;
                else candidate.defeats++;
                candidate.lifetimeKills += kills;
            }
        }
        catch (OverflowException)
        {
            error = "Progression counter overflow. No changes saved.";
            return false;
        }
        candidate.lastSettledExpeditionId = expeditionId;

        if (!TryWrite(candidate, out error)) return false;
        current = candidate;
        Changed?.Invoke();
        return true;
    }

    private static bool TryLoad(out string error)
    {
        error = null;
        if (current != null) return true;

        bool hasPrimary = File.Exists(SavePath);
        bool hasBackup = File.Exists(BackupPath);
        if (!hasPrimary && !hasBackup)
        {
            var fresh = ProgressionSaveData.CreateDefault();
            if (!TryWrite(fresh, out error)) return false;
            current = fresh;
            return true;
        }

        string primaryError = "Primary save missing.";
        string backupError = "Backup missing.";
        if (hasPrimary && TryRead(SavePath, out var primary, out primaryError))
        {
            current = primary;
            loadedFromBackup = false;
            return true;
        }

        // A valid backup can recover a damaged/missing primary. Keep it intact
        // when replacing the bad primary on the next successful transaction.
        if (hasBackup && TryRead(BackupPath, out var backup, out backupError))
        {
            current = backup;
            loadedFromBackup = true;
            RecoveryNotice = "Progression recovered from backup. The latest transaction may have been lost. Existing files were preserved.";
            Debug.LogWarning("Progression recovered from backup. " +
                "The latest transaction may have been lost. " + primaryError);
            return true;
        }

        error = "No valid progression save. Existing files were preserved. " +
            primaryError + " " + backupError;
        return false;
    }

    private static bool TryRead(string path, out ProgressionSaveData data, out string error)
    {
        data = null;
        error = null;
        try
        {
            string json = File.ReadAllText(path);
            data = JsonUtility.FromJson<ProgressionSaveData>(json);
            if (!IsValid(data))
            {
                data = null;
                error = "Invalid or unsupported save format: " + path;
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            data = null;
            error = "Could not read " + path + ": " + ex.Message;
            return false;
        }
    }

    private static bool IsValid(ProgressionSaveData data)
    {
        if (data == null || data.schemaVersion != 1 || data.crystals < 0 ||
            data.expeditionsCompleted < 0 || data.victories < 0 || data.defeats < 0 ||
            data.lifetimeKills < 0 || data.unlockedTowerIds == null ||
            (long)data.victories + data.defeats != data.expeditionsCompleted)
            return false;

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in data.unlockedTowerIds)
            if (string.IsNullOrWhiteSpace(id) || !IsKnownTowerId(id) || !ids.Add(id)) return false;
        if (!ids.Contains("archer") || !ids.Contains("cannon") || !ids.Contains("frost"))
            return false;

        return data.expeditionsCompleted == 0
            ? string.IsNullOrEmpty(data.lastSettledExpeditionId)
            : Guid.TryParseExact(data.lastSettledExpeditionId, "N", out _);
    }

    private static bool TryWrite(ProgressionSaveData candidate, out string error)
    {
        error = null;
        if (!IsValid(candidate))
        {
            error = "Refused to write invalid progression.";
            return false;
        }
        string temporaryPath = SavePath + ".tmp";
        try
        {
            Directory.CreateDirectory(SaveDirectory);
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(candidate, true));
            using (var stream = new FileStream(temporaryPath, FileMode.Create,
                FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }

            if (File.Exists(SavePath))
            {
                // Do not overwrite the good backup with a damaged primary.
                if (loadedFromBackup)
                    File.Replace(temporaryPath, SavePath, null);
                else
                    File.Replace(temporaryPath, SavePath, BackupPath);
            }
            else
            {
                File.Move(temporaryPath, SavePath);
            }
            loadedFromBackup = false;
            return true;
        }
        catch (Exception ex)
        {
            error = "Could not save progression: " + ex.Message;
            return false;
        }
        finally
        {
            try { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
            catch (Exception) { /* Best-effort cleanup; never mask the result. */ }
        }
    }
}
