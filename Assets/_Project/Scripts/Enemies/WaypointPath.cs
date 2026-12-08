
using UnityEngine;

public class WaypointPath : MonoBehaviour
{
    private Transform[] waypoints;

    public int Count => waypoints.Length;
    public float TotalLength { get; private set; }

    private void Awake()
    {
        waypoints = new Transform[transform.childCount];

        for (int i = 0; i < waypoints.Length; i++)
        {
            waypoints[i] = transform.GetChild(i);
        }

        CalculatePathLength();
    }

    private void CalculatePathLength()
    {
        TotalLength = 0f;

        for (int i = 1; i < waypoints.Length; i++)
        {
            TotalLength += Vector3.Distance(
                waypoints[i - 1].position,
                waypoints[i].position);
        }
    }

    public Vector3 GetWaypoint(int index)
    {
        return waypoints[index].position;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;

        for (int i = 0; i < transform.childCount; i++)
        {
            Vector3 position = transform.GetChild(i).position;

            Gizmos.DrawSphere(position, 0.2f);

            if (i < transform.childCount - 1)
            {
                Gizmos.DrawLine(
                    position,
                    transform.GetChild(i + 1).position);
            }
        }
    }
}
