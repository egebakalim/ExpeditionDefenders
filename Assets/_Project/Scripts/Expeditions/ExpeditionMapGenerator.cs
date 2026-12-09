using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-500)]
public class ExpeditionMapGenerator : MonoBehaviour
{
    [Header("Generation")]
    [SerializeField] private bool generateOnStart = true;
    [SerializeField] private bool useFixedSeed;
    [SerializeField] private int fixedSeed = 12345;

    [Header("Environment Themes")]
    [SerializeField] private EnvironmentTheme[] themes;
    [Tooltip("Leave empty for normal seeded random selection.")]
    [SerializeField] private EnvironmentTheme forcedTheme;

    [Header("Existing Scene References")]
    [SerializeField] private GameObject[] legacyEnvironmentRoots;
    [SerializeField] private WaypointPath waypointPath;
    [SerializeField] private Transform portalRoot;
    [SerializeField] private Transform portalAnchor;
    [SerializeField] private Transform castleRoot;
    [SerializeField] private Transform castleAnchor;
    [SerializeField] private WaveManager waveManager;

    [Header("Geometry")]
    [SerializeField] private float groundSurfaceY = 0f;
    [SerializeField] private float waypointHeight = 0f;
    [SerializeField, Range(2f, 4f)] private float roadWidth = 3f;
    [SerializeField, Range(0, 40)] private int obstacleCount = 20;

    [Header("Optional Shared Materials")]
    [SerializeField] private Material groundMaterial;
    [SerializeField] private Material roadMaterial;
    [SerializeField] private Material obstacleMaterial;

    private const float HalfMap = 25f;
    private const float EndpointReserve = 4.5f;
    private const float RoadClearance = 2f;
    private const float ObstacleGap = 1.25f;

    private GameObject generatedRoot;
    private Mesh roadMesh;
    private readonly List<Mesh> ownedMeshes = new List<Mesh>();
    private readonly List<Rect> obstacleFootprints = new List<Rect>();
    public EnvironmentTheme CurrentTheme { get; private set; }
    public string CurrentThemeName => !IsGenerated ? "Emerald Forest (authored)" : CurrentTheme != null ? CurrentTheme.DisplayName : "Unthemed expedition";
    public int PlacedDecorationCount { get; private set; }
    private readonly List<Material> ownedMaterials = new List<Material>();

    public int CurrentSeed { get; private set; }
    public bool IsGenerated { get; private set; }
    public int PlacedObstacleCount { get; private set; }

