using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TowerConstructionUI : MonoBehaviour
{
    [SerializeField] private TowerChoiceUI[] choices;
    [SerializeField] private TowerSelectionInput input;
    [SerializeField] private TowerPlacement placement;
    [SerializeField] private GoldManager gold;
    [SerializeField] private GameManager game;
    [SerializeField] private TMP_Text status;
    private void OnEnable()
    {
        foreach (var choice in choices) choice.Chosen += Choose;
        gold.OnGoldChanged += GoldChanged; game.OnStateChanged += StateChanged; game.OnTimeControlChanged += Refresh;
        placement.PlacementStarted += Refresh; placement.PlacementEnded += Refresh; ProgressionSaveSystem.Changed += Refresh; Refresh();
    }
    private void Start() { Refresh(); }
    private void OnDisable()
    {
        foreach (var choice in choices) choice.Chosen -= Choose;
        gold.OnGoldChanged -= GoldChanged; game.OnStateChanged -= StateChanged; game.OnTimeControlChanged -= Refresh;
        placement.PlacementStarted -= Refresh; placement.PlacementEnded -= Refresh; ProgressionSaveSystem.Changed -= Refresh;
    }
    private void GoldChanged(int amount) { Refresh(); }
    private void StateChanged(GameState state) { Refresh(); }
    private void Choose(TowerData data) { input.SelectTower(data); }
    private void Refresh()
    {
        bool valid = ProgressionSaveSystem.TryGetSnapshot(out var save, out string error);
        bool running = game.CurrentState == GameState.Playing && !game.IsPaused;
        foreach (var choice in choices) choice.Refresh(valid ? save : null, gold.CurrentGold, running, placement.SelectedTower);
        status.text = !valid ? "PROGRESSION UNAVAILABLE  /  CONSTRUCTION LOCKED" : !running ? "CONSTRUCTION PAUSED" : placement.SelectedTower != null ? "PLACING " + placement.SelectedTower.TowerName.ToUpperInvariant() + "  /  ESC OR RIGHT-CLICK TO CANCEL" : "CHOOSE A DEFENDER  /  1–6 SELECT  /  B ARCHER";
    }
}
