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

// Repeatable original art authoring. Gameplay roots, collider identities and data assets are preserved.
public static partial class AdvancedTowerArtBuilder
{
    const string Art = "Assets/_Project/Art/AdvancedTowers/", Mats = "Assets/_Project/Materials/AdvancedTowers/", Fx = "Assets/_Project/Prefabs/VFX/";
    const string GamePath = "Assets/_Project/Scenes/GameScene.unity";
    static readonly Dictionary<string, Mesh> meshes = new();
    static readonly Dictionary<string, Material> materials = new();
    static readonly Dictionary<string, PooledCombatEffect> effects = new();
    [MenuItem("Tools/ExpeditionDefenders/Milestones 26-27/Build Advanced Tower Presentation")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || (scene.path != GamePath && scene.path != "Assets/_Project/Scenes/MainMenu.unity"))
            throw new Exception("Open a saved MainMenu or GameScene in Edit Mode before generating presentation.");
        string restore = scene.path; if (restore != GamePath) scene = EditorSceneManager.OpenScene(GamePath);
        Directory.CreateDirectory(Art); Directory.CreateDirectory(Mats); AssetDatabase.Refresh(); LoadArt(); BuildEffects();
        foreach (string kind in new[] { "Arcane", "WarBanner", "Storm" }) BuildTower(kind);
        foreach (string kind in new[] { "Archer", "Cannon", "Frost" })
        {
            string path = "Assets/_Project/Prefabs/Towers/Tower_" + kind + ".prefab"; var root = PrefabUtility.LoadPrefabContents(path);
            try { Support(root); PrefabUtility.SaveAsPrefabAsset(root, path); } finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        var pool = Object.FindFirstObjectByType<CombatEffectPool>(); var so = new SerializedObject(pool); var list = so.FindProperty("prewarmEffects");
        foreach (var effect in effects.Values)
        {
            bool exists = false; for (int i = 0; i < list.arraySize; i++) exists |= list.GetArrayElementAtIndex(i).objectReferenceValue == effect;
            if (!exists) { int i = list.arraySize++; list.GetArrayElementAtIndex(i).objectReferenceValue = effect; }
        }
        // Preserve the64-instance cap and all enemy/boss/legacy effect families.
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(pool); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        if (restore != GamePath) EditorSceneManager.OpenScene(restore);
        Debug.Log("Part20.4 / Milestones26-27: original advanced tower models, upgrades, previews and pooled presentation saved.");
    }
    static void LoadArt()
    {
        meshes.Clear(); materials.Clear();
        foreach (var pair in new[] { ("Box", "BevelledBlock"), ("Column", "OctagonalColumn"), ("Crystal", "Crystal"), ("Roof", "OctagonalRoof") }) meshes[pair.Item1] = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/" + pair.Item2 + ".asset");
        meshes["Ring"] = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/TowerPolish/RuneRing.asset");
        foreach (string name in new[] { "Stone", "StoneLight", "StoneDark", "Wood", "Gold", "Bronze", "Iron", "IceLight" }) materials[name] = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/TowerPolish/" + name + ".mat");
        Material Make(string name, Color tint, bool glow = false)
        {
            string path = Mats + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.color = tint; m.enableInstancing = true; m.SetFloat("_Smoothness", .2f); if (glow) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", tint * .6f); } EditorUtility.SetDirty(m); materials[name] = m; return m;
        }
        Make("Amethyst", new Color(.53f, .28f, .8f), true); Make("Rune", new Color(.8f, .59f, 1), true);
        Make("BannerRed", new Color(.62f, .12f, .2f)); Make("Lightning", new Color(.63f, .86f, 1), true);
        materials["Add"] = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/TowerPolish/Add.mat");
        materials["Shard"] = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/TowerPolish/Shard.mat");
    }
    static Transform Group(Transform parent, string name, Vector3 position = default)
    { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = position; t.gameObject.layer = 2; return t; }
    static GameObject Part(Transform parent, string name, string mesh, string mat, Vector3 position, Vector3 scale, Vector3 rotation = default)
    {
        var t = Group(parent, name, position); t.localScale = scale; t.localEulerAngles = rotation;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = materials[mat]; return t.gameObject;
    }
    static void Strut(Transform parent, string name, Vector3 from, Vector3 to, float width, string mat)
    { var part = Part(parent, name, "Box", mat, from, new Vector3(width, Vector3.Distance(from, to), width)); part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from); }
    static void Ref(Object target, string field, Object value) { var s = new SerializedObject(target); s.FindProperty(field).objectReferenceValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
    static void Number(Object target, string field, float value) { var s = new SerializedObject(target); s.FindProperty(field).floatValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
    static void Combine(Transform group, string prefix)
    {
        var filters = group.GetComponentsInChildren<MeshFilter>(true);
        foreach (var batch in filters.GroupBy(f => f.GetComponent<MeshRenderer>().sharedMaterial))
        {
            var mesh = new Mesh { name = prefix + "_" + batch.Key.name }; mesh.CombineMeshes(batch.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = group.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray());
            string path = Art + mesh.name + ".asset"; var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); existing = mesh; } else { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(existing); }
            var child = Group(group, batch.Key.name); child.gameObject.AddComponent<MeshFilter>().sharedMesh = existing; child.gameObject.AddComponent<MeshRenderer>().sharedMaterial = batch.Key;
        }
        foreach (var filter in filters) Object.DestroyImmediate(filter.gameObject);
    }
    static void BuildTower(string kind)
    {
        string path = "Assets/_Project/Prefabs/Towers/Tower_" + kind + ".prefab"; var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var attack = root.GetComponent<TowerAttack>(); var s = new SerializedObject(attack); var fire = (Transform)s.FindProperty("firePoint").objectReferenceValue;
            fire.SetParent(root.transform, false); // Preserve the serialized FirePoint identity before replacing copied artwork.
            var visuals = root.transform.Find("Visuals"); if (visuals == null) visuals = Group(root.transform, "Visuals");
            foreach (Transform t in visuals.Cast<Transform>().ToArray()) Object.DestroyImmediate(t.gameObject);
            var model = Group(visuals, "Model"); var stone = Group(model, "Foundation");
            Part(stone, "Carved Footing", "Box", "StoneDark", Vector3.zero, new Vector3(1.9f, .18f, 1.9f));
            Part(stone, "Paving", "Box", "StoneLight", new Vector3(0, .18f, 0), new Vector3(1.75f, .14f, 1.75f));
            var level2 = Group(model, "Level2 Ornaments"); var level3 = Group(model, "Level3 Ornaments");
            Transform floating = null, orbit = null; Transform[] flags = Array.Empty<Transform>();
            if (kind == "Arcane") Arcane(model, stone, level2, level3, fire, out floating, out orbit);
            else if (kind == "Storm") Storm(model, stone, level2, level3, fire, out floating, out orbit);
            else Banner(model, stone, level2, level3, fire, out flags);
            Combine(stone, kind + "_Foundation"); Combine(level2, kind + "_Level2"); Combine(level3, kind + "_Level3");
            var animator = root.GetComponent<TowerArtAnimator>() ?? root.AddComponent<TowerArtAnimator>(); Ref(animator, "level2", level2.gameObject); Ref(animator, "level3", level3.gameObject); Ref(animator, "orbit", orbit);
            var artFields = new SerializedObject(animator); var fabric = artFields.FindProperty("fabric"); fabric.arraySize = flags.Length; for (int i = 0; i < flags.Length; i++) fabric.GetArrayElementAtIndex(i).objectReferenceValue = flags[i]; artFields.ApplyModifiedPropertiesWithoutUndo();
            if (kind != "WarBanner")
            {
                var feedback = root.GetComponent<TowerVisualFeedback>() ?? root.AddComponent<TowerVisualFeedback>();
                foreach (string f in new[] { "yawPivot", "pitchPivot", "recoilTransform" }) Ref(feedback, f, null);
                Ref(feedback, "floatingCrystal", floating); Ref(feedback, "firePoint", fire); Ref(feedback, "firingEffect", effects[kind + "Fire"]);
                var energy = root.GetComponent<TowerEnergyFeedback>() ?? root.AddComponent<TowerEnergyFeedback>(); Ref(energy, "beam", effects[kind + "Beam"]); Ref(energy, "impact", effects[kind + "Impact"]); Ref(energy, "bossImpact", kind == "Arcane" ? effects["ArcaneBossImpact"] : null);
            }
            Support(root); level2.gameObject.SetActive(false); level3.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path); Preview(kind, visuals);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    static void Support(GameObject root)
    {
        var old = root.transform.Find("SupportFeedback"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var group = Group(root.transform, "SupportFeedback"); var line = group.gameObject.AddComponent<LineRenderer>(); line.sharedMaterial = materials["Shard"]; line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false; line.enabled = false; line.widthMultiplier = .04f;
        var data = root.GetComponent<TowerAttack>().Data;
        var badge = Part(group, "Support Sigil", "Crystal", "Gold", new Vector3(0, .4f, -data.Footprint.y * .5f - .07f), new Vector3(.09f, .26f, .09f)).GetComponent<MeshRenderer>(); badge.enabled = false; badge.shadowCastingMode = ShadowCastingMode.Off;
        var component = root.GetComponent<TowerSupportVisual>() ?? root.AddComponent<TowerSupportVisual>(); Ref(component, "ring", line); Ref(component, "emblem", badge); Ref(component, "gainedEffect", effects["BannerGain"]); Ref(component, "lostEffect", effects["BannerLose"]);
    }
    static void Preview(string kind, Transform visuals)
    {
        string path = "Assets/_Project/Prefabs/Towers/Tower_" + kind + "_Preview.prefab"; var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true).Reverse()) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (Transform t in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(t.gameObject);
            var copy = Object.Instantiate(visuals.gameObject, root.transform, false); copy.name = "Visuals";
            foreach (var t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
