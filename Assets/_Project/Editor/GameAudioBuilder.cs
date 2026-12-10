using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class GameAudioBuilder
{
    public const string CatalogPath = "Assets/_Project/Audio/AC_Game.asset";
    const string Root = "Assets/_Project/Audio/";
    [MenuItem("Tools/ExpeditionDefenders/Milestone 28.3/Integrate Audio Assets and Observers")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || (scene.name != "GameScene" && scene.name != "MainMenu")) throw new Exception("Open saved GameScene/MainMenu in Edit Mode.");
        string restore = scene.path;
        AssetDatabase.Refresh();
        foreach (var id in AssetDatabase.FindAssets("t:AudioClip", new[] { Root }))
        {
            string path = AssetDatabase.GUIDToAssetPath(id); var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            bool music = path.Contains("/Music/"); var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = music ? .7f : .75f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = !music;
            importer.defaultSampleSettings = settings; importer.forceToMono = true;
            importer.loadInBackground = music; importer.SaveAndReimport();
        }
        var catalog = AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(CatalogPath);
        if (catalog == null) { catalog = ScriptableObject.CreateInstance<GameAudioCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath); }
        catalog.menuMusic = Clip("Music/EmeraldFrontier"); catalog.expeditionMusic = Clip("Music/MarchOfTheDefenders"); catalog.musicGain = .55f;
        catalog.entries = ((AudioCue[])Enum.GetValues(typeof(AudioCue))).Select(cue =>
        {
            bool ui = cue >= AudioCue.UIHover; bool terminal = cue == AudioCue.Victory || cue == AudioCue.Defeat;
            bool combat = cue <= AudioCue.EnemyDeath; bool critical = cue >= AudioCue.CastleDamage && cue <= AudioCue.TitanSummon;
            return new GameAudioCatalog.Entry
            {
                cue = cue, clip = Clip((ui ? "UI/" : "SFX/") + cue), bus = ui ? AudioBus.UI : terminal ? AudioBus.Terminal : AudioBus.Gameplay,
                gain = terminal ? .18f : cue == AudioCue.UIHover ? .045f : cue == AudioCue.CannonImpact ? .11f : .09f,
                priority = terminal ? 0 : ui ? (cue == AudioCue.UIHover ? 230 : cue == AudioCue.UIClick ? 180 : cue == AudioCue.UnlockReveal ? 5 : 40) : critical ? 25 : combat ? 170 : 65,
                minimumInterval = terminal ? 0 : cue == AudioCue.Invalid || cue == AudioCue.InsufficientGold || cue == AudioCue.UIFail ? .4f : cue == AudioCue.StormImpact ? .09f : cue == AudioCue.EnemyDeath ? .09f : cue == AudioCue.UIHover ? .07f : combat ? .035f : .05f,
                maximumVoices = terminal ? 1 : cue == AudioCue.EnemyDeath || cue == AudioCue.StormImpact ? 2 : 3,
                pitchVariation = combat && cue != AudioCue.BannerActivate ? .025f : 0
            };
        }).ToArray();
        if (catalog.menuMusic == null || catalog.expeditionMusic == null || catalog.entries.Any(e => e.clip == null)) throw new Exception("Missing generated audio clip.");
        EditorUtility.SetDirty(catalog);
        Prefab("Assets/_Project/Prefabs/UI/AudioService.prefab", root => Ref(root.GetComponent<AudioManager>(), "catalog", catalog));
        foreach (string tower in new[] { "Archer", "Cannon", "Frost", "Arcane", "WarBanner", "Storm" })
            Prefab("Assets/_Project/Prefabs/Towers/Tower_" + tower + ".prefab", root => Ensure<TowerAudioFeedback>(root));
        string[] names = { "Arrow", "Cannonball", "Frost" }; AudioCue[] impacts = { AudioCue.ArcherImpact, AudioCue.CannonImpact, AudioCue.FrostImpact };
        for (int i = 0; i < names.Length; i++) { var cue = impacts[i]; Prefab("Assets/_Project/Prefabs/Projectiles/Projectile_" + names[i] + ".prefab", root => EnumRef(Ensure<ProjectileAudioFeedback>(root), "impactCue", (int)cue)); }
        AssetDatabase.SaveAssets();
        foreach (string name in new[] { "MainMenu", "GameScene" })
        {
            var opened = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + ".unity");
            // Opening a scene can unload assets referenced only by the authoring method's stack.
            // Resolve the persistent catalog after each scene load instead of retaining that handle.
            var sceneCatalog = AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(CatalogPath);
            var audio = Find<AudioManager>(); Ref(audio, "catalog", sceneCatalog); EditorUtility.SetDirty(audio);
            if (sceneCatalog == null || new SerializedObject(audio).FindProperty("catalog").objectReferenceValue != sceneCatalog)
                throw new Exception(name + ": audio catalog assignment failed.");
            var controller = Find<SceneAudioController>(); if (controller == null) controller = new GameObject("SceneAudio").AddComponent<SceneAudioController>();
            Ref(controller, "game", Find<GameManager>()); Ref(controller, "waves", Find<WaveManager>()); Ref(controller, "spawner", Find<EnemySpawner>()); Ref(controller, "castle", Find<CastleHealth>());
            Ref(controller, "placement", Find<TowerPlacement>()); Ref(controller, "mainMenu", Find<MainMenuUI>()); Ref(controller, "expeditionMenu", Find<ExpeditionMenuUI>()); Ref(controller, "summoning", Find<TowerSummoningUI>());
            foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var feedback = Ensure<UIButtonAudio>(button.gameObject);
                bool confirm = button.name.IndexOf("Confirm", StringComparison.OrdinalIgnoreCase) >= 0 || button.name.IndexOf("Continue", StringComparison.OrdinalIgnoreCase) >= 0;
                EnumRef(feedback, "clickCue", (int)(confirm ? AudioCue.UIConfirm : AudioCue.UIClick));
            }
            EditorSceneManager.MarkSceneDirty(opened); EditorSceneManager.SaveScene(opened);
        }
        AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(restore);
        File.WriteAllText("Library/M28.3-Authoring.txt", "Audio catalog, 36 imported clips, six tower observers, three projectile observers, two scene controllers and button audio saved.\n");
        Debug.Log("Milestone28.3 audio integration saved.");
    }
    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + name + ".wav");
    static T Find<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();
    static T Ensure<T>(GameObject go) where T : Component => go.GetComponent<T>() ?? go.AddComponent<T>();
    static void Prefab(string path, Action<GameObject> configure) { var root = PrefabUtility.LoadPrefabContents(path); try { configure(root); PrefabUtility.SaveAsPrefabAsset(root, path); } finally { PrefabUtility.UnloadPrefabContents(root); } }
    static void Ref(Object o, string name, Object value) { var so = new SerializedObject(o); so.FindProperty(name).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void EnumRef(Object o, string name, int value) { var so = new SerializedObject(o); so.FindProperty(name).enumValueIndex = value; so.ApplyModifiedPropertiesWithoutUndo(); }
}
