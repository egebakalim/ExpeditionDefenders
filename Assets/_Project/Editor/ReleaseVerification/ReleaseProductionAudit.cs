using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class ReleaseProductionAudit
{
    const string Report = "Library/M29-30/production-audit.txt";
    [MenuItem("Tools/ExpeditionDefenders/Milestones 29-30/6 Verify Restored Production")]
    public static void Run() => RunWithBaseline("M2930");
    public static void RunWithBaseline(string preferenceBaseline)
    {
        var original = SceneManager.GetActiveScene(); if (EditorApplication.isPlayingOrWillChangePlaymode || original.isDirty) throw new Exception("Exit verification and open saved scene in Edit Mode.");
        string restore = original.path;
        File.WriteAllText(Report, "M29-30 final production audit Unity " + Application.unityVersion + "\n");
        Check(!EditorApplication.isCompiling, "Actual Unity project compilation complete");
        Check(string.IsNullOrEmpty(SessionState.GetString(ReleaseVerification.Isolated, "")), "Temporary save routing cleared");
        Check(!AssetDatabase.IsValidFolder(ReleaseVerification.FixtureRoot), "Temporary benchmark scenes removed");
        foreach (string key in new[] { "Audio.Master", "Audio.Music", "Audio.SFX", "Audio.UI" })
            Check(PlayerPrefs.HasKey(key) == SessionState.GetBool(preferenceBaseline + ".Had." + key, false) && (!PlayerPrefs.HasKey(key) || Mathf.Approximately(PlayerPrefs.GetFloat(key), SessionState.GetFloat(preferenceBaseline + ".Value." + key, -1))), key + ": original existence and value restored");
        Check(EditorBuildSettings.scenes.Length >= 2 && EditorBuildSettings.scenes[0].enabled && EditorBuildSettings.scenes[0].path.EndsWith("MainMenu.unity") && EditorBuildSettings.scenes[1].enabled && EditorBuildSettings.scenes[1].path.EndsWith("GameScene.unity") && EditorBuildSettings.scenes.All(s => !s.path.Contains("Fixture") && !s.path.Contains("Benchmark")), "Production build list MainMenu0/GameScene1 and no fixture");
        Check(QualitySettings.names[QualitySettings.GetQualityLevel()] == "PC" && QualitySettings.vSyncCount == 0, "Original PC quality/VSync restored");
        foreach (string layer in new[] { "Ground", "EnemyPath", "BuildObstacle", "Tower", "Enemy" }) Check(LayerMask.NameToLayer(layer) >= 0, layer + " layer preserved");
        try
        {
            foreach (string name in new[] { "MainMenu", "GameScene" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + ".unity"); var roots = scene.GetRootGameObjects();
                var services = roots.SelectMany(r => r.GetComponentsInChildren<AudioManager>(true)).ToArray();
                Check(services.Length == 1 && Ref(services[0], "catalog") != null, name + ": one configured audio service");
                Check(roots.SelectMany(r => r.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true)).Count() == 1, name + ": one EventSystem");
                Check(roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), name + ": no missing scripts");
                Check(!File.ReadAllText(scene.path).Contains("ReleaseProbe") && !File.ReadAllText(scene.path).Contains("Benchmark0"), name + ": no benchmark component/reference");
                if (name == "MainMenu") continue;
                T Find<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
                Check(Int(Find<GoldManager>(), "startingGold") == 350, "Starting gold350"); Check(Int(Find<CastleHealth>(), "maxHealth") == 20, "Castle maximum20");
                var waves = Find<WaveManager>(); Check(new SerializedObject(waves).FindProperty("buildPhaseDuration").floatValue == 20, "Build phase20 seconds");
                Check(Ref(waves, "waveData").name == "WD_StandardExpedition" && Ref(waves, "enemyRoster").name == "ER_Standard" && Ref(waves, "bossRoster").name == "BR_Standard", "Standard production wave/enemy/boss references");
                var data = (ExpeditionWaveData)Ref(waves, "waveData"); Check(data.WaveCount == 20 && Enumerable.Range(1, 20).Where(i => data.GetWave(i).IsBossWave).SequenceEqual(new[] { 5, 10, 15, 20 }), "Twenty waves with bosses5/10/15/20");
                var generator = new SerializedObject(Find<ExpeditionMapGenerator>()); Check(generator.FindProperty("generateOnStart").boolValue && !generator.FindProperty("useFixedSeed").boolValue && generator.FindProperty("forcedTheme").objectReferenceValue == null && generator.FindProperty("themes").arraySize == 3, "Normal random procedural generation/all3 themes/no override");
                Check(!new SerializedObject(Find<EnemySpawner>()).FindProperty("logSpawnStats").boolValue && !new SerializedObject(Find<ProjectilePool>()).FindProperty("logPoolActivity").boolValue, "Production spawn/projectile logging disabled"); Check(Find<EnemySpawnTester>() != null, "EnemySpawnTester preserved");
            }
            foreach (string kind in new[] { "Archer", "Cannon", "Frost", "Arcane", "WarBanner", "Storm" })
            {
                var data = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_" + kind + ".asset");
                Check(data != null && data.MaxLevel == 3 && data.TryGetLevel(2, out _) && data.TryGetLevel(3, out _), kind + ": three valid production levels");
                Check(data.TowerPrefab.GetComponent<TowerInstance>() != null && data.TowerPrefab.GetComponent<TowerAttack>() != null && data.TowerPrefab.GetComponent<TowerTargeting>() != null && Ref(data.TowerPrefab.GetComponent<TowerAttack>(), "towerData") == data && Ref(data.TowerPrefab.GetComponent<TowerAttack>(), "firePoint") != null, kind + ": paid tower/combat/data/FirePoint references intact");
                Check(data.PreviewPrefab.GetComponentsInChildren<MonoBehaviour>(true).Length == 0 && data.PreviewPrefab.GetComponentsInChildren<Collider>(true).Length == 0, kind + ": preview remains artwork only");
            }
            foreach (string kind in new[] { "Goblin", "Wolf", "Golem", "Shaman", "GoblinKing", "AlphaWolf", "AncientGolem", "CorruptedTitan" })
            {
                var data = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Project/ScriptableObjects/Enemies/ED_" + kind + ".asset"); var prefab = data.EnemyPrefab;
                Check(prefab.GetComponent<EnemyHealth>() != null && prefab.GetComponent<EnemyMovement>() != null && prefab.GetComponent<CapsuleCollider>().enabled && prefab.gameObject.layer == LayerMask.NameToLayer("Enemy"), kind + ": health/movement/capsule/layer intact");
            }
            var prefabPaths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var missingScriptPrefabs = prefabPaths.Where(path => AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Transform>(true).Any(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)).ToArray();
            Check(prefabPaths.Length > 0 && missingScriptPrefabs.Length == 0, "All " + prefabPaths.Length + " custom prefabs contain no missing scripts" + (missingScriptPrefabs.Length == 0 ? "" : ": " + string.Join(", ", missingScriptPrefabs)));
            Check(ExpeditionRewardCalculator.Calculate(true, 20, 357) == 175 && ExpeditionRewardCalculator.Calculate(false, 20, 1000) == 0 && ProgressionSaveSystem.GachaCost == 100, "Unchanged crystal reward formula/defeat0/gacha100");
        }
        finally { EditorSceneManager.OpenScene(restore); }
        long before = GC.GetAllocatedBytesForCurrentThread(); var known = new byte[4096]; GC.KeepAlive(known); long observed = GC.GetAllocatedBytesForCurrentThread() - before;
        int[] gcBefore = { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) }; GC.Collect(); int[] gcAfter = { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
        File.WriteAllText("Library/M29-30/gc-counter-calibration.json", JsonUtility.ToJson(new Calibration { threadAllocationCounterSupported = observed >= 4096, knownAllocationBytes = 4096, observedBytes = observed, collectionCounterObservedKnownCollect = gcAfter.Where((v, i) => v > gcBefore[i]).Any(), before = gcBefore, after = gcAfter }, true));
        var lines = File.ReadAllLines(Report); int pass = lines.Count(l => l.StartsWith("PASS ")), fail = lines.Count(l => l.StartsWith("FAIL ")); File.AppendAllText(Report, $"RESULT: {pass} passed, {fail} failures\n"); Debug.Log($"M29-30 final production audit: {pass} passed, {fail} failures.");
    }
    [Serializable] class Calibration { public bool threadAllocationCounterSupported, collectionCounterObservedKnownCollect; public int knownAllocationBytes; public long observedBytes; public int[] before, after; }
    static Object Ref(Object o, string name) => new SerializedObject(o).FindProperty(name).objectReferenceValue;
    static int Int(Object o, string name) => new SerializedObject(o).FindProperty(name).intValue;
    static void Check(bool value, string message) => File.AppendAllText(Report, (value ? "PASS " : "FAIL ") + message + "\n");
}
