using UnityEngine;

public class TowerRangeIndicators : MonoBehaviour
{
    [SerializeField] private TowerSelection selection;
    [SerializeField] private TowerPlacement placement;
    [SerializeField] private RangeIndicator selectedIndicator;
    [SerializeField] private RangeIndicator placementIndicator;
    [SerializeField] private Material selectedMaterial;
    [SerializeField] private Material validMaterial;
    [SerializeField] private Material invalidMaterial;
    private TowerInstance observedTower;

    private void OnEnable()
    {
        selection.SelectionChanged += HandleSelection;
        placement.PreviewUpdated += HandlePreview;
        placement.PreviewHidden += placementIndicator.Hide;
        HandleSelection(selection.SelectedTower);
    }
    private void OnDisable()
    {
        if (selection != null) selection.SelectionChanged -= HandleSelection;
        if (placement != null)
        {
            placement.PreviewUpdated -= HandlePreview;
            placement.PreviewHidden -= placementIndicator.Hide;
        }
        Detach(); selectedIndicator.Hide(); placementIndicator.Hide();
    }
    private void Detach()
    {
        if (!ReferenceEquals(observedTower, null)) observedTower.StatisticsChanged -= RefreshSelected;
        observedTower = null;
    }
    private void HandleSelection(TowerInstance tower)
    {
        Detach(); observedTower = tower;
        if (tower != null)
        {
            tower.StatisticsChanged += RefreshSelected;
            RefreshSelected(tower);
        }
        else selectedIndicator.Hide();
    }
    private void RefreshSelected(TowerInstance tower) => selectedIndicator.Show(tower.transform.position, tower.AttackRange, selectedMaterial);
    private void HandlePreview(Vector3 position, float radius, bool valid) => placementIndicator.Show(position, radius, valid ? validMaterial : invalidMaterial);
}
