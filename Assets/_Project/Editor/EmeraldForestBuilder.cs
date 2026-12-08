using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Editor-only art generation. No runtime gameplay components are generated.</summary>
public static class EmeraldForestBuilder
{
    const string Art = "Assets/_Project/Art/EmeraldForest/";
    const string Materials = "Assets/_Project/Materials/EmeraldForest/";
    const string Prefabs = "Assets/_Project/Prefabs/EmeraldForest/";
    const string ScenePath = "Assets/_Project/Scenes/GameScene.unity";
    const string MapName = "Map_EmeraldForest";
    const string Report = "Library/EmeraldForestValidation.txt";
    static readonly Dictionary<string, Material> Palette = new Dictionary<string, Material>();
    static readonly Dictionary<string, Mesh> Shapes = new Dictionary<string, Mesh>();
    static readonly Vector2[] Corners =
    {
        new Vector2(-21, -16), new Vector2(14, -16), new Vector2(17, -10),
        new Vector2(15, -6), new Vector2(-13, -2), new Vector2(-16, 3),
        new Vector2(-13, 9), new Vector2(9, 13), new Vector2(12, 18)
    };
    static List<Vector3> route;
    [MenuItem("Tools/ExpeditionDefenders/Emerald Forest/Generate Battlefield")]
    public static void Generate()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
            throw new InvalidOperationException("Open GameScene in Edit Mode before generating.");
        if (scene.isDirty)
            throw new InvalidOperationException("Save GameScene before generating so the current camera setup is preserved.");
        var camera = Camera.main;
        var rig = scene.GetRootGameObjects().FirstOrDefault(x => x.name == "CameraRig");
        if (camera == null || rig == null || !camera.transform.IsChildOf(rig.transform))
            throw new InvalidOperationException("Expected Main Camera under the existing CameraRig.");
        if (!rig.GetComponents<Component>().Any(x => x != null && x.GetType().Name == "CameraController"))
            throw new InvalidOperationException("CameraRig must retain its CameraController.");
        var existing = scene.GetRootGameObjects().FirstOrDefault(x => x.name == MapName);
        if (existing != null && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(existing) != Prefabs + MapName + ".prefab")
            throw new InvalidOperationException("An unrecognized map root exists. Preserve or rename it before generation.");

