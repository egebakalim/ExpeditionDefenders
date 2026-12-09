
using UnityEngine;

public class RouteGenerationPreview : MonoBehaviour
{
    [Header("Generation")]
    [SerializeField] private int seed = 12345;

    [Header("Preview")]
    [SerializeField, Min(0.1f)]
    private float roadWidth = 3f;

    [SerializeField]
    private float previewHeight = 0.3f;

    [ContextMenu("Randomize Seed")]
    private void RandomizeSeed()
    {
        seed = System.Guid.NewGuid().GetHashCode();

        Debug.Log($"New expedition seed: {seed}", this);
    }

    [ContextMenu("Log Route Information")]
    private void LogRouteInformation()
    {
        Vector3[] route =
            ProceduralRouteGenerator.Generate(seed);

        float length =
            ProceduralRouteGenerator.CalculateLength(route);

        Debug.Log(
            $"Seed: {seed} | " +
            $"Waypoints: {route.Length} | " +
            $"Route length: {length:F2}",
            this);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3[] route =
            ProceduralRouteGenerator.Generate(seed);

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;

        Gizmos.matrix = transform.localToWorldMatrix;

        Vector3 offset =
            Vector3.up * previewHeight;

        Gizmos.color = Color.white;

        Gizmos.DrawWireCube(
            offset,
            new Vector3(50f, 0.1f, 50f));

        for (int i = 1; i < route.Length; i++)
        {
            Vector3 start = route[i - 1] + offset;
            Vector3 end = route[i] + offset;

            Vector3 center = (start + end) * 0.5f;
            Vector3 difference = end - start;

            Vector3 size = new Vector3(
                Mathf.Abs(difference.x) + roadWidth,
                0.1f,
                Mathf.Abs(difference.z) + roadWidth);

            Gizmos.color =
                new Color(0.9f, 0.7f, 0.2f, 0.35f);

            Gizmos.DrawCube(center, size);

            Gizmos.color = Color.yellow;

            Gizmos.DrawLine(start, end);
        }

        for (int i = 0; i < route.Length; i++)
        {
            if (i == 0)
                Gizmos.color = Color.magenta;
            else if (i == route.Length - 1)
                Gizmos.color = Color.red;
            else
                Gizmos.color = Color.cyan;

            Gizmos.DrawSphere(
                route[i] + offset,
                0.25f);
        }

        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
