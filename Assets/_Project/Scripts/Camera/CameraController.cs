
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera targetCamera;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float movementSmoothness = 10f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 90f;

    [Header("Zoom")]
    [SerializeField] private float zoomSensitivity = 0.02f;
    [SerializeField] private float zoomSmoothness = 10f;
    [SerializeField] private float minZoom = 5f;
    [SerializeField] private float maxZoom = 20f;

    [Header("Map Boundaries")]
    [SerializeField] private Vector2 xBounds = new Vector2(-20f, 20f);
    [SerializeField] private Vector2 zBounds = new Vector2(-20f, 20f);

    private Vector3 targetPosition;
    private float targetZoom;

    private void Awake()
    {
        targetPosition = transform.position;
        targetZoom = targetCamera.orthographicSize;
    }

    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;

        HandleRotation(deltaTime);
        HandleMovement(deltaTime);
        HandleZoom(deltaTime);
    }

    private void HandleMovement(float deltaTime)
    {
        if (Keyboard.current == null)
            return;

        Vector2 input = Vector2.zero;

        if (Keyboard.current.wKey.isPressed)
            input.y += 1f;

        if (Keyboard.current.sKey.isPressed)
            input.y -= 1f;

        if (Keyboard.current.dKey.isPressed)
            input.x += 1f;

        if (Keyboard.current.aKey.isPressed)
            input.x -= 1f;

        input = input.normalized;

        Vector3 direction =
            transform.forward * input.y +
            transform.right * input.x;

        targetPosition += direction * moveSpeed * deltaTime;

        targetPosition.x = Mathf.Clamp(
            targetPosition.x, xBounds.x, xBounds.y);

        targetPosition.z = Mathf.Clamp(
            targetPosition.z, zBounds.x, zBounds.y);

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            1f - Mathf.Exp(-movementSmoothness * deltaTime));
    }

    private void HandleRotation(float deltaTime)
    {
        if (Keyboard.current == null)
            return;

        float rotationInput = 0f;

        if (Keyboard.current.qKey.isPressed)
            rotationInput -= 1f;

        if (Keyboard.current.eKey.isPressed)
            rotationInput += 1f;

        transform.Rotate(
            Vector3.up,
            rotationInput * rotationSpeed * deltaTime,
            Space.World);
    }

    private void HandleZoom(float deltaTime)
    {
        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;

            targetZoom -= scroll * zoomSensitivity;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        }

        targetCamera.orthographicSize = Mathf.Lerp(
            targetCamera.orthographicSize,
            targetZoom,
            1f - Mathf.Exp(-zoomSmoothness * deltaTime));
    }
}
