using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(TowerInstance))]
public class TowerLevelVisual : MonoBehaviour
{
    [SerializeField] private Mesh badgeMesh;
    [SerializeField] private Material badgeMaterial;
    private TowerInstance instance;
    private readonly GameObject[] badges = new GameObject[2];

    private void Awake()
    {
        instance = GetComponent<TowerInstance>();
        for (int i = 0; i < badges.Length; i++)
        {
            var badge = new GameObject("Level Gem " + (i + 2), typeof(MeshFilter), typeof(MeshRenderer));
            badge.layer = 2;
            badge.transform.SetParent(transform, false);
            badge.transform.localPosition = new Vector3((i - .5f) * .22f, .34f, -instance.Data.Footprint.y * .5f + .06f);
            badge.transform.localScale = new Vector3(.07f, .19f, .07f);
            badge.GetComponent<MeshFilter>().sharedMesh = badgeMesh;
            var renderer = badge.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = badgeMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            badges[i] = badge;
        }
    }
    private void OnEnable() { instance.StatisticsChanged += Refresh; Refresh(instance); }
    private void OnDisable() { instance.StatisticsChanged -= Refresh; }
    private void Refresh(TowerInstance tower)
    {
        for (int i = 0; i < badges.Length; i++) badges[i].SetActive(tower.IsConstructed && tower.Level >= i + 2);
    }
}
