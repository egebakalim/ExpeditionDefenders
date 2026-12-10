using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TowerAttack))]
public class TowerInstance : MonoBehaviour
{
    private TowerAttack attack;
    private GoldManager goldManager;
    private GameManager gameManager;
    private bool transactionInProgress;

    public TowerData Data
    {
        get { if (attack == null) attack = GetComponent<TowerAttack>(); return attack != null ? attack.Data : null; }
    }
    public int Level { get; private set; } = 1;
    public int MaxLevel => Data != null ? Data.MaxLevel : 1;
    public int TotalGoldInvested { get; private set; }
    public int SellValue => (int)((long)TotalGoldInvested * 7 / 10);
    public bool IsConstructed { get; private set; }
    public bool IsSold { get; private set; }
    private TowerUpgradeDefinition CurrentUpgrade => Data != null && Data.TryGetLevel(Level, out var level) ? level : null;
    public float Damage => CurrentUpgrade?.Damage ?? (Data != null ? Data.Damage : 0);
    public float AttackRange => CurrentUpgrade?.AttackRange ?? (Data != null ? Data.AttackRange : 0);
    public float AttacksPerSecond => CurrentUpgrade?.AttacksPerSecond ?? (Data != null ? Data.AttacksPerSecond : 1);
    public float AttackCooldown => 1f / Mathf.Max(.1f, AttacksPerSecond);
    public TowerUpgradeDefinition NextUpgrade => Data != null && Data.TryGetLevel(Level + 1, out var level) ? level : null;
    public bool CanOperate => IsConstructed && !IsSold && isActiveAndEnabled && gameManager != null &&
        gameManager.isActiveAndEnabled && gameManager.CurrentState == GameState.Playing && Time.timeScale > 0;
    public bool CanSell => CanOperate && !transactionInProgress && goldManager != null && goldManager.CanAfford(0);
    public bool CanUpgrade => CanSell && NextUpgrade != null && goldManager.CanAfford(NextUpgrade.Cost) &&
        NextUpgrade.Cost <= int.MaxValue - TotalGoldInvested;

    public event Action<TowerInstance> StatisticsChanged;
    public event Action<TowerInstance> Upgraded;
    public event Action<TowerInstance> Sold;
    public event Action<TowerInstance> BecameUnavailable;

    private void Awake() { attack = GetComponent<TowerAttack>(); }

    // Only the construction transaction initializes ownership. Prefabs and demo instances are not paid towers.
    internal bool InitializePurchased(GoldManager gold, GameManager game, int amountPaid)
    {
        if (IsConstructed || IsSold || Data == null || gold == null || game == null || amountPaid < 0) return false;
        goldManager = gold;
        gameManager = game;
        TotalGoldInvested = amountPaid;
        IsConstructed = true;
        StatisticsChanged?.Invoke(this);
        return true;
    }

    public bool TryUpgrade()
    {
        if (!CanUpgrade) return false;
        var next = NextUpgrade;
        // GoldManager publishes synchronously. Lock before spending so callbacks cannot buy or sell twice.
        transactionInProgress = true;
        bool purchased = false;
        try
        {
            if (!goldManager.TrySpend(next.Cost)) return false;
            TotalGoldInvested += next.Cost;
            Level++;
            purchased = true;
        }
        finally { transactionInProgress = false; }
        if (purchased)
        {
            // TowerAttack keeps its existing remaining cooldown. New stats affect subsequent shots.
            StatisticsChanged?.Invoke(this);
            Upgraded?.Invoke(this);
        }
        return purchased;
    }

    public bool TrySell()
    {
        if (!CanSell) return false;
        transactionInProgress = true;
        IsSold = true;
        int refund = SellValue;
        attack.enabled = false;
        foreach (var component in GetComponents<MonoBehaviour>())
            if (component is ITowerAttackBehaviour) component.enabled = false;
        foreach (var collider in GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        Physics.SyncTransforms();
        BecameUnavailable?.Invoke(this);
        gameObject.SetActive(false);
        goldManager.AddGold(refund);
        Sold?.Invoke(this); // Confirmed refund; presentation must not infer a sale from OnDisable.
        Destroy(gameObject);
        return true;
    }

    private void OnDisable() { BecameUnavailable?.Invoke(this); }
    private void OnDestroy() { BecameUnavailable?.Invoke(this); }
}
