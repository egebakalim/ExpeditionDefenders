
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class GroundPointer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera targetCamera;

    [Header("Raycast Settings")]
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float maxDistance = 200f;

    public bool HasGroundHit { get; private set; }

    public Vector3 GroundPoint { get; private set; }

    public Vector3 GroundNormal { get; private set; }

    public LayerMask GroundMask => groundMask;

    private void Update()
    {
        DetectGround();
    }

    private void DetectGround()
    {
        HasGroundHit = false;
        GroundPoint = Vector3.zero;
        GroundNormal = Vector3.zero;

        if (Mouse.current == null || targetCamera == null)
            return;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        if (!targetCamera.pixelRect.Contains(mousePosition))
            return;

        Ray ray = targetCamera.ScreenPointToRay(
            mousePosition);

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            maxDistance,
            groundMask,
            QueryTriggerInteraction.Ignore))
        {
            HasGroundHit = true;
            GroundPoint = hit.point;
            GroundNormal = hit.normal;

            Debug.DrawLine(
                ray.origin,
                hit.point,
                Color.green);
        }
        else
        {
            Debug.DrawRay(
                ray.origin,
                ray.direction * maxDistance,
                Color.red);
        }
    }

    private void OnDisable()
    {
        HasGroundHit = false;
        GroundPoint = Vector3.zero;
        GroundNormal = Vector3.zero;
    }
}
