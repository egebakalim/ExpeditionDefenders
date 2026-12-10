using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TowerChoiceUI : MonoBehaviour
{
    [SerializeField] private TowerData data;
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text title, cost, state;
    [SerializeField] private Image selection;
    public TowerData Data => data;
    public event Action<TowerData> Chosen;
    private void OnEnable() { button.onClick.AddListener(Select); }
    private void OnDisable() { button.onClick.RemoveListener(Select); }
    private void Select() { if (button.interactable) Chosen?.Invoke(data); }
    public void Refresh(ProgressionSaveData save, int gold, bool running, TowerData selected)
    {
        bool owned = save != null && save.unlockedTowerIds.Contains(data.TowerId);
        title.text = data.TowerName.Replace(" Tower", ""); cost.text = data.Cost + " GOLD";
        button.interactable = owned && gold >= data.Cost && running;
        state.text = save == null ? "UNAVAILABLE" : !owned ? "LOCKED" : !running ? "PAUSED" : gold < data.Cost ? "NEED MORE GOLD" : selected == data ? "SELECTED" : TowerPresentation.Role(data);
        selection.enabled = selected == data && running;
        state.color = !owned ? new Color(.72f, .65f, .8f) : gold < data.Cost ? new Color(.84f, .62f, .49f) : new Color(.69f, .8f, .65f);
    }
}
