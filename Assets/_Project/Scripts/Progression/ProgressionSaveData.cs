using System;
using System.Collections.Generic;

[Serializable]
public sealed class ProgressionSaveData
{
    public int schemaVersion;
    public int crystals;
    public List<string> unlockedTowerIds;
    public int expeditionsCompleted;
    public int victories;
    public int defeats;
    public long lifetimeKills;
    public string lastSettledExpeditionId;

    public static ProgressionSaveData CreateDefault()
    {
        return new ProgressionSaveData
        {
            schemaVersion = 1,
            unlockedTowerIds = new List<string> { "archer", "cannon", "frost" },
            lastSettledExpeditionId = ""
        };
    }

    public ProgressionSaveData Copy()
    {
        return new ProgressionSaveData
        {
            schemaVersion = schemaVersion,
            crystals = crystals,
            unlockedTowerIds = new List<string>(unlockedTowerIds),
            expeditionsCompleted = expeditionsCompleted,
            victories = victories,
            defeats = defeats,
            lifetimeKills = lifetimeKills,
            lastSettledExpeditionId = lastSettledExpeditionId
        };
    }
}
