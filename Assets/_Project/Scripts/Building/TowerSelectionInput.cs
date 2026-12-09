using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(TowerPlacement))]
public class TowerSelectionInput : MonoBehaviour
{
    [Header("Starter Towers")]
    [SerializeField] private TowerData archerTower;
    [SerializeField] private TowerData cannonTower;
    [SerializeField] private TowerData frostTower;

    [Header("Unlockable Towers")]
    [SerializeField] private TowerData arcaneTower;
    [SerializeField] private TowerData warBannerTower;
    [SerializeField] private TowerData stormTower;

    private TowerPlacement placement;

    private void Awake()
    {
        placement = GetComponent<TowerPlacement>();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame)
            SelectTower(archerTower);
        else if (keyboard.digit2Key.wasPressedThisFrame)
            SelectTower(cannonTower);
        else if (keyboard.digit3Key.wasPressedThisFrame)
            SelectTower(frostTower);
        else if (keyboard.digit4Key.wasPressedThisFrame)
            SelectTower(arcaneTower);
        else if (keyboard.digit5Key.wasPressedThisFrame)
            SelectTower(warBannerTower);
        else if (keyboard.digit6Key.wasPressedThisFrame)
            SelectTower(stormTower);
    }

    public void SelectTower(TowerData tower)
    {
        if (isActiveAndEnabled && tower != null)
            placement.BeginPlacement(tower);
    }
}
