using UnityEngine;

public class WaypointPath : MonoBehaviour
{
    private Transform[] waypoints;
    private Vector3[] runtimeRoute;

    public int Count => runtimeRoute != null
        ? runtimeRoute.Length
        : (waypoints != null ? waypoints.Length : transform.childCount);

    public float TotalLength { get; private set; }

    private void Awake()
    {
        waypoints = new Transform[transform.childCount];
        for (int i = 0; i < waypoints.Length; i++)
            waypoints[i] = transform.GetChild(i);

        CalculatePathLength();
    }

    // A single route is assigned before any enemy spawns.
    // Keep the authored children intact for the fallback map.
    public bool SetRuntimeRoute(Vector3[] points)
    {
        if (points == null || points.Length < 2)
            return false;

        for (int i = 0; i < points.Length; i++)
        {
            Vector3 p = points[i];
            if (float.IsNaN(p.x) || float.IsInfinity(p.x) ||
                float.IsNaN(p.y) || float.IsInfinity(p.y) ||
                float.IsNaN(p.z) || float.IsInfinity(p.z))
                return false;
            if (i > 0 && (points[i] - points[i - 1]).sqrMagnitude < 0.0001f)
                return false;
        }

        runtimeRoute = (Vector3[])points.Clone();
        CalculatePathLength();
        return true;
    }

    private void CalculatePathLength()
    {
        TotalLength = 0f;
        for (int i = 1; i < Count; i++)
            TotalLength += Vector3.Distance(GetWaypoint(i - 1), GetWaypoint(i));
    }

    public Vector3 GetWaypoint(int index)
    {
        if (runtimeRoute != null)
            return runtimeRoute[index];
        return waypoints != null
            ? waypoints[index].position
            : transform.GetChild(index).position;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        if (Application.isPlaying && runtimeRoute != null)
        {
            for (int i = 0; i < runtimeRoute.Length; i++)
            {
                Gizmos.DrawSphere(runtimeRoute[i], 0.2f);
                if (i + 1 < runtimeRoute.Length)
                    Gizmos.DrawLine(runtimeRoute[i], runtimeRoute[i + 1]);
            }
            return;
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            Vector3 position = transform.GetChild(i).position;
            Gizmos.DrawSphere(position, 0.2f);
            if (i + 1 < transform.childCount)
                Gizmos.DrawLine(position, transform.GetChild(i + 1).position);
        }
    }
}
