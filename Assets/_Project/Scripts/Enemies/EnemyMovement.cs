using System;
using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    [Header("Path")]
    [SerializeField] private WaypointPath path;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float rotationSpeed = 720f;

    private int waypointIndex;
    private float distanceTravelled;
    private bool initialized;
    private EnemyStatusEffects statusEffects;
    private BossAbilityController bossAbility;
    private float runtimeMoveSpeed;

    public float BaseMoveSpeed => initialized
        ? runtimeMoveSpeed
        : moveSpeed;
    public float EffectiveMoveSpeed => BaseMoveSpeed *
        (statusEffects != null ? statusEffects.MovementSpeedMultiplier : 1f) *
        (bossAbility != null ? bossAbility.MovementSpeedMultiplier : 1f);

    private void Awake()
    {
        statusEffects = GetComponent<EnemyStatusEffects>();
        bossAbility = GetComponent<BossAbilityController>();
    }

    public bool HasReachedEnd { get; private set; }

    public float PathProgress =>
        path != null && path.TotalLength > 0f
            ? Mathf.Clamp01(distanceTravelled / path.TotalLength)
            : 0f;

    public event Action<EnemyMovement> OnReachedEnd;

    private void Start()
    {
        if (!initialized && path != null)
        {
            Initialize(path);
        }
    }

    public void Initialize(WaypointPath newPath)
    {
        Initialize(newPath, moveSpeed);
    }

    public void Initialize(WaypointPath newPath, float newMoveSpeed)
    {
        if (newPath == null || newPath.Count < 2)
        {
            Debug.LogError("Enemy requires a valid path.", this);
            initialized = false;
            return;
        }

        path = newPath;
        runtimeMoveSpeed = Mathf.Max(0.1f, newMoveSpeed);
        waypointIndex = 1;
        distanceTravelled = 0f;

        HasReachedEnd = false;
        initialized = true;

        transform.position = path.GetWaypoint(0);

        Vector3 firstDirection = path.GetWaypoint(1) - transform.position;
        firstDirection.y = 0f;
        if (firstDirection.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(firstDirection);
    }

    private void Update()
    {
        if (!initialized || HasReachedEnd)
            return;

        MoveAlongPath();
    }

    private void MoveAlongPath()
    {
        float remainingMovement =
            EffectiveMoveSpeed * Time.deltaTime;

        while (remainingMovement > 0f && !HasReachedEnd)
        {
            Vector3 target = path.GetWaypoint(waypointIndex);

            Vector3 direction =
                target - transform.position;

            float distance = direction.magnitude;

            if (distance > 0.001f)
            {
                RotateTowards(direction);
            }

            float step = Mathf.Min(
                remainingMovement, distance);

            transform.position = Vector3.MoveTowards(
                transform.position,
                target,
                step);

            distanceTravelled += step;
            remainingMovement -= step;

            if (step >= distance)
            {
                waypointIndex++;

                if (waypointIndex >= path.Count)
                {
                    ReachEnd();
                }
            }
            else
            {
                break;
            }
        }
    }

    private void RotateTowards(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime);
    }

    private void ReachEnd()
    {
        HasReachedEnd = true;

        Debug.Log($"{gameObject.name} reached the castle.");

        OnReachedEnd?.Invoke(this);
    }
}
