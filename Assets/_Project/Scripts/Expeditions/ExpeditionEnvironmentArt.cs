using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Once-per-expedition visual construction. It does not choose gameplay obstacle positions or consume their RNG.
public static class ExpeditionEnvironmentArt
{
    public const int ThemeSalt = 0x28E31A57;
    private const int ObstacleArtSalt = 0x317D426B;
    private const int DecorationSalt = 0x6A15C873;
    private const int FramingSalt = 0x149E3C25;

    public static EnvironmentTheme SelectTheme(int seed, EnvironmentTheme[] themes, EnvironmentTheme forced)
    {
        if (forced != null) return forced;
        if (themes == null || themes.Length == 0) return null;
        int start = new System.Random(unchecked(seed ^ ThemeSalt)).Next(themes.Length);
        for (int i = 0; i < themes.Length; i++)
            if (themes[(start + i) % themes.Length] != null) return themes[(start + i) % themes.Length];
        return null;
    }
    private static GameObject Pick(GameObject[] choices, System.Random random)
    { return choices == null || choices.Length == 0 ? null : choices[random.Next(choices.Length)]; }
    private static float Range(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    private static Transform Group(string name, Transform parent)
    { var go = new GameObject(name); go.layer = 2; go.transform.SetParent(parent, false); return go.transform; }

    public static void FitObstacle(GameObject box, EnvironmentTheme theme, int seed, int index, float width, float depth)
    {
        // Per-index art stream means optional/missing variants cannot shift any gameplay draws.
        var random = new System.Random(unchecked(seed ^ ObstacleArtSalt ^ (index * 7919)));
        var prefab = Pick(theme.BlockingVisuals, random);
        if (prefab == null) return; // Retain the visible, correctly-sized placeholder if optional art is absent.
        var filter = prefab.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null || prefab.GetComponent<MeshRenderer>() == null || prefab.GetComponentInChildren<Collider>(true) != null) return;
        var art = Object.Instantiate(prefab, box.transform);
        art.name = prefab.name;
        // The box keeps its original transform and collider. Fit world-space art inside that X/Z footprint.
        art.transform.localPosition = Vector3.zero; art.transform.localRotation = Quaternion.Euler(0, Range(random, 0, 360), 0);
        art.transform.localScale = Vector3.one;
        Bounds source = filter.sharedMesh.bounds;
        var rotation = Matrix4x4.Rotate(art.transform.localRotation);
        Vector3 size = source.size;
        Vector3 rotated = new Vector3(Mathf.Abs(rotation.m00) * size.x + Mathf.Abs(rotation.m02) * size.z,
            size.y, Mathf.Abs(rotation.m20) * size.x + Mathf.Abs(rotation.m22) * size.z);
        float fit = Mathf.Min(width / Mathf.Max(.01f, rotated.x), depth / Mathf.Max(.01f, rotated.z)) * .98f;
        Vector3 boxScale = box.transform.localScale;
        // Keep exactly the old world collider bounds, but remove parent nonuniform
        // scaling before rotating artwork; otherwise rotated trees could shear outside the footprint.
        box.GetComponent<BoxCollider>().size = boxScale;
        box.transform.localScale = Vector3.one;
        art.transform.localScale = Vector3.one * fit;
        art.transform.localPosition = new Vector3(0, -boxScale.y * .5f - source.min.y * fit, 0);
        box.GetComponent<Renderer>().enabled = false;
    }
    public static Mesh GroundMesh(int seed, float y, float variation)
    {
        const int count = 25;
        var vertices = new List<Vector3>(); var triangles = new List<int>(); var colors = new List<Color>();
        float shift = (seed & 65535) * .013f;
        for (int x = 0; x < count; x++) for (int z = 0; z < count; z++)
        {
            float x0 = -25 + x * 2, z0 = -25 + z * 2;
            Vector3 a = new Vector3(x0, y, z0), b = new Vector3(x0, y, z0 + 2), c = new Vector3(x0 + 2, y, z0 + 2), d = new Vector3(x0 + 2, y, z0);
            float broad = Mathf.PerlinNoise(x0 * .075f + shift, z0 * .075f + shift) * 2 - 1;
            Add(a, b, c, 1 + broad * variation); Add(a, c, d, 1 + broad * variation - variation * .22f);
        }
        void Add(Vector3 a, Vector3 b, Vector3 c, float value)
        { int n = vertices.Count; vertices.Add(a); vertices.Add(b); vertices.Add(c); for (int i = 0; i < 3; i++) { triangles.Add(n + i); colors.Add(new Color(value, value, value, 1)); } }
        var mesh = new Mesh { name = "ThemedGroundSurface" }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.SetColors(colors); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }
    public static float BoundaryHeight(float x, float z, float groundY)
    { return groundY - .35f - Mathf.Max(0, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - 25) * (3f / 17f); }
    public static Mesh BoundaryMesh(float y)
    {
        float[] grid = { -42, -38, -34, -30, -25, 25, 30, 34, 38, 42 };
        var vertices = new List<Vector3>(); var triangles = new List<int>(); var colors = new List<Color>();
        for (int i = 0; i < grid.Length - 1; i++) for (int j = 0; j < grid.Length - 1; j++)
        {
            if (i == 4 && j == 4) continue; // The buildable battlefield is separate, flat and higher.
            int n = vertices.Count;
            foreach (var p in new[] { new Vector2(grid[i], grid[j]), new Vector2(grid[i], grid[j + 1]), new Vector2(grid[i + 1], grid[j + 1]), new Vector2(grid[i + 1], grid[j]) })
            { vertices.Add(new Vector3(p.x, BoundaryHeight(p.x, p.y, y), p.y)); float tone = .94f + Mathf.Sin(i * 12.3f + j * 7.8f) * .06f; colors.Add(new Color(tone, tone, tone)); }
            triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }
        var mesh = new Mesh { name = "Nonbuildable Boundary Mesh" }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.SetColors(colors); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }
    public static void ShadeRoad(Mesh mesh, List<Rect> roads, EnvironmentTheme theme)
    {
        // Tessellate the existing non-overlapping union cells for a colored inner
        // shoulder. The union outline/area and all placement colliders are unchanged.
        var original = mesh.vertices;
        var edgeCounts = new Dictionary<(Vector3, Vector3), int>();
        (Vector3, Vector3) Edge(Vector3 a, Vector3 b) => a.x < b.x || (a.x == b.x && a.z < b.z) ? (a, b) : (b, a);
        for (int n = 0; n < original.Length; n += 4) for (int k = 0; k < 4; k++)
        { var edge = Edge(original[n + k], original[n + (k + 1) % 4]); edgeCounts.TryGetValue(edge, out int count); edgeCounts[edge] = count + 1; }
        var outline = new List<(Vector3, Vector3)>(); foreach (var pair in edgeCounts) if (pair.Value == 1) outline.Add(pair.Key);
        var vertices = new List<Vector3>(); var triangles = new List<int>(); var colors = new List<Color>(); var uvs = new List<Vector2>();
        for (int n = 0; n < original.Length; n += 4)
        {
            Vector3 min = original[n], max = original[n + 2]; int nx = Mathf.CeilToInt((max.x - min.x) / .4f), nz = Mathf.CeilToInt((max.z - min.z) / .4f);
            for (int ix = 0; ix < nx; ix++) for (int iz = 0; iz < nz; iz++)
            {
                float x0 = Mathf.Lerp(min.x, max.x, (float)ix / nx), x1 = Mathf.Lerp(min.x, max.x, (float)(ix + 1) / nx);
                float z0 = Mathf.Lerp(min.z, max.z, (float)iz / nz), z1 = Mathf.Lerp(min.z, max.z, (float)(iz + 1) / nz);
                int first = vertices.Count;
                foreach (var v in new[] { new Vector3(x0, min.y, z0), new Vector3(x0, min.y, z1), new Vector3(x1, min.y, z1), new Vector3(x1, min.y, z0) })
                {
                    vertices.Add(v); uvs.Add(new Vector2(v.x / 4, v.z / 4)); float distance = float.MaxValue;
                    foreach (var edge in outline)
                    { Vector3 delta = edge.Item2 - edge.Item1; float t = Mathf.Clamp01(Vector3.Dot(v - edge.Item1, delta) / delta.sqrMagnitude); distance = Mathf.Min(distance, Vector3.Distance(v, edge.Item1 + delta * t)); }
                    colors.Add(Color.Lerp(theme.RoadEdgeColor, Color.white, Mathf.Clamp01(distance / .25f)));
                }
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
        }
        mesh.Clear(); mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.RecalculateNormals(); mesh.RecalculateBounds();
    }
    public static void Surface(Transform parent, Mesh mesh, Material material, string name)
    {
        var go = Group(name, parent).gameObject;
        go.AddComponent<MeshFilter>().sharedMesh = mesh; var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }
    public static int Dress(Transform parent, EnvironmentTheme theme, int seed, float groundY,
        Vector3[] points, List<Rect> roads, List<Rect> obstacles, List<Mesh> ownedMeshes)
    {
        var random = new System.Random(unchecked(seed ^ DecorationSalt)); var instances = new List<CombineInstance>();
        Material material = null; int placed = 0;
        for (int attempt = 0; placed < theme.DecorationCount && attempt < theme.DecorationCount * 10; attempt++)
        {
            var prefab = Pick(theme.Decorations, random); float scale = Range(random, theme.DecorationScale.x, theme.DecorationScale.y);
            float yaw = Range(random, 0, 360); var pos = new Vector3(Range(random, -24.3f, 24.3f), groundY, Range(random, -24.3f, 24.3f));
            float radius = .45f * scale; var rect = new Rect(pos.x - radius, pos.z - radius, radius * 2, radius * 2);
            if (!Clear(rect, points, roads, obstacles, .45f)) continue;
            if (Add(prefab, pos, Quaternion.Euler(0, yaw, 0), scale, instances, ref material)) placed++;
        }
        Batch("Nonblocking Vegetation", parent, instances, material, ownedMeshes, false);
        random = new System.Random(unchecked(seed ^ FramingSalt)); instances.Clear(); material = null;
        for (int i = 0; i < theme.FramingCount; i++)
        {
            var prefab = Pick(theme.FramingVisuals, random); float along = Range(random, -34, 34), outer = Range(random, 29, 36);
            Vector3 pos = i % 4 == 0 ? new Vector3(-outer, groundY, along) : i % 4 == 1 ? new Vector3(outer, groundY, along) : i % 4 == 2 ? new Vector3(along, groundY, -outer) : new Vector3(along, groundY, outer);
            pos.y = BoundaryHeight(pos.x, pos.z, groundY);
            float scale = Range(random, theme.FramingScale.x, theme.FramingScale.y);
            // Complete visual bounds stay outside the battlefield, not just their pivots.
            var frameMesh = prefab != null ? prefab.GetComponent<MeshFilter>()?.sharedMesh : null;
            float inward = frameMesh != null ? new Vector2(frameMesh.bounds.extents.x, frameMesh.bounds.extents.z).magnitude * scale : 0;
            if ((Mathf.Abs(pos.x) > 25 + inward) || (Mathf.Abs(pos.z) > 25 + inward))
                Add(prefab, pos, Quaternion.Euler(0, Range(random, 0, 360), 0), scale, instances, ref material);
        }
        Batch("Exterior Framing", parent, instances, material, ownedMeshes, true);
        if (theme.EndpointDressing != null)
        {
            instances.Clear(); material = null;
            Add(theme.EndpointDressing, points[0] + new Vector3(0, groundY - points[0].y + .025f, 0), Quaternion.identity, 1, instances, ref material);
            Add(theme.EndpointDressing, points[points.Length - 1] + new Vector3(0, groundY - points[points.Length - 1].y + .025f, 0), Quaternion.identity, 1, instances, ref material);
            Batch("Endpoint Accents", parent, instances, material, ownedMeshes, false);
        }
        if (theme.Atmosphere != null)
        {
            var weather = Object.Instantiate(theme.Atmosphere, parent); weather.name = "Theme Atmosphere";
            weather.transform.localPosition = new Vector3(0, groundY + theme.AtmosphereHeight, 0); weather.useAutoRandomSeed = false; weather.randomSeed = unchecked((uint)(seed ^ DecorationSalt)); weather.Play(true);
        }
        return placed;
    }
    private static bool Add(GameObject prefab, Vector3 position, Quaternion rotation, float scale,
        List<CombineInstance> instances, ref Material material)
    {
        if (prefab == null) return false;
        var filter = prefab.GetComponent<MeshFilter>(); var renderer = prefab.GetComponent<MeshRenderer>();
        if (filter == null || filter.sharedMesh == null || renderer == null || prefab.GetComponent<Collider>() != null) return false;
        if (material != null && material != renderer.sharedMaterial) return false;
        material = renderer.sharedMaterial;
        instances.Add(new CombineInstance { mesh = filter.sharedMesh, transform = Matrix4x4.TRS(position, rotation, Vector3.one * scale) }); return true;
    }
    private static void Batch(string name, Transform parent, List<CombineInstance> instances, Material material, List<Mesh> owned, bool shadows)
    {
        if (instances.Count == 0 || material == null) return;
        var mesh = new Mesh { name = name + " Mesh", indexFormat = IndexFormat.UInt32 }; mesh.CombineMeshes(instances.ToArray(), true, true); owned.Add(mesh);
        Surface(parent, mesh, material, name); if (shadows) parent.Find(name).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
    }
    private static bool Clear(Rect candidate, Vector3[] points, List<Rect> roads, List<Rect> obstacles, float roadMargin)
    {
        foreach (Rect r in roads) if (Expand(r, roadMargin).Overlaps(candidate)) return false;
        foreach (Rect r in obstacles) if (Expand(r, .15f).Overlaps(candidate)) return false;
        for (int end = 0; end < 2; end++)
        {
            int i = end == 0 ? 0 : points.Length - 1;
            if (new Rect(points[i].x - 4.8f, points[i].z - 4.8f, 9.6f, 9.6f).Overlaps(candidate)) return false;
        }
        return true;
    }
    private static Rect Expand(Rect r, float padding) => Rect.MinMaxRect(r.xMin - padding, r.yMin - padding, r.xMax + padding, r.yMax + padding);
}
