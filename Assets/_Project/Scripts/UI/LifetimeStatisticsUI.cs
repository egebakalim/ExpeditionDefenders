using TMPro;
using UnityEngine;

public sealed class LifetimeStatisticsUI : MonoBehaviour
{
    [SerializeField] private TMP_Text[] values;
    [SerializeField] private TMP_Text status;
    private void OnEnable() { ProgressionSaveSystem.Changed += Refresh; Refresh(); }
    private void OnDisable() { ProgressionSaveSystem.Changed -= Refresh; }
    private void Refresh()
    {
        if (!ProgressionSaveSystem.TryGetSnapshot(out var save, out string error))
        { foreach (var value in values) value.text = "--"; status.text = "Progression unavailable. " + error; return; }
        values[0].text = save.expeditionsCompleted.ToString(); values[1].text = save.victories.ToString(); values[2].text = save.defeats.ToString();
        values[3].text = (save.expeditionsCompleted == 0 ? 0 : 100f * save.victories / save.expeditionsCompleted).ToString("0.#") + "%";
        values[4].text = save.lifetimeKills.ToString(); values[5].text = save.unlockedTowerIds.Count + " / " + TowerPresentation.Ids.Length; values[6].text = save.crystals.ToString();
        status.text = "Finished expeditions only. Leaving an active expedition does not record a defeat.";
    }
}
