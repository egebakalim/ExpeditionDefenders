using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Passive presentation only: no gameplay components, colliders, route or expedition generator.
static class MainMenuDioramaBuilder
{
    static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/EmeraldForest/" + name + ".mat");
    public static void Build()
    {
        var camera = new GameObject("Main Menu Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData)).GetComponent<Camera>(); camera.tag = "MainCamera";
        camera.transform.position = new Vector3(14, 14, -20); camera.transform.LookAt(new Vector3(-3.5f, 0, 0)); camera.orthographic = true; camera.orthographicSize = 12; camera.backgroundColor = new Color(.025f, .055f, .045f); camera.clearFlags = CameraClearFlags.SolidColor;
        var sun = new GameObject("Menu Sun", typeof(Light)).GetComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(48, -32, 0); sun.color = new Color(1, .87f, .64f); sun.intensity = 1.15f; sun.shadows = LightShadows.Soft;
        RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.42f, .55f, .47f); RenderSettings.ambientEquatorColor = new Color(.24f, .34f, .28f); RenderSettings.ambientGroundColor = new Color(.09f, .16f, .12f); RenderSettings.fog = false;
        var root = new GameObject("Menu Diorama").transform; root.position = new Vector3(4, 0, 0);
        var island = new GameObject("Floating Meadow", typeof(MeshFilter), typeof(MeshRenderer)); island.transform.SetParent(root, false); island.layer = 2;
        var mesh = Island(); string path = "Assets/_Project/Art/UI/MenuIsland.asset"; var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; } else AssetDatabase.CreateAsset(mesh, path);
        island.GetComponent<MeshFilter>().sharedMesh = mesh; island.GetComponent<MeshRenderer>().sharedMaterials = new[] { Material("Grass"), Material("StoneDark") };
        Prop("Castle", root, new Vector3(2.5f, 0, 2), .75f, 180); Prop("EnemyPortal", root, new Vector3(-5.5f, 0, -2), .65f, 70);
        var pathObject = GameObject.CreatePrimitive(PrimitiveType.Cube); pathObject.name = "Menu Trail"; pathObject.transform.SetParent(root, false); pathObject.transform.localPosition = new Vector3(-1, .015f, .1f); pathObject.transform.localScale = new Vector3(9, .025f, 1.3f); pathObject.transform.localRotation = Quaternion.Euler(0, -26, 0); pathObject.GetComponent<Renderer>().sharedMaterial = Material("Path"); Object.DestroyImmediate(pathObject.GetComponent<Collider>()); pathObject.layer = 2;
        Prop("Tree_01", root, new Vector3(-5, 0, 2), 1.05f, 15); Prop("Tree_02", root, new Vector3(-3, 0, 4), .95f, -20); Prop("Tree_03", root, new Vector3(5, 0, -1), 1, 75); Prop("Tree_02", root, new Vector3(3, 0, -4), .8f, 90); Prop("Tree_01", root, new Vector3(5, 0, 3), .7f, 180);
        Prop("Rock_01", root, new Vector3(-4, 0, -4), .9f, 10); Prop("Rock_02", root, new Vector3(1, 0, 5), 1.05f, 80);
        for (int i = 0; i < 9; i++) { float angle = i * 2.4f; Prop(i % 2 == 0 ? "Flowers_01" : "GrassPatch_02", root, new Vector3(Mathf.Cos(angle) * (3 + i % 3), .01f, Mathf.Sin(angle) * (3 + i % 3)), .8f, i * 43); }
        var tower = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Towers/Tower_Archer.prefab"); var visual = tower.transform.Find("Visual");
        if (visual != null) { var art = Object.Instantiate(visual.gameObject, root); art.name = "Archer Watchtower Artwork"; art.transform.localPosition = new Vector3(-1.8f, 0, -3.1f); art.transform.localScale *= .9f; Strip(art); }
    }
    static void Prop(string name, Transform parent, Vector3 position, float scale, float angle)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/EmeraldForest/" + name + ".prefab");
        if (prefab == null) throw new System.Exception("Missing existing menu scenery: " + name);
        var art = Object.Instantiate(prefab, parent); art.name = name; art.transform.localPosition = position; art.transform.localRotation = Quaternion.Euler(0, angle, 0); art.transform.localScale *= scale; Strip(art);
    }
    static void Strip(GameObject art)
    {
        foreach (var behaviour in art.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(behaviour);
        foreach (var collider in art.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        foreach (var t in art.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
    }
    static Mesh Island()
    {
        var vertices = new List<Vector3>(); var top = new List<int>(); var sides = new List<int>();
        for (int i = 0; i < 14; i++)
        {
            float a = i * Mathf.PI * 2 / 14, b = (i + 1) * Mathf.PI * 2 / 14;
            var p = new Vector3(Mathf.Cos(a) * 8, 0, Mathf.Sin(a) * 6.5f); var q = new Vector3(Mathf.Cos(b) * 8, 0, Mathf.Sin(b) * 6.5f);
            int n = vertices.Count; vertices.Add(Vector3.zero); vertices.Add(q); vertices.Add(p); top.AddRange(new[] { n, n + 1, n + 2 });
            n = vertices.Count; vertices.Add(p); vertices.Add(q); vertices.Add(new Vector3(q.x * .68f, -2.3f, q.z * .68f)); vertices.Add(new Vector3(p.x * .68f, -2.3f, p.z * .68f)); sides.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }
        var mesh = new Mesh { name = "Menu Island" }; mesh.SetVertices(vertices); mesh.subMeshCount = 2; mesh.SetTriangles(top, 0); mesh.SetTriangles(sides, 1); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }
}
