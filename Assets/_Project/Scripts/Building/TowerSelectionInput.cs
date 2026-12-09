using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(TowerPlacement))]
public class TowerSelectionInput : MonoBehaviour
{
    [SerializeField] private TowerData archerTower;
    [SerializeField] private TowerData cannonTower;
    [SerializeField] private TowerData frostTower;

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
    }

    public void SelectTower(TowerData tower)
    {
        if (isActiveAndEnabled && tower != null)
            placement.BeginPlacement(tower);
    }
}
