using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class GameAudioAudit
{
    const string Report = "Library/M28.3-ProductionAudit.txt";
    [MenuItem("Tools/ExpeditionDefenders/Milestone 28.3/Verify Saved Audio Configuration")]
    public static void Run() => RunWithBaseline("M283");
    public static void RunWithBaseline(string preferenceBaseline)
    {
        var active = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || active.isDirty) throw new Exception("Save current scene and exit Play Mode first.");
        File.WriteAllText(Report, "Unity " + Application.unityVersion + " saved audio/production audit\n");
        Check(!EditorApplication.isCompiling, "Unity compilation completed");
        Check(string.IsNullOrEmpty(SessionState.GetString("ExpeditionDefenders.IsolatedSaveDirectory", "")), "Isolated test save routing cleared");
        foreach (string key in new[] { "Audio.Master", "Audio.Music", "Audio.SFX", "Audio.UI" })
            Check(PlayerPrefs.HasKey(key) == SessionState.GetBool(preferenceBaseline + ".Had." + key, false) && (!PlayerPrefs.HasKey(key) || Mathf.Approximately(PlayerPrefs.GetFloat(key), SessionState.GetFloat(preferenceBaseline + ".Value." + key, -1))), key + ": original preference existence/value restored");
        Check(EditorBuildSettings.scenes.Length >= 2 && EditorBuildSettings.scenes[0].enabled && EditorBuildSettings.scenes[0].path.EndsWith("MainMenu.unity") && EditorBuildSettings.scenes[1].enabled && EditorBuildSettings.scenes[1].path.EndsWith("GameScene.unity"), "MainMenu0/GameScene1 build indices preserved");
        string restore = active.path;
        try
        {
            foreach (string name in new[] { "MainMenu", "GameScene" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + ".unity");
                Check(Object.FindObjectsByType<SceneAudioController>(FindObjectsSortMode.None).Length == 1, name + ": one scene audio controller");
                var service = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<AudioManager>(true)).SingleOrDefault(); Check(service != null && Ref(service, "catalog") != null, name + ": catalog reference assigned");
                Check(Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(b => b.GetComponent<UIButtonAudio>() != null), name + ": authored buttons have audio observers");
                Check(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), name + ": no missing scripts in saved hierarchy");
                if (name == "GameScene")
                {
                    Check(Int(Object.FindFirstObjectByType<GoldManager>(), "startingGold") == 350 && Int(Object.FindFirstObjectByType<CastleHealth>(), "maxHealth") == 20, "Production350 gold/20 castle HP");
                    var waves = Object.FindFirstObjectByType<WaveManager>(); Check(new SerializedObject(waves).FindProperty("buildPhaseDuration").floatValue == 20, "Production20-second build phase");
                    Check(Ref(waves, "waveData").name == "WD_StandardExpedition" && Ref(waves, "enemyRoster").name == "ER_Standard" && Ref(waves, "bossRoster").name == "BR_Standard", "Production wave/enemy/boss references");
                    var map = new SerializedObject(Object.FindFirstObjectByType<ExpeditionMapGenerator>()); Check(map.FindProperty("generateOnStart").boolValue && !map.FindProperty("useFixedSeed").boolValue && map.FindProperty("forcedTheme").objectReferenceValue == null, "Production random generation/no forced theme");
                    Check(!new SerializedObject(Object.FindFirstObjectByType<EnemySpawner>()).FindProperty("logSpawnStats").boolValue, "Spawn statistics logging disabled");
                    Check(Object.FindFirstObjectByType<EnemySpawnTester>(FindObjectsInactive.Include) != null, "EnemySpawnTester preserved");
                }
            }
            foreach (string kind in new[] { "Archer", "Cannon", "Frost", "Arcane", "WarBanner", "Storm" })
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Towers/Tower_" + kind + ".prefab");
                Check(root.GetComponent<TowerAudioFeedback>() != null && root.GetComponentsInChildren<AudioSource>(true).Length == 0, kind + ": tower observer with no local audio source");
                var preview = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Towers/Tower_" + kind + "_Preview.prefab");
                Check(preview.GetComponentsInChildren<MonoBehaviour>(true).Length == 0 && preview.GetComponentsInChildren<Collider>(true).Length == 0, kind + ": preview remains artwork only");
            }
        }
        finally { EditorSceneManager.OpenScene(restore); }
        var lines = File.ReadAllLines(Report); int pass = lines.Count(l => l.StartsWith("PASS ")), fail = lines.Count(l => l.StartsWith("FAIL "));
        File.AppendAllText(Report, $"RESULT: {pass} passed, {fail} failures\n"); Debug.Log($"M28.3 saved configuration audit: {pass} passed, {fail} failures.");
    }
    static Object Ref(Object owner, string field) => new SerializedObject(owner).FindProperty(field).objectReferenceValue;
    static int Int(Object owner, string field) => new SerializedObject(owner).FindProperty(field).intValue;
    static void Check(bool value, string why) => File.AppendAllText(Report, (value ? "PASS " : "FAIL ") + why + "\n");
}
