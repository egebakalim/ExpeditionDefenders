using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class TowerPlacement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GroundPointer groundPointer;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GoldManager goldManager;

    [Header("Testing")]
    [SerializeField] private TowerData testTower;

    [Header("Placement Materials")]
    [SerializeField] private Material validMaterial;
    [SerializeField] private Material invalidMaterial;

    [Header("Placement Validation")]
    [SerializeField] private LayerMask blockedMask;

    [SerializeField, Min(0f)]
    private float maxGroundHeightDifference = 0.1f;

    [SerializeField, Range(0f, 45f)]
    private float maxGroundSlope = 5f;

    private TowerData selectedTower;
    private GameObject preview;
    private Renderer[] previewRenderers;
    private Material currentPreviewMaterial;

    public bool IsPlacing => preview != null;
    public TowerData SelectedTower => selectedTower;
    private int consumedInputFrame = -1;
    public bool InputConsumedThisFrame => consumedInputFrame == Time.frameCount;
    private bool constructionInProgress;

    public event Action PlacementStarted;
    public event Action PlacementEnded;
    public event Action<Vector3, float, bool> PreviewUpdated;
    public event Action PreviewHidden;
    public event Action<TowerInstance> TowerConstructed;
    public event Action<bool> PlacementRejected; // true: insufficient gold; false: invalid/locked.

    private void Awake()
    {
        if (groundPointer == null ||
            gameManager == null ||
            goldManager == null ||
            validMaterial == null ||
            invalidMaterial == null)
        {
            Debug.LogError(
                "TowerPlacement references are missing.",
                this);

            enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (!CanBuild())
        {
            CancelPlacement();
            return;
        }

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null &&
            keyboard.bKey.wasPressedThisFrame &&
            !IsPlacing)
        {
            BeginPlacement(testTower);
        }

        if (!IsPlacing)
            return;

        if ((keyboard != null &&
             keyboard.escapeKey.wasPressedThisFrame) ||
            (mouse != null &&
             mouse.rightButton.wasPressedThisFrame))
        {
            CancelPlacement();
            return;
        }

        if (!groundPointer.HasGroundHit ||
            UIInputGuard.IsPointerOverUI())
        {
            preview.SetActive(false);
            PreviewHidden?.Invoke();
            return;
        }

        Vector3 position = groundPointer.GroundPoint;

        preview.transform.position = position;
        preview.SetActive(true);

        bool isLocationValid =
            IsPlacementValid(position);

        bool canAfford =
            goldManager.CanAfford(selectedTower.Cost);

        UpdatePreviewMaterial(
            isLocationValid && canAfford);

        if (mouse != null &&
            mouse.leftButton.wasPressedThisFrame)
        {
            consumedInputFrame = Time.frameCount;
            if (isLocationValid)
            {
                PlaceTower(position);
            }
            else PlacementRejected?.Invoke(false);
        }
    }

    private bool CanBuild()
    {
        return isActiveAndEnabled && gameManager != null && gameManager.isActiveAndEnabled &&
               gameManager.CurrentState == GameState.Playing &&
               Time.timeScale > 0f;
    }

    public void BeginPlacement(TowerData towerData)
    {
        if (!CanBuild())
            return;

        if (towerData == null ||
            towerData.TowerPrefab == null ||
            towerData.PreviewPrefab == null ||
            towerData.TowerPrefab.GetComponent<TowerInstance>() == null ||
            towerData.Footprint.x <= 0f ||
            towerData.Footprint.y <= 0f)
        {
            Debug.LogError("Invalid tower data.", this);
            return;
        }

        if (!HasTowerAccess(towerData))
        {
            CancelPlacement();
            consumedInputFrame = Time.frameCount;
            return;
        }

        CancelPlacement();

        selectedTower = towerData;
        consumedInputFrame = Time.frameCount;
        PlacementStarted?.Invoke();

        preview = Instantiate(
            selectedTower.PreviewPrefab,
            transform);

        previewRenderers =
            preview.GetComponentsInChildren<Renderer>(true);

        currentPreviewMaterial = null;

        preview.SetActive(false);
    }

    private bool HasTowerAccess(TowerData data)
    {
        if (data == null) return false;
        if (!ProgressionSaveSystem.TryIsTowerUnlocked(data.TowerId,
            out bool unlocked, out string error))
        {
            PlacementRejected?.Invoke(false);
            Debug.LogWarning("Cannot build " + data.TowerName + ": " + error, this);
            return false;
        }
        if (!unlocked)
        {
            PlacementRejected?.Invoke(false);
            Debug.LogWarning(data.TowerName + " is locked. Unlock it with crystals first.", this);
            return false;
        }
        return true;
    }

    private bool IsPlacementValid(Vector3 position)
    {
        if (selectedTower == null)
            return false;

        if (Vector3.Angle(
            groundPointer.GroundNormal,
            Vector3.up) > maxGroundSlope)
        {
            return false;
        }

        Vector2 footprint = selectedTower.Footprint;
        Vector2 halfSize = footprint * 0.5f;

        if (!IsFootprintOnGround(position, halfSize))
            return false;

        Vector3 center =
            position + Vector3.up;

        Vector3 halfExtents = new Vector3(
            halfSize.x,
            1.25f,
            halfSize.y);

        bool isBlocked = Physics.CheckBox(
            center,
            halfExtents,
            Quaternion.identity,
            blockedMask,
            QueryTriggerInteraction.Collide);

        return !isBlocked;
    }

    private bool IsFootprintOnGround(
        Vector3 position,
        Vector2 halfSize)
    {
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = position + new Vector3(
                    x * halfSize.x,
                    0f,
                    z * halfSize.y);

                Vector3 rayOrigin =
                    corner + Vector3.up;

                bool hasGround = Physics.Raycast(
                    rayOrigin,
                    Vector3.down,
                    out RaycastHit hit,
                    2f,
                    groundPointer.GroundMask,
                    QueryTriggerInteraction.Ignore);

                if (!hasGround)
                    return false;

                if (Mathf.Abs(
                    hit.point.y - position.y) >
                    maxGroundHeightDifference)
                {
                    return false;
                }

                if (Vector3.Angle(
                    hit.normal,
                    Vector3.up) > maxGroundSlope)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private void UpdatePreviewMaterial(bool isValid)
    {
        if (preview.activeSelf) PreviewUpdated?.Invoke(preview.transform.position, selectedTower.AttackRange, isValid);

        Material targetMaterial =
            isValid ? validMaterial : invalidMaterial;

        if (currentPreviewMaterial == targetMaterial)
            return;

        foreach (Renderer renderer in previewRenderers)
        {
            Material[] materials =
                renderer.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = targetMaterial;
            }

            renderer.sharedMaterials = materials;
        }

        currentPreviewMaterial = targetMaterial;
    }

    private void PlaceTower(Vector3 position)
    {
        // GoldChanged and TowerConstructed are synchronous. A listener must not start a second
        // construction before the first transaction has installed its collider and ownership.
        if (constructionInProgress) return;
        constructionInProgress = true;
        try
        {
            if (!CanBuild()) return;
            if (!IsPlacementValid(position)) { PlacementRejected?.Invoke(false); return; }

            TowerData purchasedData = selectedTower;
            // Recheck authorization before spending, not just when selecting.
            if (!HasTowerAccess(purchasedData))
            {
                CancelPlacement();
                return;
            }
            int cost = purchasedData.Cost;

            if (!goldManager.TrySpend(cost))
            {
                PlacementRejected?.Invoke(true);
                Debug.Log(
                    $"Insufficient gold! " +
                    $"Required: {cost}, " +
                    $"Available: {goldManager.CurrentGold}");

                return;
            }

            GameObject built = Instantiate(
                purchasedData.TowerPrefab,
                position,
                Quaternion.identity,
                transform);

            var instance = built.GetComponent<TowerInstance>();
            if (!instance.InitializePurchased(goldManager, gameManager, cost))
            {
                built.SetActive(false);
                Destroy(built);
                goldManager.AddGold(cost);
                return;
            }
            consumedInputFrame = Time.frameCount;
            Physics.SyncTransforms();

            Debug.Log(
                $"{purchasedData.TowerName} built at " +
                $"{position.ToString("F2")} " +
                $"for {cost} gold.");

            if (IsPlacing && selectedTower == purchasedData)
                UpdatePreviewMaterial(IsPlacementValid(position) && goldManager.CanAfford(cost));
            TowerConstructed?.Invoke(instance);
        }
        finally { constructionInProgress = false; }
    }

    public void CancelPlacement()
    {
        bool hadPreview = selectedTower != null;
        if (hadPreview) consumedInputFrame = Time.frameCount;
        if (preview != null)
        {
            preview.SetActive(false);
            Destroy(preview);
        }

        preview = null;
        selectedTower = null;
        previewRenderers = null;
        currentPreviewMaterial = null;
        if (hadPreview) { PreviewHidden?.Invoke(); PlacementEnded?.Invoke(); }
    }

    private void OnDisable()
    {
        CancelPlacement();
    }
}