        Directory.CreateDirectory(Art);
        Directory.CreateDirectory(Materials);
        Directory.CreateDirectory(Prefabs);
        AssetDatabase.Refresh();
        CreatePalette();
        CreateShapes();
        route = MakeRoute();
        EnsureLayer("Ground");
        EnsureLayer("EnemyPath");
        EnsureLayer("BuildObstacle");
        EnsureLayer("Tower");
        GameObject map = null;
        try
        {
            map = new GameObject(MapName);
            var environment = Group("Environment", map.transform);
            CreateGround(Group("Ground", environment));
            var ribbon = Part("Dirt Ribbon", Group("Path", environment), SaveMesh("PathRibbon", PathMesh()), "Path");
            ribbon.GetComponent<MeshRenderer>().sharedMaterials = new[] { Palette["Path"], Palette["Shoulder"] };
            ribbon.transform.localPosition = new Vector3(0, .025f, 0);
            ribbon.layer = LayerMask.NameToLayer("EnemyPath");
            ribbon.AddComponent<MeshCollider>().sharedMesh = ribbon.GetComponent<MeshFilter>().sharedMesh;
            var gameplay = Group("Gameplay", map.transform);
            var waypoints = Group("Waypoints", gameplay);
            for (int i = 0; i < route.Count; i++)
                Group("WP_" + i.ToString("00"), waypoints).localPosition = route[i];
            var portal = Instance(Portal(), gameplay, route[0]);
            portal.name = "EnemyPortal";
            portal.transform.localRotation = Quaternion.Euler(0, 90, 0);
            var castle = Instance(Castle(), gameplay, route[route.Count - 1]);
            castle.name = "Castle";
            castle.transform.localRotation = Quaternion.LookRotation(route[route.Count - 1] - route[route.Count - 2], Vector3.up);
            Populate(environment);
            ValidateMap(map);
            var prefab = PrefabUtility.SaveAsPrefabAsset(map, Prefabs + MapName + ".prefab");
            Object.DestroyImmediate(map);
            map = null;
            if (existing != null) Undo.DestroyObjectImmediate(existing);
            var installed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(installed, "Generate Emerald Forest");
            foreach (var root in scene.GetRootGameObjects())
            {
                if (IsVerifiedTestPrimitive(root)) Undo.DestroyObjectImmediate(root);
            }
            RemoveLegacyBuildSpots();
            ConfigureLighting();
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = installed;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
            Validate();
            Debug.Log("Emerald Forest generated and saved. See " + Report);
        }
        finally
        {
            if (map != null) Object.DestroyImmediate(map);
        }
    }

    [MenuItem("Tools/ExpeditionDefenders/Emerald Forest/Validate Saved Battlefield")]
    public static void Validate()
    {
        var map = SceneManager.GetActiveScene().GetRootGameObjects().Single(x => x.name == MapName);
        route = MakeRoute();
        ValidateMap(map);
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            ValidateReferences(root);
        var rig = GameObject.Find("CameraRig");
        var camera = Camera.main;
        Require(rig != null && camera != null && camera.transform.IsChildOf(rig.transform), "Camera hierarchy");
        var controller = rig.GetComponents<Component>().Single(x => x != null && x.GetType().Name == "CameraController");
        var serialized = new SerializedObject(controller);
        Require(serialized.FindProperty("targetCamera").objectReferenceValue == camera, "CameraController targetCamera");
        foreach (var assetPath in AssetDatabase.FindAssets("t:Prefab", new[] { Prefabs }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var contents = PrefabUtility.LoadPrefabContents(assetPath);
            try { ValidateReferences(contents); }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
        float length = 0;
        for (int i = 1; i < route.Count; i++) length += Vector3.Distance(route[i - 1], route[i]);
        Require(length >= 100 && length <= 130, "Path length between 100 and 130");
        File.WriteAllText(Report,
            "PASS — Emerald Forest structural validation\n" +
            "Scene " + SceneManager.GetActiveScene().path + "\n" +
            "Waypoints " + route.Count + "\nFree-form tower placement terrain\n" +
            "Path length " + length.ToString("F2") + " units\nPath width 3 units plus 0.2-unit shoulders\n" +
            "Ground 50 x 50 at Y=0, road at Y=0.025, waypoints Y=0\n" +
            "Layers Ground, EnemyPath, BuildObstacle and Tower checked.\n" +
            "Open grass area approximately " + MeasureOpenGrass(map).ToString("F0") + " square units.\n" +
            "Prefab contents loaded and checked for missing scripts, meshes and URP materials.\n" +
            "Road collider shares the visible ribbon mesh. Full width and corner samples checked.\n" +
            "Obstacle colliders, cosmetic vegetation and endpoint alignment checked.\n" +
            "Existing CameraRig, CameraController and targetCamera reference checked.\n" +
            "This report does not assert Play Mode or camera input testing.\n");
        Debug.Log(File.ReadAllText(Report));
    }

    [MenuItem("Tools/ExpeditionDefenders/Emerald Forest/Reload and Validate")]
    public static void ReloadAndValidate()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
            throw new InvalidOperationException("Save GameScene in Edit Mode before reloading.");
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Validate();
    }

    [MenuItem("Tools/ExpeditionDefenders/Emerald Forest/Capture Game View")]
    public static void CaptureGameView()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("Enter Play Mode to capture the Game View.");
        ScreenCapture.CaptureScreenshot("Library/EmeraldForestGameView.png");
    }

    [MenuItem("Tools/ExpeditionDefenders/Emerald Forest/Capture Overview")]
    public static void Capture()
    {
        var go = new GameObject("Emerald Forest Preview Camera", typeof(Camera));
        go.hideFlags = HideFlags.HideAndDontSave;
        var preview = go.GetComponent<Camera>();
        var rt = new RenderTexture(1600, 1200, 24);
        var previous = RenderTexture.active;
        try
        {
            preview.transform.position = new Vector3(23.4f, 34.8f, -34.2f);
            preview.transform.LookAt(new Vector3(0, 0, 0));
            preview.orthographic = true;
            preview.orthographicSize = 34;
            preview.backgroundColor = ColorHex("#B8D6D4");
            preview.clearFlags = CameraClearFlags.SolidColor;
            preview.nearClipPlane = .1f;
            preview.farClipPlane = 200;
            preview.targetTexture = rt;
            preview.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            preview.Render();
            RenderTexture.active = rt;
            var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            texture.Apply();
            File.WriteAllBytes("Library/EmeraldForestOverview.png", texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            Debug.Log("Saved Library/EmeraldForestOverview.png");
        }
        finally
        {
            RenderTexture.active = previous;
            preview.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
        }
    }

    static bool IsVerifiedTestPrimitive(GameObject go)
    {
        bool nameMatches = go.name == "TestGround" ||
            System.Text.RegularExpressions.Regex.IsMatch(go.name, "^Cube ?[123]$");
        return nameMatches && go.transform.childCount == 0 &&
            go.GetComponent<MeshFilter>() != null &&
            go.GetComponents<Component>().All(x => x is Transform || x is MeshFilter || x is MeshRenderer || x is Collider) &&
            AssetDatabase.GetAssetPath(go.GetComponent<MeshFilter>().sharedMesh) == "Library/unity default resources";
    }

    static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject Part(string name, Transform parent, Mesh mesh, string material,
        Vector3 position = default, Vector3 scale = default, Vector3 rotation = default)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale == default ? Vector3.one : scale;
        go.transform.localEulerAngles = rotation;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = Palette[material];
        return go;
    }

    static GameObject Piece(string name, Transform parent, string mesh, string material,
        Vector3 position, Vector3 scale, Vector3 rotation = default)
    {
        return Part(name, parent, Shapes[mesh], material, position, scale, rotation);
    }

    static Color ColorHex(string value)
    {
        ColorUtility.TryParseHtmlString(value, out var color);
        return color;
    }

    static void CreatePalette()
    {
        Palette.Clear();
        string[] names = { "Grass", "GrassLight", "GrassDark", "Soil", "Path", "Shoulder", "Leaf", "LeafLight",
            "LeafDark", "Bark", "Stone", "StoneLight", "StoneDark", "Roof", "RoofLight", "RoofDark",
            "Gold", "Door", "Portal", "Rune", "Mushroom", "Petal", "PetalPink", "Stem" };
        string[] colors = { "#79AD52", "#81B557", "#72A34B", "#78614B", "#CEAE7B", "#B69968",
            "#356B43", "#548E48", "#28513D", "#79543B", "#A4ADB8", "#D0D0BB", "#778997",
            "#477DC4", "#659CD8", "#315780", "#EBC66B", "#3B3F42", "#9362DB", "#CDA1FF",
            "#DA6D55", "#FFE6A1", "#D69AC8", "#527747" };
        for (int i = 0; i < names.Length; i++)
        {
            string path = Materials + names[i] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = ColorHex(colors[i]);
            material.SetFloat("_Smoothness", .12f);
            material.SetFloat("_Metallic", names[i] == "Gold" ? .25f : 0);
            if (names[i] == "Portal" || names[i] == "Rune")
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", material.color * (names[i] == "Portal" ? 1.3f : 1.8f));
            }
            EditorUtility.SetDirty(material);
            Palette[names[i]] = material;
        }
    }

    static void CreateShapes()
    {
        Shapes.Clear();
        Shapes["Box"] = SaveMesh("BevelledBlock", BevelledBlock());
        Shapes["Cylinder"] = SaveMesh("OctagonalColumn", Frustum(8, 1, 1));
        Shapes["Cone"] = SaveMesh("OctagonalRoof", Frustum(8, 1, .02f));
        Shapes["Roof"] = SaveMesh("HippedRoof", Frustum(4, 1, .05f, Mathf.PI / 4));
        Shapes["Crown"] = SaveMesh("FacetedCrown", Crown(9, 0));
        Shapes["Rock"] = SaveMesh("FacetedBoulder", Crown(7, 1));
        Shapes["Leaf"] = SaveMesh("LeafClump", Crown(7, 2));
        Shapes["Crystal"] = SaveMesh("Crystal", Crown(5, 3));
        Shapes["Blade"] = SaveMesh("GrassBlade", Blade());
        Shapes["PortalDisk"] = SaveMesh("PortalInterior", Disk(32));
        Shapes["Flag"] = SaveMesh("SwallowtailFlag", Flag());
    }

    static Mesh SaveMesh(string name, Mesh mesh)
    {
        mesh.name = name;
        string path = Art + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        existing.Clear();
        existing.vertices = mesh.vertices;
        existing.subMeshCount = mesh.subMeshCount;
        for (int i = 0; i < mesh.subMeshCount; i++)
            existing.SetTriangles(mesh.GetTriangles(i), i);
        existing.RecalculateNormals();
        existing.RecalculateBounds();
        existing.UploadMeshData(false);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    sealed class Geometry
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> triangles = new List<int>();
        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(a, b, c); Triangle(a, c, d);
        }
        public Mesh Mesh()
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    static Mesh Frustum(int sides, float bottom, float top, float offset = 0)
    {
        var g = new Geometry();
        for (int i = 0; i < sides; i++)
        {
            float a = offset + i * 2 * Mathf.PI / sides;
            float b = offset + (i + 1) * 2 * Mathf.PI / sides;
            Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * bottom;
            Vector3 q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * bottom;
            Vector3 r = new Vector3(Mathf.Cos(a) * top, 1, Mathf.Sin(a) * top);
            Vector3 s = new Vector3(Mathf.Cos(b) * top, 1, Mathf.Sin(b) * top);
            g.Quad(q, p, r, s);
            g.Triangle(Vector3.zero, p, q);
            g.Triangle(Vector3.up, s, r);
        }
        return g.Mesh();
    }

    static Mesh BevelledBlock()
    {
        var g = new Geometry();
        var rings = new List<Vector3[]>();
        float[] heights = { 0, .08f, .92f, 1 };
        float[] extents = { .44f, .5f, .5f, .44f };
        for (int j = 0; j < heights.Length; j++)
            rings.Add(new[] { new Vector3(-extents[j], heights[j], -extents[j]),
                new Vector3(-extents[j], heights[j], extents[j]),
                new Vector3(extents[j], heights[j], extents[j]),
                new Vector3(extents[j], heights[j], -extents[j]) });
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 4; i++)
                g.Quad(rings[j][i], rings[j][(i + 1) % 4], rings[j + 1][(i + 1) % 4], rings[j + 1][i]);
        g.Quad(rings[3][0], rings[3][1], rings[3][2], rings[3][3]);
        g.Quad(rings[0][3], rings[0][2], rings[0][1], rings[0][0]);
        return g.Mesh();
    }

    static Mesh Crown(int sides, int variant)
    {
        var g = new Geometry();
        var rings = new Vector3[4][];
        float[] height = { 0, .24f, .7f, 1 };
        float[] radius = { .45f, 1, .86f, .23f };
        for (int j = 0; j < 4; j++)
        {
            rings[j] = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides + j * .17f;
                float r = radius[j] * (1 + .1f * Mathf.Sin(i * 7.3f + j * 5.2f + variant));
                rings[j][i] = new Vector3(Mathf.Cos(a) * r, height[j], Mathf.Sin(a) * r);
            }
        }
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < sides; i++)
                g.Quad(rings[j][(i + 1) % sides], rings[j][i], rings[j + 1][i], rings[j + 1][(i + 1) % sides]);
        for (int i = 0; i < sides; i++)
        {
            g.Triangle(new Vector3(0, 1.08f, 0), rings[3][(i + 1) % sides], rings[3][i]);
            g.Triangle(Vector3.zero, rings[0][i], rings[0][(i + 1) % sides]);
        }
        return g.Mesh();
    }

    static Mesh Blade()
    {
        var g = new Geometry();
        Vector3 a = new Vector3(-.1f, 0, 0), b = new Vector3(.1f, 0, 0), c = new Vector3(.16f, 1, .1f);
        g.Triangle(a, c, b); g.Triangle(b, c, a);
        return g.Mesh();
    }

    static Mesh Disk(int sides)
    {
        var g = new Geometry();
        for (int i = 0; i < sides; i++)
        {
            float a = i * 2 * Mathf.PI / sides, b = (i + 1) * 2 * Mathf.PI / sides;
            var p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            var q = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
            g.Triangle(Vector3.zero, q, p); g.Triangle(Vector3.zero, p, q);
        }
        return g.Mesh();
    }

    static Mesh Flag()
    {
        var g = new Geometry();
        Vector3 a = Vector3.zero, b = new Vector3(1, -.05f, .1f), c = new Vector3(.7f, -.4f, .06f);
        Vector3 d = new Vector3(1, -.8f, .1f), e = new Vector3(0, -.75f, 0);
        g.Triangle(a, b, c); g.Triangle(a, c, e); g.Triangle(c, d, e);
        g.Triangle(c, b, a); g.Triangle(e, c, a); g.Triangle(e, d, c);
        return g.Mesh();
    }

    static List<Vector3> MakeRoute()
    {
        // Quadratic corner fillets keep the ribbon and movement polyline identical.
        var points = new List<Vector3> { new Vector3(Corners[0].x, 0, Corners[0].y) };
        for (int i = 1; i < Corners.Length - 1; i++)
        {
            var current = Corners[i];
            float trim = Mathf.Min(2.2f, Mathf.Min(Vector2.Distance(current, Corners[i - 1]),
                Vector2.Distance(current, Corners[i + 1])) * .3f);
            var entry = current + (Corners[i - 1] - current).normalized * trim;
            var exit = current + (Corners[i + 1] - current).normalized * trim;
            AddStraight(points, new Vector3(entry.x, 0, entry.y));
            for (int s = 1; s <= 8; s++)
            {
                float t = s / 8f;
                var p = (1 - t) * (1 - t) * entry + 2 * (1 - t) * t * current + t * t * exit;
                points.Add(new Vector3(p.x, 0, p.y));
            }
        }
        var last = Corners[Corners.Length - 1];
        AddStraight(points, new Vector3(last.x, 0, last.y));
        return points;
    }

    static void AddStraight(List<Vector3> points, Vector3 end)
    {
        var start = points[points.Count - 1];
        int count = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, end) / 2));
        for (int i = 1; i <= count; i++) points.Add(Vector3.Lerp(start, end, i / (float)count));
    }

    static Vector3 RouteNormal(int i)
    {
        var before = route[Mathf.Max(0, i - 1)];
        var after = route[Mathf.Min(route.Count - 1, i + 1)];
        return Vector3.Cross((after - before).normalized, Vector3.up);
    }

    static Mesh PathMesh()
    {
        var vertices = new List<Vector3>();
        var centers = new List<int>();
        var edges = new List<int>();
        float[] widths = { -1.7f, -1.5f, 1.5f, 1.7f };
        for (int i = 0; i < route.Count; i++)
            foreach (float width in widths) vertices.Add(route[i] + RouteNormal(i) * width);
        for (int i = 0; i < route.Count - 1; i++)
            for (int j = 0; j < 3; j++)
            {
                int a = i * 4 + j, b = (i + 1) * 4 + j;
                var indices = j == 1 ? centers : edges;
                indices.Add(a); indices.Add(b + 1); indices.Add(b);
                indices.Add(a); indices.Add(a + 1); indices.Add(b + 1);
            }
        var mesh = new Mesh { subMeshCount = 2 };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(centers, 0); mesh.SetTriangles(edges, 1);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }

    static void CreateGround(Transform parent)
    {
        var random = new System.Random(9371);
        var vertices = new List<Vector3>();
        var triangles = new[] { new List<int>(), new List<int>(), new List<int>() };
        const int cells = 40;
        for (int z = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++)
            {
                float px = -25 + x * 50f / cells;
                float pz = -25 + z * 50f / cells;
                if (x > 0 && x < cells && z > 0 && z < cells)
                {
                    px += ((float)random.NextDouble() - .5f) * .55f;
                    pz += ((float)random.NextDouble() - .5f) * .55f;
                }
                vertices.Add(new Vector3(px, 0, pz));
            }
        for (int z = 0; z < cells; z++)
            for (int x = 0; x < cells; x++)
            {
                int a = z * (cells + 1) + x, b = a + cells + 1;
                var indices = triangles[random.Next(0, 10) < 7 ? 0 : random.Next(1, 3)];
                indices.Add(a); indices.Add(b); indices.Add(a + 1);
                indices.Add(a + 1); indices.Add(b); indices.Add(b + 1);
            }
        var mesh = new Mesh { subMeshCount = 3 };
        mesh.SetVertices(vertices);
        for (int i = 0; i < 3; i++) mesh.SetTriangles(triangles[i], i);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var ground = Part("Meadow", parent, SaveMesh("Meadow", mesh), "Grass");
        ground.GetComponent<MeshRenderer>().sharedMaterials =
            new[] { Palette["Grass"], Palette["GrassLight"], Palette["GrassDark"] };
        ground.layer = LayerMask.NameToLayer("Ground");
        ground.AddComponent<MeshCollider>().sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;
        Piece("Earth Plinth", parent, "Box", "Soil", new Vector3(0, -1.4f, 0), new Vector3(50, 1.3f, 50));
    }

    static int EnsureLayer(string name)
    {
        int existing = LayerMask.NameToLayer(name);
        if (existing >= 0) return existing;
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = settings.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            if (!string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) continue;
            layers.GetArrayElementAtIndex(i).stringValue = name;
            settings.ApplyModifiedProperties();
            return i;
        }
        throw new InvalidOperationException("No free user layer for " + name);
    }

    static void RemoveLegacyBuildSpots()
    {
        // Remove the retired generated asset only after its map instances have been replaced.
        string path = Prefabs + "BuildSpot.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            AssetDatabase.DeleteAsset(path);
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = settings.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == "BuildSpot")
                layers.GetArrayElementAtIndex(i).stringValue = "";
        settings.ApplyModifiedProperties();
    }

    static void AddObstacleCollider(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>())
            t.gameObject.layer = LayerMask.NameToLayer("BuildObstacle");
        var renderers = root.GetComponentsInChildren<MeshRenderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        var collider = root.AddComponent<BoxCollider>();
        collider.center = root.transform.InverseTransformPoint(bounds.center);
        collider.size = bounds.size;
        collider.isTrigger = true;
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject Instance(GameObject prefab, Transform parent, Vector3 position)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.localPosition = position;
        return instance;
    }

    static GameObject Castle()
    {
        var root = new GameObject("Castle");
        var t = root.transform;
        Group("CastleTarget", t);
        // Entrance lies at the origin. The keep extends away from the incoming route.
        Piece("Courtyard Foundation", t, "Box", "StoneDark", new Vector3(0, -.02f, 2.7f), new Vector3(7.6f, .28f, 6));
        Piece("Courtyard", t, "Box", "Stone", new Vector3(0, .26f, 2.7f), new Vector3(7.2f, .12f, 5.7f));
        Piece("Entrance Step", t, "Box", "StoneLight", new Vector3(0, 0, .4f), new Vector3(2.1f, .16f, 1.2f));
        Piece("Gate Left", t, "Box", "StoneLight", new Vector3(-2, .2f, 1.1f), new Vector3(2, 2.35f, .7f));
        Piece("Gate Right", t, "Box", "StoneLight", new Vector3(2, .2f, 1.1f), new Vector3(2, 2.35f, .7f));
        Piece("Gate Lintel", t, "Box", "StoneLight", new Vector3(0, 2.1f, 1.1f), new Vector3(2.2f, .5f, .8f));
        for (int i = -3; i <= 3; i++)
            Piece("Gate Merlon " + i, t, "Box", "StoneLight", new Vector3(i, 2.6f, 1.1f), new Vector3(.5f, .5f, .8f));
        Piece("Keep", t, "Box", "StoneLight", new Vector3(0, .3f, 3.7f), new Vector3(3.3f, 3.2f, 2.7f));
        Piece("Keep Cornice", t, "Box", "Stone", new Vector3(0, 3.3f, 3.7f), new Vector3(3.5f, .26f, 2.9f));
        Piece("Keep Roof", t, "Roof", "Roof", new Vector3(0, 3.55f, 3.7f), new Vector3(2.8f, 1.7f, 2.4f));
        for (int side = -1; side <= 1; side += 2)
        {
            Piece("Side Wall " + side, t, "Box", "Stone", new Vector3(side * 3, .3f, 3.5f), new Vector3(.55f, 1.7f, 3.5f));
            for (int n = 0; n < 4; n++)
                Piece("Wall Merlon " + side + "_" + n, t, "Box", "StoneLight",
                    new Vector3(side * 3, 2, 2 + n), new Vector3(.7f, .4f, .55f));
            CastleTower(t, new Vector3(side * 3, .1f, 1.1f), "Gate Tower " + side, 3.3f);
            CastleTower(t, new Vector3(side * 2.6f, .1f, 5.1f), "Rear Tower " + side, 4);
        }
        Piece("Door Recess", t, "Box", "Door", new Vector3(0, .38f, 2.3f), new Vector3(1.3f, 1.8f, .05f));
        for (int i = -1; i <= 1; i += 2)
            Piece("Keep Window " + i, t, "Box", "RoofDark", new Vector3(i * .9f, 2.4f, 2.32f), new Vector3(.35f, .65f, .08f));
        Piece("Heraldry", t, "Flag", "RoofLight", new Vector3(-.35f, 2.45f, .65f), new Vector3(.7f, .7f, 1));
        AddObstacleCollider(root);
        return SavePrefab(root, "Castle");
    }

    static void CastleTower(Transform parent, Vector3 position, string name, float height)
    {
        var t = Group(name, parent);
        t.localPosition = position;
        Piece("Foot", t, "Cylinder", "StoneDark", Vector3.zero, new Vector3(1.05f, .4f, 1.05f));
        Piece("Masonry", t, "Cylinder", "StoneLight", new Vector3(0, .35f, 0), new Vector3(.83f, height, .83f));
        for (int j = 0; j < 3; j++)
            Piece("Stone Band " + j, t, "Cylinder", "Stone", new Vector3(0, .8f + j * .9f, 0), new Vector3(.86f, .12f, .86f));
        Piece("Roof Rim", t, "Cylinder", "RoofDark", new Vector3(0, height + .35f, 0), new Vector3(1.07f, .16f, 1.07f));
        Piece("Blue Spire", t, "Cone", "Roof", new Vector3(0, height + .51f, 0), new Vector3(1.12f, 1.7f, 1.12f));
        Piece("Finial", t, "Crystal", "Gold", new Vector3(0, height + 2.12f, 0), new Vector3(.12f, .4f, .12f));
        Piece("Flagstaff", t, "Cylinder", "Bark", new Vector3(0, height + 2.35f, 0), new Vector3(.04f, .9f, .04f));
        Piece("Banner", t, "Flag", "RoofLight", new Vector3(.04f, height + 3.15f, 0), new Vector3(.8f, .7f, 1));
        Piece("Arrow Slit", t, "Box", "Door", new Vector3(0, height - .5f, -.82f), new Vector3(.19f, .7f, .06f));
    }

    static GameObject Portal()
    {
        var root = new GameObject("EnemyPortal");
        var t = root.transform;
        Group("EnemySpawnPoint", t);
        Piece("Stone Dais", t, "Cylinder", "StoneDark", new Vector3(0, -.05f, 0), new Vector3(2.1f, .18f, 1.2f));
        for (int i = 0; i < 11; i++)
        {
            float a = i * Mathf.PI / 10;
            var position = new Vector3(Mathf.Cos(a) * 1.55f, .8f + Mathf.Sin(a) * 2.05f, 0);
            Piece("Arch Stone " + i.ToString("00"), t, "Box", i % 3 == 0 ? "StoneLight" : "Stone",
                position, new Vector3(.64f, .62f, .65f), new Vector3(0, 0, a * Mathf.Rad2Deg - 90));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Piece("Arch Foot " + side, t, "Box", "StoneDark", new Vector3(side * 1.55f, .12f, 0), new Vector3(.9f, .6f, 1));
            Piece("Rune " + side, t, "Crystal", "Rune", new Vector3(side * 1.55f, .75f, -.35f), new Vector3(.15f, .48f, .08f));
        }
        Piece("Magic Veil", t, "PortalDisk", "Portal", new Vector3(0, 1.38f, 0), new Vector3(1.3f, 1.35f, 1));
        Piece("Inner Light", t, "PortalDisk", "Rune", new Vector3(0, 1.38f, -.015f), new Vector3(.85f, 1, 1));
        var sparks = Group("Arcane Motes", t).gameObject.AddComponent<ParticleSystem>();
        sparks.transform.localPosition = new Vector3(0, 1.3f, 0);
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        sparks.useAutoRandomSeed = false;
        sparks.randomSeed = 527;
        var main = sparks.main;
        main.loop = true; main.duration = 4; main.startLifetime = 2.2f;
        main.startSpeed = .18f; main.startSize = .07f; main.maxParticles = 32;
        main.startColor = ColorHex("#D6B7FF");
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = sparks.emission; emission.rateOverTime = 8;
        var shape = sparks.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 1.1f;
        var velocity = sparks.velocityOverLifetime; velocity.enabled = true;
        velocity.y = .35f;
        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = Shapes["Crystal"];
        renderer.sharedMaterial = Palette["Rune"];
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        AddObstacleCollider(root);
        return SavePrefab(root, "EnemyPortal");
    }

    static GameObject Tree(int variation)
    {
        var root = new GameObject("Tree_" + (variation + 1).ToString("00"));
        var t = root.transform;
        float height = 1.8f + variation * .25f;
        Piece("Trunk", t, "Cylinder", "Bark", Vector3.zero, new Vector3(.22f, height, .25f));
        for (int i = 0; i < 3; i++)
        {
            float a = (i * 120 + variation * 40) * Mathf.Deg2Rad;
            Piece("Root " + i, t, "Cone", "Bark", new Vector3(Mathf.Cos(a) * .17f, 0, Mathf.Sin(a) * .17f),
                new Vector3(.25f, .8f, .2f), new Vector3(18, -a * Mathf.Rad2Deg, 0));
        }
        if (variation == 2)
        {
            for (int i = 0; i < 3; i++)
                Piece("Evergreen Tier " + i, t, "Cone", i == 1 ? "Leaf" : "LeafLight",
                    new Vector3(0, 1.1f + i * .85f, 0), new Vector3(1.5f - i * .32f, 1.8f, 1.5f - i * .32f));
        }
        else
        {
            Piece("Canopy", t, "Crown", "Leaf", new Vector3(0, height - .6f, 0), new Vector3(1.65f, 2, 1.5f));
            Piece("Sunlit Crown", t, "Crown", "LeafLight", new Vector3(.65f, height + .15f, .08f), new Vector3(.95f, 1.5f, 1));
            Piece("Low Crown", t, "Crown", "LeafDark", new Vector3(-.7f, height - .65f, -.05f), new Vector3(1.1f, 1.5f, 1.1f));
        }
        AddObstacleCollider(root);
        return SavePrefab(root, root.name);
    }

    static GameObject Decoration(string type, int variant)
    {
        string name = type + "_" + (variant + 1).ToString("00");
        var root = new GameObject(name);
        var t = root.transform;
        if (type == "Rock")
        {
            Piece("Boulder", t, "Rock", "Stone", Vector3.zero, new Vector3(.8f + variant * .2f, .8f + variant * .3f, .65f));
            Piece("Moss", t, "Leaf", "GrassDark", new Vector3(-.12f, .65f + variant * .23f, .08f), new Vector3(.5f, .15f, .4f));
        }
        if (type == "Bush")
        {
            for (int i = 0; i < 3; i++)
                Piece("Foliage " + i, t, "Leaf", i == 1 ? "LeafLight" : "Leaf",
                    new Vector3((i - 1) * .4f, 0, (i % 2) * .2f), new Vector3(.6f, .65f + variant * .15f, .55f));
        }
        if (type == "Mushrooms")
        {
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(i * .3f, 0, i % 2 * .3f);
                float h = .28f + i * .12f;
                Piece("Stem " + i, t, "Cylinder", "StoneLight", p, new Vector3(.08f, h, .08f));
                Piece("Cap " + i, t, "Cone", variant == 0 ? "Mushroom" : "Gold", p + Vector3.up * h, new Vector3(.23f, .16f, .23f));
                Piece("Cap Spot " + i, t, "Rock", "StoneLight", p + new Vector3(.06f, h + .1f, -.04f), new Vector3(.05f, .025f, .05f));
            }
        }
        if (type == "Flowers")
        {
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(i % 2 * .3f, 0, i / 2 * .3f);
                float h = .28f + i % 3 * .09f;
                Piece("Stem " + i, t, "Cylinder", "Stem", p, new Vector3(.025f, h, .025f));
                for (int j = 0; j < 5; j++)
                {
                    float a = j * 72 * Mathf.Deg2Rad;
                    Piece("Petal " + i + "_" + j, t, "Leaf", variant == 0 ? "Petal" : "PetalPink",
                        p + new Vector3(Mathf.Cos(a) * .1f, h, Mathf.Sin(a) * .1f), new Vector3(.09f, .06f, .09f));
                }
                Piece("Pollen " + i, t, "Rock", "Gold", p + Vector3.up * (h + .03f), new Vector3(.05f, .06f, .05f));
            }
        }
        if (type == "GrassPatch")
        {
            for (int i = 0; i < 7; i++)
                Piece("Blade " + i, t, "Blade", variant == 0 ? "GrassLight" : "LeafLight",
                    new Vector3(Mathf.Sin(i * 4) * .23f, 0, Mathf.Cos(i * 4) * .23f),
                    new Vector3(1, .25f + i % 3 * .12f, 1), new Vector3(0, i * 71, 0));
        }
        if (type == "Rock") AddObstacleCollider(root);
        else
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        return SavePrefab(root, name);
    }

    static void Populate(Transform environment)
    {
        var trees = Group("Trees", environment);
        var rocks = Group("Rocks", environment);
        var vegetation = Group("Vegetation", environment);
        var treePrefabs = Enumerable.Range(0, 3).Select(Tree).ToArray();
        var rockPrefabs = Enumerable.Range(0, 2).Select(i => Decoration("Rock", i)).ToArray();
        var bushPrefabs = Enumerable.Range(0, 2).Select(i => Decoration("Bush", i)).ToArray();
        var mushrooms = Enumerable.Range(0, 2).Select(i => Decoration("Mushrooms", i)).ToArray();
        var flowers = Enumerable.Range(0, 2).Select(i => Decoration("Flowers", i)).ToArray();
        var grass = Enumerable.Range(0, 2).Select(i => Decoration("GrassPatch", i)).ToArray();
        var random = new System.Random(73421);
        var occupied = new List<Vector3>();
        for (int i = 0; i < 500; i++)
        {
            var p = new Vector3((float)random.NextDouble() * 46 - 23, 0, (float)random.NextDouble() * 46 - 23);
            bool outer = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > 18;
            if (!Clear(p, outer ? 4.1f : 4.7f) || occupied.Any(x => Vector3.Distance(x, p) < 3.4f)) continue;
            if (!outer) continue;
            var tree = Instance(treePrefabs[random.Next(3)], trees, p);
            float scale = outer ? .9f + (float)random.NextDouble() * .28f : .65f;
            tree.transform.localScale = Vector3.one * scale;
            tree.transform.localEulerAngles = new Vector3(0, random.Next(360), 0);
            occupied.Add(p);
        }
        for (int i = 0; i < 500; i++)
        {
            var p = new Vector3((float)random.NextDouble() * 47 - 23.5f, 0, (float)random.NextDouble() * 47 - 23.5f);
            if (!Clear(p, 2.8f) || occupied.Any(x => Vector3.Distance(x, p) < 1.2f)) continue;
            // Large scenery stays around the perimeter. Interior flowers and grass are cosmetic.
            if (i < 85 && Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < 18) continue;
            GameObject[] variants = i < 40 ? rockPrefabs : i < 85 ? bushPrefabs : i < 145 ? mushrooms : i < 230 ? flowers : grass;
            var go = Instance(variants[random.Next(variants.Length)], i < 40 ? rocks : vegetation, p);
            go.transform.localEulerAngles = new Vector3(0, random.Next(360), 0);
            go.transform.localScale = Vector3.one * (.7f + (float)random.NextDouble() * .45f);
        }
    }

    static bool Clear(Vector3 p, float routeClearance)
    {
        if (DistanceToRoute(p) < routeClearance) return false;
        if (Vector3.Distance(p, route[0]) < 4) return false;
        var castle = route[route.Count - 1];
        if (Mathf.Abs(p.x - castle.x) < 7 && p.z > castle.z - 3.5f) return false;
        return true;
    }

    static float DistanceToRoute(Vector3 position)
    {
        float result = float.PositiveInfinity;
        position.y = 0;
        for (int i = 1; i < route.Count; i++)
        {
            var a = route[i - 1]; var delta = route[i] - a;
            var closest = a + delta * Mathf.Clamp01(Vector3.Dot(position - a, delta) / delta.sqrMagnitude);
            result = Mathf.Min(result, Vector3.Distance(position, closest));
        }
        return result;
    }

    static void ConfigureLighting()
    {
        var light = GameObject.Find("Directional Light").GetComponent<Light>();
        light.color = ColorHex("#FFF0D6");
        light.intensity = 1.35f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = .65f;
        light.transform.rotation = Quaternion.Euler(48, -35, 0);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ColorHex("#B2CCE0");
        RenderSettings.ambientEquatorColor = ColorHex("#A6BB91");
        RenderSettings.ambientGroundColor = ColorHex("#697864");
        RenderSettings.fog = false;
        // Use a dedicated profile so project template settings retain their references.
        string path = Art + "EmeraldForestVolume.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }
        if (!profile.TryGet<ColorAdjustments>(out var color))
        {
            color = profile.Add<ColorAdjustments>();
            AssetDatabase.AddObjectToAsset(color, profile);
        }
        color.saturation.Override(4);
        color.contrast.Override(3);
        EditorUtility.SetDirty(color);
        EditorUtility.SetDirty(profile);
        var volume = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).FirstOrDefault(x => x.isGlobal);
        if (volume != null) volume.sharedProfile = profile;
    }

    static void ValidateReferences(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "No missing scripts on " + t.name);
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            Require(filter.sharedMesh != null, "Mesh on " + filter.name);
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var material in renderer.sharedMaterials)
                Require(material != null && material.shader != null &&
                    material.shader.name.StartsWith("Universal Render Pipeline/"), "URP material on " + renderer.name);
        }
        foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            Require(collider.gameObject.layer == LayerMask.NameToLayer("Ground") ||
                collider.gameObject.layer == LayerMask.NameToLayer("EnemyPath") ||
                collider.gameObject.layer == LayerMask.NameToLayer("BuildObstacle"), "Environment collision layer");
    }

    static void ValidateMap(GameObject map)
    {
        ValidateReferences(map);
        var points = map.transform.Find("Gameplay/Waypoints");
        Require(points != null && points.childCount == route.Count, "Waypoint count");
        for (int i = 0; i < route.Count; i++)
        {
            var point = points.GetChild(i);
            Require(point.name == "WP_" + i.ToString("00") && Vector3.Distance(point.localPosition, route[i]) < .001f, "Waypoint order and path center");
            Require(Mathf.Abs(point.position.y) < .001f, "Waypoint ground level");
        }
        var start = map.transform.Find("Gameplay/EnemyPortal/EnemySpawnPoint");
        var finish = map.transform.Find("Gameplay/Castle/CastleTarget");
        Require(start != null && Vector3.Distance(start.position, points.GetChild(0).position) < .001f, "Spawn alignment");
        Require(finish != null && Vector3.Distance(finish.position, points.GetChild(points.childCount - 1).position) < .001f, "Castle entrance alignment");
        var path = map.transform.Find("Environment/Path/Dirt Ribbon").GetComponent<MeshFilter>().sharedMesh;
        Require(path.subMeshCount == 2 && path.vertexCount == route.Count * 4, "Continuous path ribbon");
        Require(path.normals.All(x => x.y > .99f), "Upward path faces");
        ValidatePlacementSurfaces(map, path);
    }

    static void ValidatePlacementSurfaces(GameObject map, Mesh path)
    {
        foreach (string name in new[] { "Ground", "EnemyPath", "BuildObstacle", "Tower" })
            Require(LayerMask.NameToLayer(name) >= 8, "User layer " + name);
        var ground = map.transform.Find("Environment/Ground/Meadow").GetComponent<MeshCollider>();
        Require(ground != null && ground.gameObject.layer == LayerMask.NameToLayer("Ground"), "Ground collider and layer");
        Require(ground.sharedMesh.vertices.All(x => Mathf.Abs(x.y) < .0001f), "Flat building terrain at Y=0");
        var road = map.transform.Find("Environment/Path/Dirt Ribbon").GetComponent<MeshCollider>();
        Require(road != null && road.sharedMesh == path &&
            road.gameObject.layer == LayerMask.NameToLayer("EnemyPath"), "Visible road and collider share geometry");
        var vertices = path.vertices;
        int checkedSamples = 0;
        // Direct collider raycasts avoid query settings and other objects masking the road.
        // Every segment is tested across both shoulders and the full dirt width.
        Physics.SyncTransforms();
        for (int i = 0; i < route.Count - 1; i++)
            for (int step = 0; step <= 4; step++)
                for (int lateral = 0; lateral <= 8; lateral++)
                {
                    float t = step / 4f;
                    var left = Vector3.Lerp(vertices[i * 4], vertices[(i + 1) * 4], t);
                    var right = Vector3.Lerp(vertices[i * 4 + 3], vertices[(i + 1) * 4 + 3], t);
                    var local = Vector3.Lerp(left, right, .001f + .998f * lateral / 8f);
                    var position = road.transform.TransformPoint(local);
                    Require(road.Raycast(new Ray(position + Vector3.up * 2, Vector3.down), out _, 4), "Continuous road coverage");
                    checkedSamples++;
                }
        foreach (var t in map.GetComponentsInChildren<Transform>())
        {
            bool physical = t.name.StartsWith("Tree_") || t.name.StartsWith("Rock_") ||
                t.name == "Castle" || t.name == "EnemyPortal";
            if (physical)
                Require(t.GetComponent<BoxCollider>() != null &&
                    t.gameObject.layer == LayerMask.NameToLayer("BuildObstacle"), "Obstacle collider " + t.name);
            bool cosmetic = t.name.StartsWith("GrassPatch_") || t.name.StartsWith("Flowers_") ||
                t.name.StartsWith("Mushrooms_") || t.name.StartsWith("Bush_");
            if (cosmetic)
                Require(t.GetComponentsInChildren<Collider>().Length == 0, "Cosmetic vegetation permits building");
        }
        float openArea = MeasureOpenGrass(map);
        // A generous art acceptance target within the 2500-square-unit map.
        Require(openArea >= 1400, "At least 1400 square units of unobstructed grass");
        Debug.Log("Road coverage samples " + checkedSamples + ". Open grass approximately " + openArea.ToString("F0") + " square units.");
    }

    static float MeasureOpenGrass(GameObject map)
    {
        var blockers = map.GetComponentsInChildren<Collider>().Where(x =>
            x.gameObject.layer == LayerMask.NameToLayer("EnemyPath") ||
            x.gameObject.layer == LayerMask.NameToLayer("BuildObstacle")).ToArray();
        int clear = 0;
        // Editor-only area estimate. This does not validate any future tower footprint.
        for (float z = -24.5f; z < 25; z++)
            for (float x = -24.5f; x < 25; x++)
            {
                var position = map.transform.TransformPoint(new Vector3(x, 12, z));
                var ray = new Ray(position, Vector3.down);
                if (!blockers.Any(collider => collider.Raycast(ray, out _, 24))) clear++;
            }
        return clear;
    }

    static void Require(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("Emerald Forest validation failed — " + description);
    }
}
