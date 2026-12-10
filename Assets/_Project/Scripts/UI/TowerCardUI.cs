using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TowerCardUI : MonoBehaviour
{
    [SerializeField] private TowerData data;
    [SerializeField] private TMP_Text title, role, ownership, cost, stats, mechanic, level2, level3;
    [SerializeField] private Image ownershipMark;
    public TowerData Data => data;
    public void Refresh(ProgressionSaveData save)
    {
        bool owned = save != null && save.unlockedTowerIds.Contains(data.TowerId);
        title.text = data.TowerName; role.text = TowerPresentation.Role(data);
        cost.text = data.Cost + " GOLD"; stats.text = TowerPresentation.Stats(data, 1); mechanic.text = TowerPresentation.Mechanic(data);
        ownership.text = save == null ? "UNAVAILABLE" : owned ? "OWNED" : "LOCKED";
        ownership.color = ownershipMark.color = owned ? new Color(.65f, .82f, .57f) : new Color(.67f, .63f, .75f);
        level2.text = Upgrade(2); level3.text = Upgrade(3);
    }
    private string Upgrade(int level) => data.TryGetLevel(level, out var next)
        ? $"<color=#D7BD7D>LEVEL {level}  /  {next.Cost} GOLD</color>\n{TowerPresentation.Stats(data, level)}" : "";
}