    private void Awake()
    {
        if (!generateOnStart)
            return;

        if (!ValidateReferences(out int groundLayer, out int roadLayer,
                                out int obstacleLayer))
        {
            Debug.LogWarning("Expedition generation skipped; using the authored map. " +
                "Check ExpeditionMapGenerator references and layers.", this);
            return;
        }

        CurrentSeed = useFixedSeed ? fixedSeed : Guid.NewGuid().GetHashCode();
        CurrentTheme = ExpeditionEnvironmentArt.SelectTheme(CurrentSeed, themes, forcedTheme);
        Vector3[] points = ProceduralRouteGenerator.Generate(CurrentSeed);
        if (points == null || points.Length < 2)
        {
            Debug.LogError("Route generator returned an invalid route; using the authored map.", this);
            return;
        }

        for (int i = 0; i < points.Length; i++)
            points[i].y = groundSurfaceY + waypointHeight;

        // Build the replacement map inactive before switching away from the old one.
        generatedRoot = new GameObject("GeneratedExpedition");
        generatedRoot.SetActive(false);
        try
        {
            Material ground = ResolveMaterial(CurrentTheme != null && CurrentTheme.GroundMaterial != null ? CurrentTheme.GroundMaterial : groundMaterial, "Generated Ground", new Color(0.38f, 0.56f, 0.28f));
            Material road = ResolveMaterial(CurrentTheme != null && CurrentTheme.RoadMaterial != null ? CurrentTheme.RoadMaterial : roadMaterial, "Generated Road", new Color(0.72f, 0.58f, 0.38f));
            Material rock = ResolveMaterial(obstacleMaterial, "Generated Obstacle", new Color(0.43f, 0.46f, 0.42f));

            var groundBox = CreateBox("Ground", new Vector3(0f, groundSurfaceY - 0.5f, 0f),
                new Vector3(HalfMap * 2f, 1f, HalfMap * 2f), groundLayer, ground);

            if (CurrentTheme != null)
            {
                groundBox.GetComponent<Renderer>().enabled = false;
                var surface = ExpeditionEnvironmentArt.GroundMesh(CurrentSeed, groundSurfaceY, CurrentTheme.TerrainVariation);
                ownedMeshes.Add(surface);
                ExpeditionEnvironmentArt.Surface(generatedRoot.transform, surface, ground, "Terrain Artwork");
                if (CurrentTheme.BoundaryMaterial != null)
                {
                    var boundary = ExpeditionEnvironmentArt.BoundaryMesh(groundSurfaceY);
                    ownedMeshes.Add(boundary);
                    ExpeditionEnvironmentArt.Surface(generatedRoot.transform, boundary, CurrentTheme.BoundaryMaterial, "Nonbuildable Rocky Boundary");
                }
                // Retain the solid slab's sides without a coplanar second top surface.
                var skirt = CreateBox("Battlefield Foundation", new Vector3(0, groundSurfaceY - .65f, 0), new Vector3(50, 1.25f, 50), 2, rock);
                Destroy(skirt.GetComponent<Collider>());
            }
            List<Rect> roadRects = BuildRoad(points, roadLayer, road);
            if (CurrentTheme != null) ExpeditionEnvironmentArt.ShadeRoad(roadMesh, roadRects, CurrentTheme);
            CreateEndpointProtection("PortalKeepOut", points[0], obstacleLayer);
            CreateEndpointProtection("CastleKeepOut", points[points.Length - 1], obstacleLayer);
            PlaceObstacles(points, roadRects, obstacleLayer, rock);
            CreateWaypointMarkers(points);
            if (CurrentTheme != null)
                PlacedDecorationCount = ExpeditionEnvironmentArt.Dress(generatedRoot.transform, CurrentTheme, CurrentSeed,
                    groundSurfaceY, points, roadRects, obstacleFootprints, ownedMeshes);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Map geometry generation failed; using the authored map. {exception}", this);
            DestroyGeneratedAssets();
            return;
        }

        // Do not replace or destroy the live castle, portal, spawner or path component.
        // The enemy sequence has a separate deterministic stream from the map.
        if (!waveManager.ConfigureExpeditionSeed(unchecked(CurrentSeed ^ 0x4C957F2D)) ||
            !waypointPath.SetRuntimeRoute(points))
        {
            Debug.LogError("Map integration failed; using the authored map.", this);
            DestroyGeneratedAssets();
            return;
        }

        // Portal faces the incoming route; castle's existing local -Z facade faces the arriving enemies.
        portalRoot.rotation = Quaternion.LookRotation(points[1] - points[0], Vector3.up);
        castleRoot.rotation = Quaternion.LookRotation(points[points.Length - 1] - points[points.Length - 2], Vector3.up);
        MoveEndpoint(portalRoot, portalAnchor, points[0]);
        MoveEndpoint(castleRoot, castleAnchor, points[points.Length - 1]);

        foreach (GameObject oldRoot in legacyEnvironmentRoots)
            oldRoot.SetActive(false);

        generatedRoot.SetActive(true);
        Physics.SyncTransforms();
        IsGenerated = true;
        if (CurrentTheme != null)
        {
            var lighting = generatedRoot.AddComponent<EnvironmentLightingScope>();
            lighting.Apply(CurrentTheme);
            lighting.TintMasonry(portalRoot, CurrentTheme.MasonryTint);
            lighting.TintMasonry(castleRoot, CurrentTheme.MasonryTint);
        }

        Debug.Log($"Expedition generated | Seed: {CurrentSeed} | " +
            $"Theme: {CurrentThemeName} | Waypoints: {points.Length} | Route length: {waypointPath.TotalLength:F1} | " +
            $"Obstacles: {PlacedObstacleCount}", this);
    }

