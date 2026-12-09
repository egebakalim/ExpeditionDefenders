using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class TowerPolishBuilder
{
    const string Art = "Assets/_Project/Art/TowerPolish/";
    const string Mats = "Assets/_Project/Materials/TowerPolish/";
    const string Towers = "Assets/_Project/Prefabs/Towers/";
    const string Fx = "Assets/_Project/Prefabs/VFX/";
    static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    static readonly Dictionary<string, PooledCombatEffect> effects = new Dictionary<string, PooledCombatEffect>();

    [MenuItem("Tools/ExpeditionDefenders/Part 12.5/Build Tower Visuals")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Save GameScene in Edit Mode before building visuals.");
        if (SceneManager.GetActiveScene().path != "Assets/_Project/Scenes/GameScene.unity")
            throw new InvalidOperationException("Open GameScene before building tower visuals.");
        Directory.CreateDirectory(Art); Directory.CreateDirectory(Mats); Directory.CreateDirectory(Fx);
        AssetDatabase.Refresh();
        CreateMaterials();
        CreateMeshes();
        CreateEffects();
        foreach (string kind in new[] { "Archer", "Cannon", "Frost" })
        {
            BuildTower(kind);
            BuildProjectile(kind);
        }
        ImproveSlowIndicator();
        var pool = Object.FindFirstObjectByType<CombatEffectPool>();
        if (pool == null)
            pool = Object.FindFirstObjectByType<ProjectilePool>().gameObject.AddComponent<CombatEffectPool>();
        var serialized = new SerializedObject(pool);
        var list = serialized.FindProperty("prewarmEffects");
        // Preserve other visual families, including independently pooled enemy death effects.
        var prewarm = new List<PooledCombatEffect>();
        for (int i = 0; i < list.arraySize; i++)
        {
            var existing = list.GetArrayElementAtIndex(i).objectReferenceValue as PooledCombatEffect;
            if (existing != null && !prewarm.Contains(existing)) prewarm.Add(existing);
        }
        foreach (var effect in effects.Values) if (!prewarm.Contains(effect)) prewarm.Add(effect);
        list.arraySize = prewarm.Count;
        for (int i = 0; i < prewarm.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = prewarm[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pool);
        // This existing example preview overlaps the example tower at the origin.
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name == "Tower_Archer_Preview") root.SetActive(false);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Part 12.5 tower models, projectile visuals and pooled effects saved.");
    }

    static Color Hex(string text)
    {
        ColorUtility.TryParseHtmlString(text, out var color);
        return color;
    }

    static void CreateMaterials()
    {
        materials.Clear();
        string[] names = { "Stone", "StoneLight", "StoneDark", "Wood", "WoodLight", "Teal", "TealLight",
            "Iron", "Bronze", "Gold", "String", "Ice", "IceLight", "Dark" };
        string[] colors = { "#A6AFAE", "#D0CEB9", "#697E88", "#79523A", "#BA8951", "#347A91", "#61B2BF",
            "#354955", "#B17C44", "#E1BD65", "#F0DBA4", "#45BDFA", "#C3F2FF", "#172733" };
        for (int i = 0; i < names.Length; i++)
        {
            string path = Mats + names[i] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.name = names[i];
            material.color = Hex(colors[i]);
            material.enableInstancing = true;
            material.SetFloat("_Smoothness", names[i].StartsWith("Ice") ? .35f : .12f);
            material.SetFloat("_Metallic", names[i] == "Iron" || names[i] == "Bronze" ? .35f : 0);
            if (names[i].StartsWith("Ice"))
            {
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", material.color * .7f);
            }
            EditorUtility.SetDirty(material);
            materials[names[i]] = material;
        }
        var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float radius = new Vector2((x - 31.5f) / 31.5f, (y - 31.5f) / 31.5f).magnitude;
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - radius), 1.5f)));
            }
        texture.Apply();
        string texturePath = Art + "SoftParticle.png";
        File.WriteAllBytes(texturePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(texturePath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        ParticleMaterial("Soft", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath), false);
        ParticleMaterial("Add", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath), true);
        ParticleMaterial("Shard", Texture2D.whiteTexture, true);
    }

    static void ParticleMaterial(string name, Texture texture, bool additive)
    {
        string path = Mats + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.name = name;
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Surface", 1);
        material.SetFloat("_Blend", additive ? 2 : 0);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0);
        material.SetFloat("_Cull", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = 3000;
        EditorUtility.SetDirty(material);
        materials[name] = material;
    }

    static void CreateMeshes()
    {
        meshes.Clear();
        meshes["Box"] = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/BevelledBlock.asset");
        meshes["Cylinder"] = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/OctagonalColumn.asset");
        meshes["Cone"] = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/OctagonalRoof.asset");
        meshes["Crystal"] = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/Crystal.asset");
        meshes["Roof"] = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/HippedRoof.asset");
        meshes["Ball"] = SaveMesh("FacetedBall", Ball());
        meshes["Tube"] = SaveMesh("HollowCannonBarrel", Tube());
        meshes["Ring"] = SaveMesh("RuneRing", Ring());
        meshes["Arrowhead"] = SaveMesh("Arrowhead", Arrowhead());
        meshes["Fin"] = SaveMesh("ArrowFletching", Fin());
    }

    static Mesh SaveMesh(string name, Mesh mesh)
    {
        mesh.name = name;
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(Art + name + ".asset");
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, Art + name + ".asset");
            return mesh;
        }
        existing.Clear();
        existing.vertices = mesh.vertices;
        existing.triangles = mesh.triangles;
        existing.RecalculateNormals(); existing.RecalculateBounds();
        existing.UploadMeshData(false);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    sealed class Geometry
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> indices = new List<int>();
        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Triangle(a, b, c); Triangle(a, c, d); }
        public Mesh Mesh()
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices); mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }

    static Mesh Ball()
    {
        var g = new Geometry();
        Vector3 Point(int x, int y)
        {
            float a = x * Mathf.PI * 2 / 12, b = y * Mathf.PI / 8;
            return new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
        }
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 12; x++)
                g.Quad(Point(x, y), Point(x + 1, y), Point(x + 1, y + 1), Point(x, y + 1));
        return g.Mesh();
    }

    static Mesh Tube()
    {
        var g = new Geometry();
        Vector3 Point(int i, float r, float z) => new Vector3(Mathf.Cos(i * Mathf.PI / 6) * r, Mathf.Sin(i * Mathf.PI / 6) * r, z);
        for (int i = 0; i < 12; i++)
        {
            g.Quad(Point(i, .32f, -.55f), Point(i + 1, .32f, -.55f), Point(i + 1, .38f, .75f), Point(i, .38f, .75f));
            g.Quad(Point(i, .38f, .75f), Point(i + 1, .38f, .75f), Point(i + 1, .25f, .75f), Point(i, .25f, .75f));
            g.Quad(Point(i, .25f, .75f), Point(i + 1, .25f, .75f), Point(i + 1, .2f, -.35f), Point(i, .2f, -.35f));
            g.Triangle(new Vector3(0, 0, -.55f), Point(i + 1, .32f, -.55f), Point(i, .32f, -.55f));
        }
        return g.Mesh();
    }

    static Mesh Ring()
    {
        var g = new Geometry();
        for (int i = 0; i < 32; i++)
        {
            float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16;
            g.Quad(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .88f,
                new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * .88f,
                new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)),
                new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
        }
        return g.Mesh();
    }

    static Mesh Arrowhead()
    {
        var g = new Geometry();
        var tip = new Vector3(0, 0, .3f);
        var rear = new Vector3(0, 0, -.08f);
        var p = new[] { Vector3.right * .11f, Vector3.up * .045f, Vector3.left * .11f, Vector3.down * .045f };
        for (int i = 0; i < 4; i++) { g.Triangle(p[i], p[(i + 1) % 4], tip); g.Triangle(p[(i + 1) % 4], p[i], rear); }
        return g.Mesh();
    }

    static Mesh Fin()
    {
        var g = new Geometry();
        Vector3 a = new Vector3(0, 0, .12f), b = new Vector3(.18f, 0, -.12f), c = new Vector3(0, 0, -.2f);
        g.Triangle(a, b, c); g.Triangle(c, b, a);
        return g.Mesh();
    }

    static Transform Group(string name, Transform parent, Vector3 position = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false); go.transform.localPosition = position;
        return go.transform;
    }

    static GameObject Part(Transform parent, string name, string mesh, string mat, Vector3 position, Vector3 scale, Vector3 rotation = default)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position; go.transform.localScale = scale; go.transform.localEulerAngles = rotation;
        go.GetComponent<MeshFilter>().sharedMesh = meshes[mesh];
        go.GetComponent<MeshRenderer>().sharedMaterial = materials[mat];
        return go;
    }

    static void Beam(Transform parent, string name, Vector3 a, Vector3 b, float width, string mat)
    {
        var part = Part(parent, name, "Box", mat, a, new Vector3(width, Vector3.Distance(a, b), width));
        part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
    }

    static void Combine(Transform group, string prefix)
    {
        var filters = group.GetComponentsInChildren<MeshFilter>().ToArray();
        foreach (var batch in filters.GroupBy(x => x.GetComponent<MeshRenderer>().sharedMaterial))
        {
            var combine = batch.Select(x => new CombineInstance
            {
                mesh = x.sharedMesh,
                transform = group.worldToLocalMatrix * x.transform.localToWorldMatrix
            }).ToArray();
            var mesh = new Mesh(); mesh.CombineMeshes(combine, true, true);
            var saved = SaveMesh(prefix + "_" + batch.Key.name, mesh);
            var go = new GameObject(batch.Key.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(group, false);
            go.GetComponent<MeshFilter>().sharedMesh = saved;
            go.GetComponent<MeshRenderer>().sharedMaterial = batch.Key;
        }
        foreach (var filter in filters) Object.DestroyImmediate(filter.gameObject);
    }

    static void BuildTower(string kind)
    {
        string path = Towers + "Tower_" + kind + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var attack = root.GetComponent<TowerAttack>();
            var fields = new SerializedObject(attack);
            var fire = fields.FindProperty("firePoint").objectReferenceValue as Transform;
            if (fire == null) fire = Group("FirePoint", root.transform);
            fire.SetParent(root.transform, false);
            foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                if (child != fire && child.name != "SelectionCollider") Object.DestroyImmediate(child.gameObject);
            var model = Group("Visuals", root.transform);
            var stationary = Group("Stationary", model);
            float size = kind == "Archer" ? 2 : kind == "Cannon" ? 2.5f : 1.5f;
            Part(stationary, "Footing", "Box", "StoneDark", Vector3.zero, new Vector3(size, .17f, size));
            Part(stationary, "Paving", "Box", "StoneLight", new Vector3(0, .17f, 0), new Vector3(size * .93f, .17f, size * .93f));
            var feedback = root.GetComponent<TowerVisualFeedback>();
            if (feedback == null) feedback = root.AddComponent<TowerVisualFeedback>();
            Transform yaw = null, pitch = null, recoil = null, floating = null;
            if (kind == "Archer") Archer(stationary, model, fire, out yaw, out pitch, out recoil);
            if (kind == "Cannon") Cannon(stationary, model, fire, out yaw, out pitch, out recoil);
            if (kind == "Frost") Frost(stationary, model, fire, out floating);
            Combine(stationary, kind + "_Stationary");
            Set(feedback, "yawPivot", yaw);
            Set(feedback, "pitchPivot", pitch);
            Set(feedback, "recoilTransform", recoil);
            Set(feedback, "floatingCrystal", floating);
            Set(feedback, "firePoint", fire);
            Set(feedback, "firingEffect", effects[kind + "Fire"]);
            Set(feedback, "recoilDistance", kind == "Cannon" ? .24f : .09f);
            Set(feedback, "recoveryTime", kind == "Cannon" ? .3f : .18f);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LayerMask.NameToLayer("Tower");
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UpdatePreview(kind, model);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void Archer(Transform stone, Transform model, Transform fire, out Transform yaw, out Transform pitch, out Transform recoil)
    {
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Part(stone, "Timber Post", "Box", "Wood", new Vector3(x * .65f, .34f, z * .65f), new Vector3(.19f, 1.7f, .19f));
                Part(stone, "Iron Foot", "Box", "Iron", new Vector3(x * .65f, .35f, z * .65f), new Vector3(.23f, .15f, .23f));
                Part(stone, "Roof Support", "Box", "WoodLight", new Vector3(x * .73f, 2.15f, z * .73f), new Vector3(.12f, .95f, .12f));
                Beam(stone, "Brace", new Vector3(x * .65f, .55f, z * .65f), new Vector3(-x * .65f, 1.7f, z * .65f), .1f, "WoodLight");
            }
        Part(stone, "Watch Platform", "Box", "WoodLight", new Vector3(0, 1.97f, 0), new Vector3(1.85f, .2f, 1.85f));
        for (int i = -1; i <= 1; i += 2)
        {
            Beam(stone, "Side Rail", new Vector3(i * .78f, 2.55f, -.78f), new Vector3(i * .78f, 2.55f, .78f), .1f, "Wood");
            Beam(stone, "Cross Brace", new Vector3(i * .65f, .55f, -.65f), new Vector3(i * .65f, 1.7f, .65f), .1f, "WoodLight");
        }
        Part(stone, "Roof Eave", "Box", "Teal", new Vector3(0, 3.03f, 0), new Vector3(1.98f, .12f, 1.98f));
        Part(stone, "Blue Roof", "Roof", "Teal", new Vector3(0, 3.15f, 0), new Vector3(1.38f, .65f, 1.38f));
        Part(stone, "Roof Cap", "Roof", "TealLight", new Vector3(0, 3.46f, 0), new Vector3(.45f, .22f, .45f));
        Part(stone, "Ballista Mount", "Cylinder", "Bronze", new Vector3(0, 3.57f, 0), new Vector3(.15f, .34f, .15f));
        Part(stone, "Banner", "Box", "TealLight", new Vector3(-.71f, 1.35f, -.69f), new Vector3(.33f, .5f, .035f));
        yaw = Group("AimingHead", model, new Vector3(0, 3.91f, 0));
        pitch = Group("BowPitch", yaw);
        recoil = Group("BowRecoil", pitch);
        var weapon = Group("Crossbow", recoil);
        Part(weapon, "Stock", "Box", "Wood", new Vector3(0, -.06f, -.25f), new Vector3(.16f, .12f, .8f));
        Beam(weapon, "Bow Left", new Vector3(-.56f, 0, .28f), new Vector3(0, 0, .46f), .08f, "Gold");
        Beam(weapon, "Bow Right", new Vector3(0, 0, .46f), new Vector3(.56f, 0, .28f), .08f, "Gold");
        Beam(weapon, "String", new Vector3(-.56f, 0, .28f), new Vector3(.56f, 0, .28f), .024f, "String");
        Part(weapon, "Nocked Arrow", "Arrowhead", "Iron", new Vector3(0, .03f, .55f), new Vector3(.5f, .5f, .5f));
        Combine(weapon, "Archer_Bow");
        fire.SetParent(recoil, false); fire.localPosition = new Vector3(0, 0, .76f);
    }

    static void Cannon(Transform stone, Transform model, Transform fire, out Transform yaw, out Transform pitch, out Transform recoil)
    {
        Part(stone, "Fort Body", "Box", "Stone", new Vector3(0, .34f, 0), new Vector3(2.14f, .72f, 2.14f));
        Part(stone, "Parapet Lip", "Box", "StoneDark", new Vector3(0, 1.02f, 0), new Vector3(2.25f, .17f, 2.25f));
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Part(stone, "Battlement", "Box", "StoneLight", new Vector3(x * .91f, 1.17f, z * .91f), new Vector3(.37f, .35f, .37f));
        for (int i = -1; i <= 1; i += 2)
        {
            Part(stone, "Front Stone", "Box", "StoneLight", new Vector3(i * .59f, .55f, -1.08f), new Vector3(.5f, .3f, .05f));
            Part(stone, "Bronze Rivet", "Ball", "Bronze", new Vector3(i * .8f, .7f, 1.08f), Vector3.one * .075f);
        }
        yaw = Group("CannonHead", model, new Vector3(0, 1.75f, 0));
        var carriage = Group("Carriage", yaw);
        Part(carriage, "Timber Mount", "Box", "Wood", new Vector3(0, -.52f, -.1f), new Vector3(1.2f, .3f, 1.25f));
        for (int side = -1; side <= 1; side += 2)
        {
            Part(carriage, "Wheel", "Cylinder", "Iron", new Vector3(side * .68f, -.2f, -.15f),
                new Vector3(.38f, .14f, .38f), new Vector3(0, 0, side * 90));
            Part(carriage, "Wheel Hub", "Cylinder", "Bronze", new Vector3(side * .76f, -.2f, -.15f),
                new Vector3(.16f, .08f, .16f), new Vector3(0, 0, side * 90));
        }
        Combine(carriage, "Cannon_Carriage");
        pitch = Group("BarrelPitch", yaw);
        recoil = Group("BarrelRecoil", pitch);
        var barrel = Group("BarrelGeometry", recoil);
        Part(barrel, "Iron Barrel", "Tube", "Iron", Vector3.zero, Vector3.one);
        Part(barrel, "Breech", "Ball", "Iron", new Vector3(0, 0, -.48f), new Vector3(.32f, .32f, .28f));
        foreach (float z in new[] { -.3f, .45f, .7f })
            Part(barrel, "Barrel Band", "Ring", "Bronze", new Vector3(0, 0, z), Vector3.one * .4f, new Vector3(90, 0, 0));
        Part(barrel, "Dark Bore", "Ball", "Dark", new Vector3(0, 0, .35f), new Vector3(.24f, .24f, .04f));
        Part(barrel, "Sight", "Box", "Bronze", new Vector3(0, .35f, .48f), new Vector3(.08f, .1f, .12f));
        Combine(barrel, "Cannon_Barrel");
        fire.SetParent(recoil, false); fire.localPosition = new Vector3(0, 0, .86f);
    }

    static void Frost(Transform stone, Transform model, Transform fire, out Transform floating)
    {
        Part(stone, "Octagonal Pedestal", "Cylinder", "Stone", new Vector3(0, .34f, 0), new Vector3(.58f, .6f, .58f));
        Part(stone, "Pedestal Crown", "Cylinder", "StoneLight", new Vector3(0, .88f, 0), new Vector3(.67f, .17f, .67f));
        Part(stone, "Gold Inlay", "Ring", "Gold", new Vector3(0, 1.06f, 0), Vector3.one * .59f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI / 2;
            Part(stone, "Ice Rune", "Crystal", "Ice", new Vector3(Mathf.Cos(a) * .57f, .5f, Mathf.Sin(a) * .57f),
                new Vector3(.1f, .3f, .1f));
        }
        floating = Group("FloatingCrystals", model, new Vector3(0, 1.13f, 0));
        var crystals = Group("CrystalGeometry", floating);
        Part(crystals, "Heart Crystal", "Crystal", "Ice", Vector3.zero, new Vector3(.36f, 1.45f, .36f));
        Part(crystals, "Heart Highlight", "Crystal", "IceLight", new Vector3(-.12f, .12f, -.08f), new Vector3(.2f, .9f, .2f));
        for (int i = 0; i < 3; i++)
        {
            float a = i * Mathf.PI * 2 / 3;
            Part(crystals, "Satellite", "Crystal", "IceLight", new Vector3(Mathf.Cos(a) * .43f, -.14f, Mathf.Sin(a) * .43f),
                new Vector3(.13f, .57f, .13f), new Vector3(0, i * 120, 12));
        }
        Part(crystals, "Orbit", "Ring", "Gold", new Vector3(0, .1f, 0), Vector3.one * .53f);
        Combine(crystals, "Frost_Crystals");
        fire.SetParent(floating, false); fire.localPosition = new Vector3(0, 1.58f, 0);
    }

    static void UpdatePreview(string kind, Transform visuals)
    {
        string path = Towers + "Tower_" + kind + "_Preview.prefab";
        var preview = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (var script in preview.GetComponentsInChildren<MonoBehaviour>(true).Reverse()) Object.DestroyImmediate(script);
            foreach (var collider in preview.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (Transform child in preview.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            var clone = Object.Instantiate(visuals.gameObject, preview.transform, false);
            clone.name = "Visuals";
            foreach (var t in preview.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            PrefabUtility.SaveAsPrefabAsset(preview, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(preview); }
    }

    static void BuildProjectile(string kind)
    {
        string filename = kind == "Archer" ? "Arrow" : kind == "Cannon" ? "Cannonball" : "Frost";
        string path = "Assets/_Project/Prefabs/Projectiles/Projectile_" + filename + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (Transform child in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            var visual = Group("Visual", root.transform);
            if (kind == "Archer")
            {
                Part(visual, "Shaft", "Box", "WoodLight", new Vector3(0, -.025f, -.45f), new Vector3(.05f, .05f, .8f));
                Part(visual, "Arrowhead", "Arrowhead", "Iron", new Vector3(0, 0, .3f), Vector3.one);
                for (int i = 0; i < 3; i++)
                    Part(visual, "Fletching", "Fin", "TealLight", new Vector3(0, 0, -.36f), Vector3.one * .65f, new Vector3(0, 0, i * 120));
            }
            else Part(visual, "Core", "Ball", kind == "Cannon" ? "Iron" : "IceLight",
                Vector3.zero, kind == "Cannon" ? Vector3.one * .23f : Vector3.one * .18f, new Vector3(90, 0, 0));
            Combine(visual, "Projectile_" + kind);
            if (kind != "Cannon")
            {
                var trail = Group("Trail", root.transform).gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = materials["Add"];
                trail.time = kind == "Archer" ? .1f : .18f;
                trail.widthMultiplier = kind == "Archer" ? .035f : .11f;
                trail.minVertexDistance = .08f;
                trail.colorGradient = Fade(kind == "Archer" ? Hex("#D9C18C") : Hex("#69E9FF"), .5f);
                trail.shadowCastingMode = ShadowCastingMode.Off; trail.receiveShadows = false;
                trail.emitting = false;
            }
            else
            {
                var smoke = Burst(root.transform, "Smoke Trail", "Soft", new Color(.4f, .4f, .4f, .25f), 0, .35f, .05f, .15f);
                var main = smoke.main; main.loop = true; main.maxParticles = 12;
                var emission = smoke.emission; emission.rateOverTime = 16;
            }
            var feedback = root.GetComponent<ProjectileVisuals>();
            if (feedback == null) feedback = root.AddComponent<ProjectileVisuals>();
            Set(feedback, "impactEffect", effects[kind + "Impact"]);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static Gradient Fade(Color color, float alpha = 1)
    {
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
            new[] { new GradientAlphaKey(alpha, 0), new GradientAlphaKey(alpha, .15f), new GradientAlphaKey(0, 1) });
        return gradient;
    }

    static ParticleSystem Burst(Transform parent, string name, string mat, Color color, int count, float life, float speed, float size)
    {
        var system = Group(name, parent).gameObject.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1;
        main.startLifetime = life; main.startSpeed = speed; main.startSize = size;
        main.startColor = color; main.maxParticles = Mathf.Max(8, count + 4);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = false;
        var emission = system.emission; emission.rateOverTime = 0;
        if (count > 0) emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
        var shape = system.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .05f;
        var overColor = system.colorOverLifetime; overColor.enabled = true; overColor.color = Fade(Color.white);
        var overSize = system.sizeOverLifetime; overSize.enabled = true;
        overSize.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.4f));
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = materials[mat]; renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return system;
    }

    static void Cone(ParticleSystem system)
    {
        var shape = system.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 12; shape.radius = .05f;
    }

    static void CreateEffects()
    {
        effects.Clear();
        foreach (string kind in new[] { "Archer", "Cannon", "Frost" })
            foreach (string phase in new[] { "Fire", "Impact" })
            {
                var root = new GameObject(kind + phase);
                root.AddComponent<PooledCombatEffect>();
                if (kind == "Archer")
                    Cone(Burst(root.transform, "Gold Flecks", "Add", Hex("#E6C78D"), phase == "Fire" ? 3 : 7, .2f, 1.4f, .05f));
                else if (kind == "Cannon" && phase == "Fire")
                {
                    Cone(Burst(root.transform, "Flash", "Add", Hex("#FFD67C"), 2, .1f, .5f, .38f));
                    Cone(Burst(root.transform, "Smoke", "Soft", new Color(.45f, .4f, .35f, .3f), 5, .5f, .6f, .2f));
                    Cone(Burst(root.transform, "Sparks", "Add", Hex("#FFB64B"), 5, .2f, 3, .04f));
                }
                else if (kind == "Cannon")
                {
                    Burst(root.transform, "Flash", "Add", Hex("#FFD888"), 1, .18f, 0, 1.5f);
                    var shock = Burst(root.transform, "Expanding Blast", "Shard", new Color(.95f, .65f, .25f, .7f), 1, .4f, 0, 2.5f);
                    shock.transform.localPosition = Vector3.down * .92f;
                    var shockRenderer = shock.GetComponent<ParticleSystemRenderer>();
                    shockRenderer.renderMode = ParticleSystemRenderMode.Mesh;
                    shockRenderer.alignment = ParticleSystemRenderSpace.World;
                    shockRenderer.mesh = meshes["Ring"];
                    var expansion = shock.sizeOverLifetime;
                    expansion.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .1f, 1, 1));
                    var sparks = Burst(root.transform, "Sparks", "Add", Hex("#FFB451"), 24, .5f, 5, .09f);
                    var main = sparks.main; main.gravityModifier = .5f;
                    Burst(root.transform, "Smoke", "Soft", new Color(.39f, .37f, .35f, .4f), 9, .8f, .9f, .65f);
                    var dust = Burst(root.transform, "Blast Dust", "Soft", new Color(.72f, .61f, .44f, .35f), 16, .45f, 0, .22f);
                    dust.transform.localPosition = Vector3.down * .92f;
                    var shape = dust.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .1f; shape.rotation = new Vector3(90, 0, 0);
                    var velocity = dust.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World; velocity.radial = 5.3f;
                }
                else
                {
                    var shards = Burst(root.transform, "Ice Shards", "Shard", Hex("#73DDFF"), phase == "Fire" ? 6 : 12, .35f, 1.8f, .12f);
                    var renderer = shards.GetComponent<ParticleSystemRenderer>();
                    renderer.renderMode = ParticleSystemRenderMode.Mesh; renderer.mesh = meshes["Crystal"];
                    Burst(root.transform, "Magic Glow", "Add", Hex("#8DEBFF"), 2, .2f, 0, phase == "Fire" ? .3f : .55f);
                }
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, Fx + root.name + ".prefab");
                effects[kind + phase] = prefab.GetComponent<PooledCombatEffect>();
                Object.DestroyImmediate(root);
            }
    }

    static void ImproveSlowIndicator()
    {
        const string path = "Assets/_Project/Prefabs/Enemies/Enemy_Base.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var indicator = root.transform.Find("SlowIndicator");
            indicator.GetComponent<MeshFilter>().sharedMesh = meshes["Ring"];
            indicator.GetComponent<MeshRenderer>().sharedMaterial = materials["Ice"];
            indicator.localScale = Vector3.one * .62f;
            foreach (Transform child in indicator.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            var inner = Part(indicator, "Inner Halo", "Ring", "IceLight", new Vector3(0, .015f, 0), Vector3.one * .72f);
            inner.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 4; i++)
                Part(indicator, "Ice Rune", "Crystal", "IceLight", new Vector3(Mathf.Cos(i * Mathf.PI / 2) * .9f, .02f, Mathf.Sin(i * Mathf.PI / 2) * .9f),
                    new Vector3(.1f, .08f, .1f), new Vector3(0, i * 90, 0));
            var glints = Burst(indicator, "Chill Motes", "Add", Hex("#8EE9FF"), 0, .5f, .12f, .055f);
            var main = glints.main; main.loop = true; main.maxParticles = 8; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = glints.emission; emission.rateOverTime = 5;
            var shape = glints.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .8f; shape.rotation = new Vector3(90, 0, 0);
            if (indicator.GetComponent<SlowIndicatorVisual>() == null) indicator.gameObject.AddComponent<SlowIndicatorVisual>();
            foreach (var t in indicator.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = 2;
                var renderer = t.GetComponent<Renderer>();
                if (renderer != null) { renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false; }
            }
            indicator.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void Set(Object target, string name, Object value)
    {
        var fields = new SerializedObject(target);
        fields.FindProperty(name).objectReferenceValue = value;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Set(Object target, string name, float value)
    {
        var fields = new SerializedObject(target);
        fields.FindProperty(name).floatValue = value;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}
