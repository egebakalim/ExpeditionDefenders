using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class TowerSummoningUI : MonoBehaviour
{
    [SerializeField] private TowerData[] unlockableTowers;
    [SerializeField] private Button summonButton, continueButton;
    [SerializeField] private TMP_Text wallet, progress, status, pullLabel;
    [SerializeField] private TMP_Text[] odds;
    [SerializeField] private GameObject revealRoot;
    [SerializeField] private CanvasGroup revealFade;
    [SerializeField] private TowerSigilGraphic revealIcon;
    [SerializeField] private TMP_Text revealHeading, revealName, revealMechanic;
    private bool busy, revealed;
    private float elapsed;
    private TowerData result;
    public event System.Action SummonCommitted, UnlockRevealed, SummonFailed;
    public bool IsRevealing => busy;
    public string LastUnlockedTowerId { get; private set; }
    private void OnEnable()
    {
        summonButton.onClick.AddListener(Summon); continueButton.onClick.AddListener(Continue);
        ProgressionSaveSystem.Changed += Refresh;
        if (!busy) revealRoot.SetActive(false);
        Refresh();
    }
    private void OnDisable()
    {
        summonButton.onClick.RemoveListener(Summon); continueButton.onClick.RemoveListener(Continue);
        ProgressionSaveSystem.Changed -= Refresh;
    }
    private void Refresh()
    {
        if (!ProgressionSaveSystem.TryGetSnapshot(out var save, out string error))
        { wallet.text = "CRYSTALS  --"; progress.text = "COLLECTION UNAVAILABLE"; summonButton.interactable = false; status.text = "Progression unavailable. " + error; foreach (var label in odds) label.text = "UNAVAILABLE"; return; }
        int remaining = 0; foreach (var tower in unlockableTowers) if (!save.unlockedTowerIds.Contains(tower.TowerId)) remaining++;
        wallet.text = "CRYSTALS  " + save.crystals; progress.text = $"{6 - remaining} / 6 DEFENDERS OWNED\n{remaining} REMAINING TO SUMMON";
        for (int i = 0; i < unlockableTowers.Length; i++)
            odds[i].text = save.unlockedTowerIds.Contains(unlockableTowers[i].TowerId) ? "OWNED" : $"{100f / remaining:0.#}% CHANCE";
        summonButton.interactable = !busy && remaining > 0 && save.crystals >= ProgressionSaveSystem.GachaCost;
        pullLabel.text = remaining == 0 ? "COLLECTION COMPLETE" : $"SUMMON  /  {ProgressionSaveSystem.GachaCost} CRYSTALS";
        status.text = busy ? "Your new defender is being revealed..." : remaining == 0 ? "All six defenders are yours. Your collection is complete." : save.crystals < ProgressionSaveSystem.GachaCost ? $"Need {ProgressionSaveSystem.GachaCost - save.crystals} more crystals. Win expeditions to earn them." : "Every successful summon unlocks a new defender. No duplicates. Equal chances among remaining towers.";
    }
    private void Summon()
    {
        if (busy || !summonButton.interactable) return;
        busy = true; summonButton.interactable = false;
        // This synchronous transaction returns an ID only after the debit + ownership are persisted.
        if (!ProgressionSaveSystem.TryPullTower(out string id, out string error))
        { busy = false; Refresh(); status.text = "Summon not saved. " + error; SummonFailed?.Invoke(); return; }
        SummonCommitted?.Invoke();
        result = System.Array.Find(unlockableTowers, t => t.TowerId == id); LastUnlockedTowerId = id;
        elapsed = 0; revealed = false; revealFade.alpha = 0; revealRoot.SetActive(true); revealRoot.transform.SetAsLastSibling();
        revealIcon.SetTower("crystal"); revealHeading.text = "THE CRYSTAL AWAKENS"; revealName.text = "A new defender answers your call"; revealMechanic.text = "Unlock successfully saved"; continueButton.interactable = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
    private void Update()
    {
        if (!busy || !revealRoot.activeSelf) return;
        elapsed += Time.unscaledDeltaTime; revealFade.alpha = Mathf.Min(1, elapsed / .18f);
        if (!revealed && elapsed >= .7f)
        { revealed = true; UnlockRevealed?.Invoke(); revealIcon.SetTower(LastUnlockedTowerId); revealHeading.text = "DEFENDER UNLOCKED"; revealName.text = result != null ? result.TowerName : LastUnlockedTowerId; revealMechanic.text = result != null ? TowerPresentation.Mechanic(result) : "Permanently added to your collection."; }
        float scale = elapsed < .7f ? 1 + .04f * Mathf.Sin(elapsed * 16) : Mathf.Lerp(1.14f, 1, Mathf.Clamp01((elapsed - .7f) / .45f)); revealIcon.rectTransform.localScale = Vector3.one * scale;
        if (elapsed >= 1.25f && !continueButton.interactable)
        { continueButton.interactable = true; if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(continueButton.gameObject); }
    }
    private void Continue()
    {
        if (!busy || !continueButton.interactable) return;
        busy = false; revealRoot.SetActive(false); Refresh();
        if (summonButton.interactable && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(summonButton.gameObject);
    }
}