    private bool ValidateReferences(out int groundLayer, out int roadLayer,
                                    out int obstacleLayer)
    {
        groundLayer = LayerMask.NameToLayer("Ground");
        roadLayer = LayerMask.NameToLayer("EnemyPath");
        obstacleLayer = LayerMask.NameToLayer("BuildObstacle");

        bool valid = true;
        if (groundLayer < 0) valid = ValidationError("Missing layer: Ground");
        if (roadLayer < 0) valid = ValidationError("Missing layer: EnemyPath");
        if (obstacleLayer < 0) valid = ValidationError("Missing layer: BuildObstacle");
        if (waypointPath == null) valid = ValidationError("Waypoint Path is unassigned.");
        if (portalRoot == null) valid = ValidationError("Portal Root is unassigned.");
        if (portalAnchor == null) valid = ValidationError("Portal Anchor is unassigned.");
        if (castleRoot == null) valid = ValidationError("Castle Root is unassigned.");
        if (castleAnchor == null) valid = ValidationError("Castle Anchor is unassigned.");
        if (waveManager == null) valid = ValidationError("Wave Manager is unassigned.");
        if (legacyEnvironmentRoots == null || legacyEnvironmentRoots.Length == 0)
            valid = ValidationError("Legacy Environment Roots is empty.");
        // Awake runs before other components receive OnEnable. Check configured
        // activation directly rather than relying on isActiveAndEnabled here.
        if (waypointPath != null && (!waypointPath.enabled || !waypointPath.gameObject.activeInHierarchy))
            valid = ValidationError("Waypoint Path or its GameObject is disabled.");
        if (waveManager != null && (!waveManager.enabled || !waveManager.gameObject.activeInHierarchy))
            valid = ValidationError("Wave Manager or its GameObject is disabled.");
        if (!valid) return false;

        if (!IsInside(portalAnchor, portalRoot))
            valid = ValidationError("Portal Anchor must be inside Portal Root.");
        if (!IsInside(castleAnchor, castleRoot))
            valid = ValidationError("Castle Anchor must be inside Castle Root.");
        if (IsInside(portalRoot, castleRoot) || IsInside(castleRoot, portalRoot))
            valid = ValidationError("Portal and Castle roots must be separate.");
        if (IsInside(waypointPath.transform, portalRoot) ||
            IsInside(waypointPath.transform, castleRoot))
            valid = ValidationError("Waypoint Path cannot be inside Portal or Castle Root.");

        for (int i = 0; i < legacyEnvironmentRoots.Length; i++)
        {
            GameObject oldRoot = legacyEnvironmentRoots[i];
            if (oldRoot == null)
            {
                valid = ValidationError($"Legacy Environment Roots element {i} is unassigned.");
                continue;
            }
            Transform old = oldRoot.transform;
            if (IsInside(waypointPath.transform, old))
                valid = ValidationError($"{old.name} contains Waypoint Path.");
            if (IsInside(portalRoot, old))
                valid = ValidationError($"{old.name} contains Portal Root.");
            if (IsInside(castleRoot, old))
                valid = ValidationError($"{old.name} contains Castle Root.");
            if (IsInside(waveManager.transform, old))
                valid = ValidationError($"{old.name} contains Wave Manager.");
            if (IsInside(transform, old))
                valid = ValidationError($"{old.name} contains ExpeditionMapGenerator.");
            if (IsInside(old, portalRoot) || IsInside(old, castleRoot))
                valid = ValidationError($"{old.name} is inside Portal or Castle Root.");
        }
        return valid;
    }

