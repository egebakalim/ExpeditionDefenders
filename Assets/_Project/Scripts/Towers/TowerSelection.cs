using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Placement processes first in LateUpdate and marks frames consumed by construction/cancellation.
[DefaultExecutionOrder(200)]
public class TowerSelection : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private TowerPlacement placement;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private LayerMask towerMask;
    public TowerInstance SelectedTower { get; private set; }
    public event Action<TowerInstance> SelectionChanged;

    private void OnEnable()
    {
        placement.PlacementStarted += ClearSelection;
        gameManager.OnStateChanged += HandleStateChanged;
    }
    private void OnDisable()
    {
        if (placement != null) placement.PlacementStarted -= ClearSelection;
        if (gameManager != null) gameManager.OnStateChanged -= HandleStateChanged;
        ClearSelection();
    }
    private void HandleStateChanged(GameState state) { if (state != GameState.Playing) ClearSelection(); }

    private void LateUpdate()
    {
        var keyboard = Keyboard.current; var mouse = Mouse.current;
        if (placement.IsPlacing || placement.InputConsumedThisFrame) return;
        if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
            (mouse != null && mouse.rightButton.wasPressedThisFrame)) { ClearSelection(); return; }
        if (gameManager.CurrentState != GameState.Playing || Time.timeScale <= 0) return;
        if (SelectedTower != null)
        {
            if (keyboard != null && keyboard.deleteKey.wasPressedThisFrame) SelectedTower.TrySell();
            else if (keyboard != null && keyboard.uKey.wasPressedThisFrame) SelectedTower.TryUpgrade();
        }
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || UIInputGuard.IsPointerOverUI()) return;
        var position = mouse.position.ReadValue();
        if (targetCamera == null || !targetCamera.pixelRect.Contains(position)) return;
        var ray = targetCamera.ScreenPointToRay(position);
        if (Physics.Raycast(ray, out var hit, 200, towerMask, QueryTriggerInteraction.Collide))
            Select(hit.collider.GetComponentInParent<TowerInstance>());
        else ClearSelection();
    }
    public void Select(TowerInstance tower)
    {
        if (tower == null) { ClearSelection(); return; }
        if (!tower.IsConstructed || tower.IsSold || !tower.isActiveAndEnabled ||
            placement.IsPlacing || gameManager.CurrentState != GameState.Playing || Time.timeScale <= 0) return;
        if (SelectedTower == tower) return;
        Detach();
        SelectedTower = tower;
        tower.BecameUnavailable += HandleUnavailable;
        SelectionChanged?.Invoke(tower);
    }
    private void HandleUnavailable(TowerInstance tower) { if (ReferenceEquals(SelectedTower, tower)) ClearSelection(); }
    private void Detach()
    {
        if (!ReferenceEquals(SelectedTower, null)) SelectedTower.BecameUnavailable -= HandleUnavailable;
    }
    public void ClearSelection()
    {
        if (ReferenceEquals(SelectedTower, null)) return;
        Detach(); SelectedTower = null;
        SelectionChanged?.Invoke(null);
    }
}
