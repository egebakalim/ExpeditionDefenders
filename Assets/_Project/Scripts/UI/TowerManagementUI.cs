using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TowerManagementUI : MonoBehaviour
{
    [SerializeField] private GoldManager goldManager;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TowerSelection selection;
    [SerializeField] private TMP_Text goldLabel;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text statsLabel;
    [SerializeField] private TMP_Text nextLabel;
    [SerializeField] private TMP_Text upgradeLabel;
    [SerializeField] private TMP_Text sellLabel;
    [SerializeField] private TMP_Text hintLabel;
    [SerializeField] private GameObject details;
    [SerializeField] private Button upgradeButton;
    [SerializeField] private Button sellButton;
    private TowerInstance observedTower;
    private bool wasTimeRunning;

    private void OnEnable()
    {
        goldManager.OnGoldChanged += HandleGold;
        gameManager.OnStateChanged += HandleGameState;
        selection.SelectionChanged += HandleSelection;
        upgradeButton.onClick.AddListener(Upgrade);
        sellButton.onClick.AddListener(Sell);
        wasTimeRunning = Time.timeScale > 0;
        HandleSelection(selection.SelectedTower);
        HandleGold(goldManager.CurrentGold);
    }
    private void Start() { HandleGold(goldManager.CurrentGold); }
    private void OnDisable()
    {
        if (goldManager != null) goldManager.OnGoldChanged -= HandleGold;
        if (gameManager != null) gameManager.OnStateChanged -= HandleGameState;
        if (selection != null) selection.SelectionChanged -= HandleSelection;
        upgradeButton.onClick.RemoveListener(Upgrade);
        sellButton.onClick.RemoveListener(Sell);
        Detach();
    }
    private void Update()
    {
        // The existing game has no pause-state event. Observe this one flag, then refresh only on a transition.
        bool running = Time.timeScale > 0;
        if (running == wasTimeRunning) return;
        wasTimeRunning = running;
        Refresh();
    }
    private void Detach()
    {
        if (!ReferenceEquals(observedTower, null)) observedTower.StatisticsChanged -= HandleStats;
        observedTower = null;
    }
    private void HandleSelection(TowerInstance tower)
    {
        Detach(); observedTower = tower;
        if (tower != null) tower.StatisticsChanged += HandleStats;
        Refresh();
    }
    private void HandleStats(TowerInstance tower) { Refresh(); }
    private void HandleGold(int amount) { goldLabel.text = "GOLD  " + amount; Refresh(); }
    private void HandleGameState(GameState state) { Refresh(); }
    private void Upgrade() { if (observedTower != null) observedTower.TryUpgrade(); }
    private void Sell() { if (observedTower != null) observedTower.TrySell(); }

    private void Refresh()
    {
        bool hasTower = observedTower != null && !observedTower.IsSold;
        details.SetActive(hasTower);
        hintLabel.gameObject.SetActive(!hasTower);
        if (!hasTower)
        {
            titleLabel.text = "TOWER MANAGEMENT";
            hintLabel.text = gameManager.CurrentState == GameState.Defeat ? "Expedition ended.\nThe castle has fallen." :
                "Select a constructed tower\nto inspect, upgrade or sell it.\n\nBUILD  1 Archer · 2 Cannon · 3 Frost\nB  Archer shortcut\n\nU  Upgrade selected tower\nDelete  Sell selected tower\nEscape / right-click  Cancel";
            upgradeButton.interactable = false; sellButton.interactable = false;
            return;
        }
        var tower = observedTower;
        titleLabel.text = tower.Data.TowerName.ToUpperInvariant() + "  ·  LV " + tower.Level;
        statsLabel.text = $"Damage       {tower.Damage:0.##}\nRange          {tower.AttackRange:0.##}\nAttacks/sec  {tower.AttacksPerSecond:0.##}";
        var next = tower.NextUpgrade;
        nextLabel.text = next != null ? $"NEXT · LEVEL {tower.Level + 1}\nDamage   {tower.Damage:0.##} → {next.Damage:0.##}\nRange      {tower.AttackRange:0.##} → {next.AttackRange:0.##}\nRate         {tower.AttacksPerSecond:0.##} → {next.AttacksPerSecond:0.##} /sec" : "MAX LEVEL\nThis tower is fully upgraded.";
        upgradeLabel.text = next != null ? "UPGRADE · " + next.Cost + " GOLD  [U]" : "MAX LEVEL";
        sellLabel.text = "SELL · " + tower.SellValue + " GOLD";
        upgradeButton.interactable = tower.CanUpgrade;
        sellButton.interactable = tower.CanSell;
    }
}