    private bool ValidationError(string reason)
    {
        Debug.LogWarning($"Expedition map validation failed: {reason}", this);
        return false;
    }

    private static bool IsInside(Transform child, Transform parent)
    {
        return child == parent || child.IsChildOf(parent);
    }

    private Material ResolveMaterial(Material assigned, string materialName, Color color)
    {
        if (assigned != null)
            return assigned;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("URP/Lit shader not found. Assign shared materials.");

        var material = new Material(shader) { name = materialName, color = color };
        ownedMaterials.Add(material);
        return material;
    }

    private GameObject CreateBox(string objectName, Vector3 position, Vector3 size,
                                 int layer, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = objectName;
        box.transform.SetParent(generatedRoot.transform, false);
        box.transform.position = position;
        box.transform.localScale = size;
        box.layer = layer;
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    private List<Rect> BuildRoad(Vector3[] points, int layer, Material material)
    {
        var rectangles = new List<Rect>(points.Length - 1);
        float half = roadWidth * 0.5f;
        for (int i = 1; i < points.Length; i++)
        {
            Vector3 a = points[i - 1];
            Vector3 b = points[i];
            Rect r = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - half,
                Mathf.Min(a.z, b.z) - half, Mathf.Max(a.x, b.x) + half,
                Mathf.Max(a.z, b.z) + half);
            rectangles.Add(r);
            CreateBlockingBox($"RoadBlocker_{i:00}", r, layer);
        }

        // Split the rectangle union into non-overlapping cells. This avoids
        // coplanar road surfaces and z-fighting at the corners.
        var xs = new SortedSet<float>();
        var zs = new SortedSet<float>();
        foreach (Rect r in rectangles)
        {
            xs.Add(r.xMin); xs.Add(r.xMax);
            zs.Add(r.yMin); zs.Add(r.yMax);
        }
        var x = new List<float>(xs);
        var z = new List<float>(zs);
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var uvs = new List<Vector2>();
        float y = groundSurfaceY + 0.02f;

        for (int i = 0; i + 1 < x.Count; i++)
        for (int j = 0; j + 1 < z.Count; j++)
        {
            Vector2 midpoint = new Vector2((x[i] + x[i + 1]) * 0.5f,
                (z[j] + z[j + 1]) * 0.5f);
            bool covered = false;
            foreach (Rect r in rectangles)
            {
                if (r.Contains(midpoint)) { covered = true; break; }
            }
            if (!covered) continue;

            int first = vertices.Count;
            vertices.Add(new Vector3(x[i], y, z[j]));
            vertices.Add(new Vector3(x[i], y, z[j + 1]));
            vertices.Add(new Vector3(x[i + 1], y, z[j + 1]));
            vertices.Add(new Vector3(x[i + 1], y, z[j]));
            for (int k = 0; k < 4; k++)
                uvs.Add(new Vector2(vertices[first + k].x / 4f, vertices[first + k].z / 4f));
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);
        }

        roadMesh = new Mesh { name = "GeneratedRoadMesh" };
        roadMesh.SetVertices(vertices);
        roadMesh.SetTriangles(triangles, 0);
        roadMesh.SetUVs(0, uvs);
        roadMesh.RecalculateNormals();
        roadMesh.RecalculateBounds();

