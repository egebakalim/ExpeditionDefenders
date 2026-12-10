using UnityEngine;

// Only authored ornaments/fabric; no gameplay, generated meshes, material instances or unscaled clocks.
[DisallowMultipleComponent]
[RequireComponent(typeof(TowerInstance))]
public sealed class TowerArtAnimator : MonoBehaviour
{
    [SerializeField] private GameObject level2, level3;
    [SerializeField] private Transform[] fabric = System.Array.Empty<Transform>();
    [SerializeField] private Transform orbit;
    private TowerInstance tower;
    private Quaternion[] rest;
    private Quaternion orbitRest;
    private float phase;
    private void Awake()
    {
        tower = GetComponent<TowerInstance>(); rest = new Quaternion[fabric.Length];
        for (int i = 0; i < rest.Length; i++) rest[i] = fabric[i].localRotation;
        if (orbit != null) orbitRest = orbit.localRotation;
    }
    private void OnEnable() { tower.StatisticsChanged += Refresh; Refresh(tower); }
    private void OnDisable() { tower.StatisticsChanged -= Refresh; }
    private void Refresh(TowerInstance value)
    { if (level2 != null) level2.SetActive(value.IsConstructed && value.Level >= 2); if (level3 != null) level3.SetActive(value.IsConstructed && value.Level >= 3); }
    private void Update()
    {
        if (Time.deltaTime <= 0) return;
        phase += Time.deltaTime;
        for (int i = 0; i < fabric.Length; i++) fabric[i].localRotation = rest[i] * Quaternion.Euler(Mathf.Sin(phase * 2.7f - i * .65f) * (4 + i * 2), 0, 0);
        if (orbit != null) orbit.localRotation = orbitRest * Quaternion.Euler(0, phase * 17, 0);
    }
}
