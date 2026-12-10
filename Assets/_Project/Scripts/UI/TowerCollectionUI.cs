using TMPro;
using UnityEngine;

public sealed class TowerCollectionUI : MonoBehaviour
{
    [SerializeField] private TowerCardUI[] cards;
    [SerializeField] private TMP_Text status;
    private void OnEnable() { ProgressionSaveSystem.Changed += Refresh; Refresh(); }
    private void OnDisable() { ProgressionSaveSystem.Changed -= Refresh; }
    private void Refresh()
    {
        bool valid = ProgressionSaveSystem.TryGetSnapshot(out var save, out string error);
        foreach (var card in cards) card.Refresh(valid ? save : null);
        status.text = valid ? "Locked towers can be inspected. Summon them before taking them into battle." : "Progression unavailable. " + error;
    }
}