        var roadObject = new GameObject("RoadSurface");
        roadObject.transform.SetParent(generatedRoot.transform, false);
        roadObject.layer = layer;
        roadObject.AddComponent<MeshFilter>().sharedMesh = roadMesh;
        roadObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        return rectangles;
    }

    private void CreateBlockingBox(string objectName, Rect footprint, int layer)
    {
        var blocker = new GameObject(objectName);
        blocker.transform.SetParent(generatedRoot.transform, false);
        blocker.layer = layer;
        blocker.transform.position = new Vector3(footprint.center.x,
            groundSurfaceY + 0.5f, footprint.center.y);
        var collider = blocker.AddComponent<BoxCollider>();
        collider.size = new Vector3(footprint.width, 3f, footprint.height);
        collider.isTrigger = true;
    }

    private void CreateEndpointProtection(string objectName, Vector3 point, int layer)
    {
        CreateBlockingBox(objectName, Rect.MinMaxRect(point.x - EndpointReserve,
            point.z - EndpointReserve, point.x + EndpointReserve,
            point.z + EndpointReserve), layer);
    }

    private void PlaceObstacles(Vector3[] points, List<Rect> roads, int layer, Material material)
    {
        var random = new System.Random(unchecked(CurrentSeed ^ 0x13579BDF));
        var occupied = obstacleFootprints;
        occupied.Clear();
        int attempts = 0;
        while (occupied.Count < obstacleCount && attempts++ < obstacleCount * 60)
        {
            float width = 1f + (float)random.NextDouble() * 1.2f;
            float depth = 1f + (float)random.NextDouble() * 1.2f;
            float height = 1f + (float)random.NextDouble() * 1.5f;
            float x = -22f + (float)random.NextDouble() * 44f;
            float z = -22f + (float)random.NextDouble() * 44f;
            Rect candidate = new Rect(x - width * 0.5f, z - depth * 0.5f, width, depth);
            if (OverlapsEndpoint(candidate, points[0]) ||
                OverlapsEndpoint(candidate, points[points.Length - 1]))
                continue;

            bool blocked = false;
            foreach (Rect road in roads)
            {
                if (Expand(road, RoadClearance).Overlaps(candidate))
                { blocked = true; break; }
            }
            if (blocked) continue;
            foreach (Rect other in occupied)
            {
                if (Expand(other, ObstacleGap).Overlaps(candidate))
                { blocked = true; break; }
            }
            if (blocked) continue;

            var box = CreateBox($"Obstacle_{occupied.Count:00}",
                new Vector3(x, groundSurfaceY + height * 0.5f, z),
                new Vector3(width, height, depth), layer, material);
            if (CurrentTheme != null)
                ExpeditionEnvironmentArt.FitObstacle(box, CurrentTheme, CurrentSeed, occupied.Count, width, depth);
            occupied.Add(candidate);
        }
        PlacedObstacleCount = occupied.Count;
    }

    private static Rect Expand(Rect rect, float margin)
    {
        return Rect.MinMaxRect(rect.xMin - margin, rect.yMin - margin,
            rect.xMax + margin, rect.yMax + margin);
    }

    private static bool OverlapsEndpoint(Rect candidate, Vector3 endpoint)
    {
        float reserve = EndpointReserve + ObstacleGap;
        return candidate.Overlaps(Rect.MinMaxRect(endpoint.x - reserve,
            endpoint.z - reserve, endpoint.x + reserve, endpoint.z + reserve));
    }

    private void CreateWaypointMarkers(Vector3[] points)
    {
        var group = new GameObject("GeneratedWaypoints");
        group.transform.SetParent(generatedRoot.transform, false);
        for (int i = 0; i < points.Length; i++)
        {
            var marker = new GameObject($"WP_{i:00}");
            marker.transform.SetParent(group.transform, false);
            marker.transform.position = points[i];
        }
    }

    private static void MoveEndpoint(Transform root, Transform anchor, Vector3 destination)
    {
        // Preserve existing artwork orientation and vertical placement.
        Vector3 difference = destination - anchor.position;
        difference.y = 0f;
        root.position += difference;
    }

    private void DestroyGeneratedAssets()
    {
        if (generatedRoot != null)
        {
            generatedRoot.SetActive(false);
            Destroy(generatedRoot);
        }
        if (roadMesh != null) Destroy(roadMesh);
        foreach (var mesh in ownedMeshes) if (mesh != null) Destroy(mesh);
        ownedMeshes.Clear();
        foreach (Material material in ownedMaterials)
            if (material != null) Destroy(material);
        ownedMaterials.Clear();
    }

    private void OnDestroy()
    {
        DestroyGeneratedAssets();
    }
}
