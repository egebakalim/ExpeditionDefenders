using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class EnvironmentThemeBuilder
{
    const string Art = "Assets/_Project/Art/EnvironmentThemes/";
    const string Mats = "Assets/_Project/Materials/EnvironmentThemes/";
    const string Prefabs = "Assets/_Project/Prefabs/EnvironmentThemes/";
    const string Data = "Assets/_Project/ScriptableObjects/EnvironmentThemes/";
    static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>();
    static readonly Dictionary<string, Material> colors = new Dictionary<string, Material>();
    static readonly List<Color32> swatches = new List<Color32>();
    static Material palette;
    static Color Hex(string text) { ColorUtility.TryParseHtmlString(text, out var color); return color; }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 18.3/Build Environment Themes")]
    public static void Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/_Project/Scenes/GameScene.unity")
            throw new Exception("Save GameScene in Edit Mode before building theme artwork.");
        foreach (string path in new[] { Art, Mats, Prefabs, Data }) Directory.CreateDirectory(path);
        AssetDatabase.Refresh(); Initialize();
        var forestBlock = new List<GameObject>(); var forestDeco = new List<GameObject>();
        for (int i = 1; i <= 3; i++) forestBlock.Add(Import("Forest_Tree" + i, "Tree_0" + i));
        for (int i = 1; i <= 2; i++) forestBlock.Add(Import("Forest_MossRock" + i, "Rock_0" + i));
        foreach (string kind in new[] { "GrassPatch", "Flowers", "Mushrooms", "Bush" })
            for (int i = 1; i <= 2; i++) forestDeco.Add(Import("Forest_" + kind + i, kind + "_0" + i, kind == "Bush" ? .65f : .7f));
        // Common ground cover outweighs occasional logs/stumps.
        forestDeco.AddRange(forestDeco.Take(4).ToArray()); forestDeco.AddRange(forestDeco.Take(2).ToArray());
        forestDeco.Add(Log(false)); forestDeco.Add(Log(true));
        var canyonBlock = new List<GameObject>(); var canyonDeco = new List<GameObject>();
        for (int i = 0; i < 3; i++) canyonBlock.Add(Sandstone(i));
        for (int i = 0; i < 2; i++) canyonBlock.Add(Boulder("Canyon_Boulder" + i, false, i));
        canyonBlock.Add(Cactus(false)); canyonBlock.Add(DeadTree());
        for (int i = 0; i < 2; i++) canyonDeco.Add(DryBush(i));
        canyonDeco.Add(Cactus(true)); canyonDeco.Add(Bones()); canyonDeco.Add(Pebbles(false)); canyonDeco.Add(Ruin());
        var iceBlock = new List<GameObject>(); var iceDeco = new List<GameObject>();
        for (int i = 0; i < 2; i++) iceBlock.Add(SnowPine(i));
        for (int i = 0; i < 2; i++) iceBlock.Add(Boulder("Highlands_FrozenRock" + i, true, i));
        for (int i = 0; i < 2; i++) iceBlock.Add(Crystals(i));
        iceDeco.Add(FrostTuft()); iceDeco.Add(SnowDrift()); iceDeco.Add(Pebbles(true)); iceDeco.Add(IceChips());
        var mesa = Mesa(); var mountain = Mountain();
        var forest = Theme("EmeraldForest", "Emerald Forest", "#80AD57", "#CFB07E", forestBlock, forestDeco, forestBlock.Take(3).ToArray(), new Vector2(3, 5), 64, 330);
        var canyon = Theme("ScorchedCanyon", "Scorched Canyon", "#B66B41", "#E0B779", canyonBlock, canyonDeco, new[] { mesa }, new Vector2(5.5f, 8.5f), 48, 205);
        var highlands = Theme("FrozenHighlands", "Frozen Highlands", "#CADAE0", "#849EAC", iceBlock, iceDeco, new[] { mountain, iceBlock[0] }, new Vector2(4.5f, 7), 60, 235);
        SetColors(forest, "#BFD7D7", "#8B9D8C", "#63705D", "#FFF4D9", "#ACC8BC", "#F3FFE9");
        SetColors(canyon, "#E9C7A3", "#B59677", "#796153", "#FFE3AE", "#CBA183", "#FFD2A1");
        SetColors(highlands, "#BCD2E9", "#8FA9BE", "#657B94", "#DDEEFF", "#A0BCCF", "#C4E3FF");
        Ref(forest, "endpointDressing", Endpoint("Forest", false, false));
        Ref(canyon, "endpointDressing", Endpoint("Canyon", true, false));
        Ref(highlands, "endpointDressing", Endpoint("Highlands", false, true));
        Ref(canyon, "atmosphere", Weather(false)); Ref(highlands, "atmosphere", Weather(true));
        var dust = new SerializedObject(canyon); dust.FindProperty("atmosphereHeight").floatValue = 1.1f; dust.ApplyModifiedPropertiesWithoutUndo();
        StorePalette();
        var generator = Object.FindFirstObjectByType<ExpeditionMapGenerator>();
        if (generator == null) throw new Exception("Existing ExpeditionMapGenerator is required.");
        var config = new SerializedObject(generator); var array = config.FindProperty("themes"); array.arraySize = 3;
        array.GetArrayElementAtIndex(0).objectReferenceValue = forest; array.GetArrayElementAtIndex(1).objectReferenceValue = canyon; array.GetArrayElementAtIndex(2).objectReferenceValue = highlands;
        config.FindProperty("forcedTheme").objectReferenceValue = null; config.FindProperty("generateOnStart").boolValue = true; config.FindProperty("useFixedSeed").boolValue = false;
        config.ApplyModifiedPropertiesWithoutUndo();
        foreach (var mat in colors.Values) if (mat.hideFlags == HideFlags.HideAndDontSave) Object.DestroyImmediate(mat);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("Milestone18.3: three original environment themes built and production random selection configured.");
    }
    static void Initialize()
    {
        shapes.Clear(); colors.Clear(); swatches.Clear();
        foreach (var pair in new[] { ("Box", "BevelledBlock"), ("Cylinder", "OctagonalColumn"), ("Cone", "OctagonalRoof"), ("Rock", "FacetedBoulder"), ("Crown", "FacetedCrown"), ("Leaf", "LeafClump"), ("Crystal", "Crystal"), ("Blade", "GrassBlade") })
            shapes[pair.Item1] = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/" + pair.Item2 + ".asset");
        foreach (string id in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Materials/EmeraldForest" }))
        { var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id)); colors[mat.name] = mat; }
        string[] names = { "Sand", "SandLight", "SandDark", "Strata", "DryWood", "DryLeaf", "Cactus", "CactusLight", "Bone", "IceRock", "IceRockLight", "Snow", "SnowShade", "Ice", "IceLight", "Pine", "PineLight", "Frost", "LogEnd" };
        string[] hex = { "#B77B54", "#D6AA79", "#956344", "#CD9566", "#75503D", "#BA9562", "#547F62", "#89A47B", "#E9D2AA", "#637F96", "#8DA5B4", "#E7EFF0", "#B6CDD8", "#6EB5CF", "#B6E3E6", "#365E70", "#5C8992", "#A1BBC4", "#C59B62" };
        for (int i = 0; i < names.Length; i++) colors[names[i]] = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = names[i], color = Hex(hex[i]), hideFlags = HideFlags.HideAndDontSave };
        palette = AssetDatabase.LoadAssetAtPath<Material>(Mats + "EnvironmentPalette.mat");
        if (palette == null) { palette = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(palette, Mats + "EnvironmentPalette.mat"); }
        palette.name = "EnvironmentPalette"; palette.color = Color.white; palette.SetFloat("_Smoothness", .1f); palette.enableInstancing = true;
    }
    static GameObject Root(string name) { var go = new GameObject(name); go.layer = 2; return go; }
    static void Part(GameObject root, string shape, string color, Vector3 position, Vector3 scale, Vector3 rotation = default)
    {
        var go = new GameObject(color + " " + shape, typeof(MeshFilter), typeof(MeshRenderer)); go.layer = 2; go.transform.SetParent(root.transform, false);
        go.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(rotation)); go.transform.localScale = scale;
        go.GetComponent<MeshFilter>().sharedMesh = shapes[shape]; go.GetComponent<MeshRenderer>().sharedMaterial = colors[color];
    }
    static void Beam(GameObject root, Vector3 a, Vector3 b, float width, string color)
    { Part(root, "Cylinder", color, a, new Vector3(width, (b - a).magnitude, width), Quaternion.FromToRotation(Vector3.up, b - a).eulerAngles); }
    static GameObject Save(GameObject root, float width = 1, bool normalize = true)
    {
        var temporary = new List<Mesh>(); var combine = new List<CombineInstance>();
        foreach (var f in root.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = Object.Instantiate(f.sharedMesh); temporary.Add(mesh); Color32 color = f.GetComponent<MeshRenderer>().sharedMaterial.color;
            int index = swatches.IndexOf(color); if (index < 0) { index = swatches.Count; swatches.Add(color); }
            if (index >= 128) throw new Exception("Environment palette capacity exceeded.");
            var uv = new Vector2[mesh.vertexCount]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2((index + .5f) / 128, .5f); mesh.uv = uv;
            combine.Add(new CombineInstance { mesh = mesh, transform = root.transform.worldToLocalMatrix * f.transform.localToWorldMatrix });
        }
        var combined = new Mesh { name = root.name }; combined.CombineMeshes(combine.ToArray(), true, true);
        if (normalize)
        {
            Bounds b = combined.bounds; var vertices = combined.vertices; float scale = width / Mathf.Max(b.size.x, b.size.z);
            for (int i = 0; i < vertices.Length; i++) vertices[i] = new Vector3(vertices[i].x - b.center.x, vertices[i].y - b.min.y, vertices[i].z - b.center.z) * scale;
            if(root.name.StartsWith("Forest_Tree"))for(int i=0;i<vertices.Length;i++)vertices[i].y*=1.35f;
            combined.vertices = vertices; combined.RecalculateNormals(); combined.RecalculateBounds();
        }
        string path = Art + root.name + ".asset"; var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null) { AssetDatabase.CreateAsset(combined, path); existing = combined; }
        else { EditorUtility.CopySerialized(combined, existing); Object.DestroyImmediate(combined); EditorUtility.SetDirty(existing); }
        foreach (var mesh in temporary) Object.DestroyImmediate(mesh);
        string name = root.name; Object.DestroyImmediate(root); var prefab = Root(name); prefab.AddComponent<MeshFilter>().sharedMesh = existing; prefab.AddComponent<MeshRenderer>().sharedMaterial = palette;
        var result = PrefabUtility.SaveAsPrefabAsset(prefab, Prefabs + name + ".prefab"); Object.DestroyImmediate(prefab); return result;
    }
    static GameObject Import(string name, string source, float width = 1)
    {
        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/EmeraldForest/" + source + ".prefab")); root.name = name;
        return Save(root, width);
    }
    static GameObject Log(bool stump)
    {
        var go = Root(stump ? "Forest_Stump" : "Forest_Log");
        if (stump)
        {
            Part(go, "Cylinder", "Bark", Vector3.zero, new Vector3(.5f, .4f, .5f));
            Part(go, "Cylinder", "LogEnd", new Vector3(0, .4f, 0), new Vector3(.44f, .02f, .44f));
            for (int i = 0; i < 3; i++) Part(go, "Cone", "Bark", Vector3.zero, new Vector3(.2f, .6f, .2f), new Vector3(55, i * 120, 0));
        }
        else
        {
            Part(go, "Cylinder", "Bark", new Vector3(0, .17f, -.5f), new Vector3(.2f, 1, .2f), new Vector3(90, 0, 0));
            Part(go, "Cylinder", "LogEnd", new Vector3(0, .17f, .51f), new Vector3(.17f, .02f, .17f), new Vector3(90, 0, 0));
            Part(go, "Leaf", "GrassDark", new Vector3(0, .3f, -.1f), new Vector3(.14f, .05f, .4f));
            Beam(go, new Vector3(.1f, .2f, 0), new Vector3(.32f, .4f, .1f), .07f, "Bark");
        }
        return Save(go, .85f);
    }
    static GameObject Sandstone(int variant)
    {
        var go = Root("Canyon_Strata" + variant);
        int layers = 2 + variant;
        for (int i = 0; i < layers; i++)
        {
            float size = 1 - i * .13f;
            Part(go, "Rock", i % 2 == 0 ? "Sand" : "SandDark", new Vector3(Mathf.Sin(i * 2) * .07f, i * .46f, 0), new Vector3(size, .56f, size * .8f), new Vector3(0, i * 17, 0));
            Part(go, "Rock", "Strata", new Vector3(Mathf.Sin(i * 2) * .07f, i * .46f + .41f, 0), new Vector3(size * .98f, .055f, size * .79f), new Vector3(0, i * 17, 0));
        }
        return Save(go);
    }
    static GameObject Boulder(string name, bool frozen, int variant)
    {
        var go = Root(name);
        Part(go, "Rock", frozen ? "IceRock" : "SandDark", Vector3.zero, new Vector3(.85f, .75f + variant * .2f, .7f), new Vector3(0, variant * 35, 10));
        Part(go, "Rock", frozen ? "IceRockLight" : "Sand", new Vector3(.3f, 0, .25f), new Vector3(.5f, .45f, .55f));
        Part(go, "Rock", frozen ? "Snow" : "SandLight", new Vector3(-.04f, .56f + variant * .14f, -.05f), new Vector3(.72f, .18f, .62f));
        return Save(go);
    }
    static GameObject Cactus(bool small)
    {
        var go = Root(small ? "Canyon_YoungCactus" : "Canyon_Saguaro");
        Beam(go, Vector3.zero, new Vector3(0, 1.55f, 0), .2f, "Cactus");
        Part(go, "Leaf", "CactusLight", new Vector3(0, 1.45f, 0), new Vector3(.19f, .16f, .19f));
        for (int side = -1; side <= 1; side += 2)
        { Beam(go, new Vector3(0, .55f + side * .12f, 0), new Vector3(side * .38f, .55f + side * .12f, 0), .15f, "Cactus"); Beam(go, new Vector3(side * .38f, .55f + side * .12f, 0), new Vector3(side * .38f, 1.25f + side * .12f, 0), .14f, "CactusLight"); }
        if (small) Part(go, "Leaf", "PetalPink", new Vector3(0, 1.62f, 0), new Vector3(.12f, .08f, .12f));
        return Save(go, small ? .35f : 1);
    }
    static GameObject DeadTree()
    {
        var go = Root("Canyon_DeadTree"); Beam(go, Vector3.zero, new Vector3(.12f, 2, 0), .15f, "DryWood");
        for (int i = 0; i < 4; i++)
        { float sign = i % 2 == 0 ? -1 : 1; var a = new Vector3(.07f, .7f + i * .26f, 0); var b = a + new Vector3(sign * .45f, .35f, .12f); Beam(go, a, b, .075f, "DryWood"); Beam(go, b, b + new Vector3(sign * .07f, .35f, -.05f), .04f, "DryWood"); }
        return Save(go);
    }
    static GameObject DryBush(int variant)
    {
        var go = Root("Canyon_DryBush" + variant);
        for (int i = 0; i < 7; i++)
        { float a = i * 137.5f * Mathf.Deg2Rad; var end = new Vector3(Mathf.Sin(a) * .35f, .2f + i % 3 * .07f, Mathf.Cos(a) * .35f); Beam(go, Vector3.zero, end, .035f, "DryWood"); Part(go, "Blade", "DryLeaf", end * .55f, new Vector3(.45f, .2f, .45f), new Vector3(0, i * 137, 35)); }
        return Save(go, .7f);
    }
    static GameObject Bones()
    {
        var go = Root("Canyon_Bones"); Beam(go, new Vector3(-.4f, .04f, 0), new Vector3(.4f, .04f, 0), .05f, "Bone");
        for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) Beam(go, new Vector3((i - 1.5f) * .16f, .04f, 0), new Vector3((i - 1.5f) * .16f, .15f, s * .2f), .035f, "Bone");
        Part(go, "Rock", "Bone", new Vector3(.43f, .04f, 0), new Vector3(.23f, .14f, .25f)); return Save(go, .7f);
    }
    static GameObject Pebbles(bool frozen)
    {
        var go = Root(frozen ? "Highlands_Pebbles" : "Canyon_Pebbles");
        for (int i = 0; i < 5; i++) Part(go, "Rock", frozen ? "IceRockLight" : "SandLight", new Vector3(Mathf.Sin(i * 4) * .3f, 0, Mathf.Cos(i * 4) * .3f), new Vector3(.13f + i * .02f, .07f, .14f), new Vector3(0, i * 42, 0));
        return Save(go, .65f);
    }
    static GameObject Ruin()
    {
        var go = Root("Canyon_WeatheredRuin");
        for (int i = 0; i < 3; i++) Part(go, "Box", "SandLight", new Vector3((i - 1) * .28f, 0, i % 2 * .13f), new Vector3(.3f, .15f + i % 2 * .12f, .23f), new Vector3(0, i * 18, i * 7));
        return Save(go, .75f);
    }
    static GameObject SnowPine(int variant)
    {
        var go = Root("Highlands_SnowPine" + variant); Beam(go, Vector3.zero, new Vector3(0, 2.8f, 0), .14f, "DryWood");
        for (int i = 0; i < 4; i++)
        {
            float radius = .9f - i * .18f; float y = .4f + i * .58f;
            Part(go, "Cone", i % 2 == 0 ? "Pine" : "PineLight", new Vector3(0, y, 0), new Vector3(radius, 1.05f, radius), new Vector3(0, variant * 23, 0));
            Part(go, "Cone", "Snow", new Vector3(0, y + .23f, 0), new Vector3(radius * .83f, .85f, radius * .83f), new Vector3(0, variant * 23, 0));
        }
        return Save(go);
    }
    static GameObject Crystals(int variant)
    {
        var go = Root("Highlands_IceFormation" + variant);
        Part(go, "Rock", "SnowShade", Vector3.zero, new Vector3(.85f, .2f, .75f));
        for (int i = 0; i < 4; i++) Part(go, "Crystal", i % 2 == 0 ? "Ice" : "IceLight", new Vector3(Mathf.Sin(i * 2) * .27f, .05f, Mathf.Cos(i * 2) * .2f), new Vector3(.22f, .65f + (i % 3) * .32f, .22f), new Vector3(0, i * 53, (i - 1) * 9));
        return Save(go);
    }
    static GameObject FrostTuft()
    {
        var go = Root("Highlands_FrostGrass");
        for (int i = 0; i < 8; i++) Part(go, "Blade", i % 2 == 0 ? "Frost" : "Snow", new Vector3(Mathf.Sin(i * 2) * .24f, 0, Mathf.Cos(i * 2) * .24f), new Vector3(.7f, .23f + i % 3 * .06f, .7f), new Vector3(0, i * 43, 0));
        return Save(go, .65f);
    }
    static GameObject SnowDrift()
    {
        var go = Root("Highlands_SnowDrift");
        Part(go, "Rock", "SnowShade", Vector3.zero, new Vector3(1, .13f, .6f)); Part(go, "Rock", "Snow", new Vector3(-.12f, .04f, 0), new Vector3(.75f, .14f, .5f)); return Save(go, .85f);
    }
    static GameObject IceChips()
    {
        var go = Root("Highlands_CrystalChips");
        for (int i = 0; i < 4; i++) Part(go, "Crystal", "IceLight", new Vector3(Mathf.Sin(i * 3) * .24f, 0, Mathf.Cos(i * 3) * .24f), new Vector3(.09f, .18f + i * .04f, .09f), new Vector3(0, i * 71, i * 8)); return Save(go, .65f);
    }
    static GameObject Mesa()
    {
        var go = Root("Canyon_OuterMesa");
        for (int tower = 0; tower < 3; tower++) for (int i = 0; i < 5 - tower % 2; i++)
        { float width = 1.1f - i * .1f; var p = new Vector3((tower - 1) * .8f, i * .4f, tower % 2 * .25f); Part(go, "Rock", i % 2 == 0 ? "Sand" : "SandDark", p, new Vector3(width, .48f, width * .8f)); Part(go, "Rock", "Strata", p + Vector3.up * .36f, new Vector3(width * 1.06f, .09f, width * .86f)); }
        return Save(go);
    }
    static GameObject Mountain()
    {
        var go = Root("Highlands_OuterMountain");
        for (int i = 0; i < 3; i++)
        { float h = i == 1 ? 2.4f : 1.8f; Part(go, "Cone", "IceRock", new Vector3((i - 1) * .7f, 0, i % 2 * .3f), new Vector3(1.1f, h, 1)); Part(go, "Cone", "Snow", new Vector3((i - 1) * .7f, h * .55f, i % 2 * .3f), new Vector3(.52f, h * .5f, .47f)); }
        return Save(go);
    }
    static GameObject Endpoint(string label, bool canyon, bool snow)
    {
        var go = Root(label + "_EndpointAccents");
        for (int side = -1; side <= 1; side += 2)
        {
            Part(go, "Rock", snow ? "Snow" : canyon ? "SandLight" : "GrassDark", new Vector3(.4f, 0, side * 2.8f), new Vector3(.6f, .12f, .5f));
            Part(go, "Rock", snow ? "IceRockLight" : canyon ? "Sand" : "Stone", new Vector3(-.5f, 0, side * 3), new Vector3(.3f, .22f, .3f));
        }
        return Save(go, 1, false);
    }
    static ParticleSystem Weather(bool snow)
    {
        string name = snow ? "Highlands_Snowfall" : "Canyon_DriftingDust"; var go = Root(name); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.playOnAwake = false; main.startLifetime = snow ? 8 : 6; main.startSpeed = 0; main.startSize = snow ? .035f : .2f; main.maxParticles = snow ? 100 : 28; main.startColor = snow ? new Color(.83f, .94f, 1, .6f) : new Color(.87f, .68f, .47f, .12f); main.simulationSpace = ParticleSystemSimulationSpace.Local; main.useUnscaledTime = false;
        var emission = ps.emission; emission.rateOverTime = snow ? 11 : 3;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(49, 3, 49);
        var velocity = ps.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.Local; velocity.x = snow ? .15f : .35f; velocity.y = snow ? -.9f : -.12f; velocity.z = .05f;
        var fade = new Gradient(); fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(0, 1) }); var col = ps.colorOverLifetime; col.enabled = true; col.color = fade;
        var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/TowerPolish/Soft.mat"); renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + name + ".prefab"); Object.DestroyImmediate(go); return prefab.GetComponent<ParticleSystem>();
    }
    static EnvironmentTheme Theme(string key, string label, string ground, string road, List<GameObject> blocks, List<GameObject> deco, GameObject[] framing, Vector2 frameScale, int frameCount, int density)
    {
        var asset = AssetDatabase.LoadAssetAtPath<EnvironmentTheme>(Data + "ET_" + key + ".asset");
        if (asset == null) { asset = ScriptableObject.CreateInstance<EnvironmentTheme>(); AssetDatabase.CreateAsset(asset, Data + "ET_" + key + ".asset"); }
        var so = new SerializedObject(asset); so.FindProperty("displayName").stringValue = label;
        so.FindProperty("groundMaterial").objectReferenceValue = SurfaceMaterial(key + "_Ground", ground); so.FindProperty("roadMaterial").objectReferenceValue = SurfaceMaterial(key + "_Road", road);
        so.FindProperty("boundaryMaterial").objectReferenceValue = SurfaceMaterial(key + "_Boundary", key == "EmeraldForest" ? "#6A6853" : key == "ScorchedCanyon" ? "#9D704E" : "#7A939F");
        so.FindProperty("roadEdgeColor").colorValue = key == "FrozenHighlands" ? new Color(.81f,.88f,.94f) : new Color(.84f,.82f,.76f); so.FindProperty("terrainVariation").floatValue = key == "FrozenHighlands" ? .12f : .13f;
        void Array(string name, IEnumerable<GameObject> values) { var list = values.ToArray(); var a = so.FindProperty(name); a.arraySize = list.Length; for (int i = 0; i < list.Length; i++) a.GetArrayElementAtIndex(i).objectReferenceValue = list[i]; }
        Array("blockingVisuals", blocks); Array("decorations", deco); Array("framingVisuals", framing);
        so.FindProperty("decorationCount").intValue = density; so.FindProperty("decorationScale").vector2Value = new Vector2(.65f, 1.25f); so.FindProperty("framingCount").intValue = frameCount; so.FindProperty("framingScale").vector2Value = frameScale;
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset); return asset;
    }
    static Material SurfaceMaterial(string name, string color)
    {
        string path = Mats + name + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("ExpeditionDefenders/Environment Surface")); AssetDatabase.CreateAsset(mat, path); }
        mat.SetColor("_BaseColor", Hex(color)); EditorUtility.SetDirty(mat); return mat;
    }
    static void SetColors(EnvironmentTheme theme, params string[] values)
    {
        var so = new SerializedObject(theme); string[] names = { "ambientSky", "ambientEquator", "ambientGround", "sunlight", "background", "masonryTint" };
        for (int i = 0; i < names.Length; i++) so.FindProperty(names[i]).colorValue = Hex(values[i]); so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Ref(Object target, string field, Object value) { var so = new SerializedObject(target); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void StorePalette()
    {
        var texture = new Texture2D(128, 4, TextureFormat.RGBA32, false);
        for (int x = 0; x < 128; x++) for (int y = 0; y < 4; y++) texture.SetPixel(x, y, x < swatches.Count ? swatches[x] : Color.white);
        texture.Apply(); string path = Art + "EnvironmentPalette.png"; File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.mipmapEnabled = false; importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        palette.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path)); EditorUtility.SetDirty(palette);
    }
}
