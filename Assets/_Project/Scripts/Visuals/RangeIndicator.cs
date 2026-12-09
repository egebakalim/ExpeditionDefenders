using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(LineRenderer))]
public class RangeIndicator : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField, Range(32, 160)] private int segments = 96;
    [SerializeField] private float groundOffset = .065f;
    private LineRenderer line;
    private Vector3[] points;
    private float displayedRadius = -1;
    public float DisplayedRadius => displayedRadius;
    public bool IsVisible => line != null && line.enabled;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        points = new Vector3[segments];
        line.enabled = false;
    }
    public void Show(Vector3 center, float radius, Material material)
    {
        if (line == null || radius <= 0) return;
        transform.position = center + Vector3.up * groundOffset;
        if (!Mathf.Approximately(radius, displayedRadius))
        {
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                points[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            }
            line.positionCount = segments;
            line.SetPositions(points);
            displayedRadius = radius;
        }
        if (line.sharedMaterial != material) line.sharedMaterial = material;
        line.enabled = true;
    }
    public void Hide() { if (line != null) line.enabled = false; }
    private void LateUpdate()
    {
        if (!IsVisible || targetCamera == null) return;
        // Maintain at least two screen pixels at the furthest supported orthographic zoom.
        float width = Mathf.Max(.055f, 4 * targetCamera.orthographicSize / Mathf.Max(1, targetCamera.pixelHeight));
        if (!Mathf.Approximately(line.widthMultiplier, width)) line.widthMultiplier = width;
    }
}
