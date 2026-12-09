using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class EnvironmentThemeRegression
{
    const string Session = "M183.Active", Phase = "M183.Phase", Report = "Library/M18.3-Regression.txt";
    const string ScenePath = "Assets/_Project/Scenes/GameScene.unity";
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static IEnumerator routine;
    static double deadline;
    static bool legacy;
    static EnvironmentThemeRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 18.3/Rebuild and Run Theme Regression")]
    static void RebuildRun() { EnvironmentThemeBuilder.Build(); Run(); }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 18.3/Run Theme Regression")]
    static void Run()
    {
        Guard(); File.WriteAllText(Report, "Milestone18.3 executed Play Mode regression\n");
        SessionState.SetBool(Session, true); SessionState.SetInt(Phase, 0); EditorApplication.isPlaying = true;
    }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 18.3/Run Earlier Management Regression (Authored Map)")]
    static void Management() { Legacy("management"); }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 18.3/Run Earlier Combat Regression (Authored Map)")]
    static void Combat() { Legacy("combat"); }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 18.3/Run Earlier Enemy Regression (Authored Map)")]
    static void Enemies() { Legacy("enemy"); }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 18.3/Run Earlier Boss Regression (Authored Map)")]
    static void Bosses() { Legacy("boss"); }
    static void Legacy(string name)
    {
        Guard(); SessionState.SetString("M183.Legacy", name);
        if (name == "management") { SessionState.SetString("M163.Run", name); SessionState.SetBool("M13Regression.Run", true); }
        else if (name == "combat") { SessionState.SetString("M163.Run", name); SessionState.SetBool("TowerPolishRegression.Run", true); }
        else if (name == "enemy") SessionState.SetString("M163.Run", "visual");
        else SessionState.SetBool("M173.Run", true);
        EditorApplication.isPlaying = true;
    }
    static void Guard()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != ScenePath)
            throw new Exception("Save GameScene in Edit Mode before environment tests. Test configuration is runtime-only.");
    }
    static EnvironmentTheme Theme(int i) => AssetDatabase.LoadAssetAtPath<EnvironmentTheme>("Assets/_Project/ScriptableObjects/EnvironmentThemes/ET_" + new[] { "EmeraldForest", "ScorchedCanyon", "FrozenHighlands" }[i] + ".asset");
    static void State(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            string mode = SessionState.GetString("M183.Legacy", "");
            if (!SessionState.GetBool(Session, false) && mode == "") return;
            var generator = Object.FindFirstObjectByType<ExpeditionMapGenerator>(); int phase = SessionState.GetInt(Phase, 0);
            Field(generator, "generateOnStart", mode == "" && phase != 6); Field(generator, "useFixedSeed", true); Field(generator, "fixedSeed", phase == 5 ? 54321 : 12345);
            if (mode == "")
            {
                Field(generator, "forcedTheme", phase < 3 ? Theme(phase) : phase == 3 ? Theme(0) : phase == 5 ? Theme(1) : null);
                if (phase == 7) Field(generator, "waypointPath", null);
                if (phase == 8) Field(generator, "themes", Array.Empty<EnvironmentTheme>());
            }
            return;
        }
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            legacy = SessionState.GetString("M183.Legacy", "") != "";
            if (legacy || !SessionState.GetBool(Session, false)) return;
            deadline = EditorApplication.timeSinceStartup + 150; Application.logMessageReceived += Log;
            routine = Test(SessionState.GetInt(Phase, 0)); EditorApplication.update += Tick;
        }
        if (state == PlayModeStateChange.ExitingPlayMode && routine != null)
        { routine = null; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; }
        if (state != PlayModeStateChange.EnteredEditMode) return;
        string legacyName = SessionState.GetString("M183.Legacy", "");
        if (legacyName != "")
        {
            string source = legacyName == "management" ? "Library/Milestone13Regression.txt" : legacyName == "combat" ? "Library/Part12.5Regression.txt" : legacyName == "enemy" ? "Library/M16.3-VisualRegression.txt" : "Library/M17.3-BossRegression.txt";
            if (File.Exists(source)) File.Copy(source, "Library/M18.3-Legacy-" + legacyName + ".txt", true);
            SessionState.SetString("M183.Legacy", ""); EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); return;
        }
        if (!SessionState.GetBool(Session, false)) return;
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Check(!Resources.FindObjectsOfTypeAll<Mesh>().Any(m => m.name == "GeneratedRoadMesh" || m.name == "ThemedGroundSurface" || m.name == "Nonblocking Vegetation Mesh" || m.name == "Exterior Framing Mesh" || m.name == "Nonbuildable Boundary Mesh"), "Scene reload releases generated road/terrain/batched art meshes");
        int next = SessionState.GetInt(Phase, 0) + 1; SessionState.SetInt(Phase, next);
        if (next <= 8) EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        else
        {
            SessionState.SetBool(Session, false); int failures = File.ReadLines(Report).Count(l => l.StartsWith("FAIL "));
            File.AppendAllText(Report, "RESULT: " + failures + " failures\n"); Debug.Log("M18.3 theme regression finished: " + failures + " failures.");
        }
    }
    static void Tick()
    {
        try { if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Theme phase timeout"); if (routine.MoveNext()) return; }
        catch (Exception e) { Check(false, "UNEXPECTED " + e); }
        routine = null; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; Time.timeScale = 1; EditorApplication.isPlaying = false;
    }
    static void Log(string text, string trace, LogType type)
    { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Check(false, "RUNTIME " + text + " " + trace); }
    static void Check(bool pass, string message) => File.AppendAllText(Report, (pass ? "PASS " : "FAIL ") + message + "\n");
    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Flags).GetValue(o);
    static void Field(object o, string name, object value) => o.GetType().GetField(name, Flags).SetValue(o, value);
    static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Flags).Invoke(o, args);
    static void Auto(object o, string name, object value) => o.GetType().GetProperty(name).SetValue(o, value);
    static IEnumerable Wait(float seconds, bool real = false)
    { double end = (real ? EditorApplication.timeSinceStartup : Time.timeAsDouble) + seconds; while ((real ? EditorApplication.timeSinceStartup : Time.timeAsDouble) < end) yield return null; }
    static IEnumerable InputFrames(int count)
    { int start = Time.frameCount; while (Time.frameCount - start < count) yield return null; }
    static List<Rect> Roads(Vector3[] p)
    { var list = new List<Rect>(); for (int i = 1; i < p.Length; i++) list.Add(Rect.MinMaxRect(Mathf.Min(p[i - 1].x, p[i].x) - 1.5f, Mathf.Min(p[i - 1].z, p[i].z) - 1.5f, Mathf.Max(p[i - 1].x, p[i].x) + 1.5f, Mathf.Max(p[i - 1].z, p[i].z) + 1.5f)); return list; }
    static Rect Expand(Rect r, float v) => Rect.MinMaxRect(r.xMin - v, r.yMin - v, r.xMax + v, r.yMax + v);
    static bool RouteValid(Vector3[] p)
    {
        if (p.Length != 10 || p[0].x != -20 || p[9].x != 20 || p.Any(v => v.y != 0 || Mathf.Abs(v.z) > 14)) return false;
        float length = ProceduralRouteGenerator.CalculateLength(p); if (length < 68 || length > 96) return false;
        for (int i = 1; i < p.Length; i++) if ((p[i].x != p[i - 1].x && p[i].z != p[i - 1].z) || p[i] == p[i - 1] || p[i].x < p[i - 1].x) return false;
        var rects = Roads(p); for (int i = 0; i < rects.Count; i++) for (int j = i + 2; j < rects.Count; j++) if (rects[i].Overlaps(rects[j])) return false;
        return true;
    }
    static string Signature(IEnumerable<Vector3> vertices)
    {
        // Exact float values; format fixed culture to keep reports reproducible on macOS.
        var builder = new StringBuilder(); foreach (var v in vertices) builder.Append(v.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append('/').Append(v.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append('/').Append(v.z.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(';');
        using (var sha = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString())));
    }
    static void ClearEnemies() { foreach (var h in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) h.TakeDamage(1000000); }
    static void PlaceOnSegment(EnemyMovement e, WaypointPath path, int index)
    {
        e.enabled = true; e.transform.position = path.GetWaypoint(index); Field(e, "waypointIndex", index + 1);
        float distance = 0; for (int i = 1; i <= index; i++) distance += Vector3.Distance(path.GetWaypoint(i - 1), path.GetWaypoint(i)); Field(e, "distanceTravelled", distance);
    }
    static IEnumerator Test(int phase)
    {
        foreach (var x in Wait(.15f)) yield return x;
        var generator = Object.FindFirstObjectByType<ExpeditionMapGenerator>(); var wave = Object.FindFirstObjectByType<WaveManager>(); var spawner = Object.FindFirstObjectByType<EnemySpawner>(); var gold = Object.FindFirstObjectByType<GoldManager>(); var path = Object.FindFirstObjectByType<WaypointPath>();
        File.AppendAllText(Report, "PHASE " + phase + " " + generator.CurrentThemeName + " seed=" + generator.CurrentSeed + "\n");
        if (phase == 6 || phase == 7)
        {
            Check(!generator.IsGenerated && GameObject.Find("GeneratedExpedition") == null && Field<GameObject[]>(generator, "legacyEnvironmentRoots").All(g => g.activeSelf), phase == 6 ? "GenerateOnStart off retains original authored map" : "Invalid startup references safely retain authored map with informative validation warnings");
            Check(path.Count > 2 && path.TotalLength > 0 && wave.CanStartWave && spawner.SpawnEnemy() != null, "Fallback path, wave and enemy initialization remain functional"); yield break;
        }
        Check(generator.IsGenerated && generator.enabled && path.Count == 10, "Early initialization succeeds using enabled/activeInHierarchy validation");
        var points = Enumerable.Range(0, path.Count).Select(path.GetWaypoint).ToArray(); var expected = ProceduralRouteGenerator.Generate(generator.CurrentSeed); var roads = Roads(points);
        Check(points.SequenceEqual(expected) && RouteValid(points), "Original ten-waypoint route geometry/length/clearance constraints are preserved");
        Check(wave.RandomSeed == unchecked(generator.CurrentSeed ^ 0x4C957F2D), "Original independent enemy-selection seed stream is unchanged");
        var root = GameObject.Find("GeneratedExpedition"); var ground = root.transform.Find("Ground").GetComponent<BoxCollider>();
        Check(ground.enabled && !ground.isTrigger && ground.gameObject.layer == LayerMask.NameToLayer("Ground") && ground.bounds.size.x == 50 && ground.bounds.size.z == 50 && Mathf.Abs(ground.bounds.max.y) < .001f, "Continuous50x50 Ground collider has its non-trigger raycast surface atY0");
        bool underRoad = points.All(p => Physics.Raycast(p + Vector3.up, Vector3.down, out var hit, 2, 1 << LayerMask.NameToLayer("Ground"), QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y) < .001f);
        Check(underRoad, "Ground remains continuous underneath the entire road");
        bool coverage = true;
        foreach (var r in roads) for (float x = r.xMin + .01f; x <= r.xMax; x += .45f) for (float z = r.yMin + .01f; z <= r.yMax; z += .45f)
            coverage &= Physics.CheckSphere(new Vector3(x, .1f, z), .004f, 1 << LayerMask.NameToLayer("EnemyPath"), QueryTriggerInteraction.Collide);
        Check(coverage, "Continuous EnemyPath collider coverage includes full width, turns and end caps");
        var roadMesh = root.transform.Find("RoadSurface").GetComponent<MeshFilter>().sharedMesh;
        var visualVertices=roadMesh.vertices; var indices=roadMesh.triangles; float area=0;bool inside=true;
        for(int i=0;i<indices.Length;i+=3)
        { var a=visualVertices[indices[i]];var b=visualVertices[indices[i+1]];var c=visualVertices[indices[i+2]];area+=Vector3.Cross(b-a,c-a).magnitude*.5f;var center=(a+b+c)/3;inside &=roads.Any(r=>r.Contains(new Vector2(center.x,center.z))); }
        var xs=roads.SelectMany(r=>new[]{r.xMin,r.xMax}).Distinct().OrderBy(v=>v).ToArray();var zs=roads.SelectMany(r=>new[]{r.yMin,r.yMax}).Distinct().OrderBy(v=>v).ToArray();float collisionArea=0;
        for(int i=0;i<xs.Length-1;i++)for(int j=0;j<zs.Length-1;j++)if(roads.Any(r=>r.Contains(new Vector2((xs[i]+xs[i+1])*.5f,(zs[j]+zs[j+1])*.5f))))collisionArea+=(xs[i+1]-xs[i])*(zs[j+1]-zs[j]);
        Check(inside&&Mathf.Abs(area-collisionArea)<.05f,"Road inner-edge artwork exactly covers original collision union, without gaps or overlaps");
        var roadHash = Signature(roadMesh.vertices); string key = "M183.RoadHash";
        if (phase == 0) SessionState.SetString(key, roadHash);
        if (phase != 5 && phase != 8) Check(roadHash == SessionState.GetString(key, ""), "Same master seed retains identical visible road geometry across themes");
        else if (phase == 5) Check(roadHash != SessionState.GetString(key, ""), "Different master seed produces a different route");
        Check(roadMesh.vertices.All(v => Mathf.Abs(v.y - .02f) < .001f), "Road surface stays atY.02 without a coplanar duplicate");
        var obstacleRects = Field<List<Rect>>(generator, "obstacleFootprints");
        var obstacleHash = Signature(obstacleRects.Select(r => new Vector3(r.x, r.y, r.width)).Concat(obstacleRects.Select(r => new Vector3(r.height, 0, 0))));
        if (phase == 0) SessionState.SetString("M183.ObstacleHash", obstacleHash);
        if (phase != 5) Check(obstacleHash == SessionState.GetString("M183.ObstacleHash", ""), "Theme choice preserves exact gameplay obstacle positions and footprints");
        Check(obstacleRects.Count == generator.PlacedObstacleCount && obstacleRects.Count == 20 && obstacleRects.All(r => roads.All(road => !Expand(road, 2).Overlaps(r)) && !Expand(new Rect(points[0].x, points[0].z, 0, 0), 5.75f).Overlaps(r) && !Expand(new Rect(points[9].x, points[9].z, 0, 0), 5.75f).Overlaps(r)), "All20 complete obstacle footprints respect road clearance and protected endpoints");
        var blocks = root.transform.Cast<Transform>().Where(t => t.name.StartsWith("Obstacle_")).ToArray();
        Check(blocks.All(t => t.GetComponent<BoxCollider>().enabled && t.gameObject.layer == LayerMask.NameToLayer("BuildObstacle")), "Authoritative obstacles use primitive BuildObstacle colliders");
        if (phase == 8)
        { Check(generator.CurrentTheme == null && blocks.All(t => t.GetComponent<Renderer>().enabled), "Missing optional theme/art references retain visible valid obstacle placeholders without preventing generation"); yield break; }
        Check(generator.CurrentTheme == (phase < 3 ? Theme(phase) : phase == 3 ? Theme(0) : phase == 5 ? Theme(1) : ExpeditionEnvironmentArt.SelectTheme(12345, new[] { Theme(0), Theme(1), Theme(2) }, null)), "Forced or dedicated-seed random theme selection matches Inspector configuration");
        Check(blocks.All(t => t.GetComponentsInChildren<MeshRenderer>().Skip(1).All(r => { var b = r.bounds; var c = t.GetComponent<BoxCollider>().bounds; return b.min.x >= c.min.x - .005f && b.max.x <= c.max.x + .005f && b.min.z >= c.min.z - .005f && b.max.z <= c.max.z + .005f; })), "Rotated artwork fits inside each unchanged blocking footprint");
        var decoration = root.transform.Find("Nonblocking Vegetation"); var exterior = root.transform.Find("Exterior Framing");
        Check(decoration != null && generator.PlacedDecorationCount == generator.CurrentTheme.DecorationCount && decoration.GetComponentsInChildren<Collider>().Length == 0 && decoration.gameObject.layer == 2, "Full requested decoration layout is batched and collider-free on IgnoreRaycast");
        Check(exterior != null && exterior.GetComponentsInChildren<Collider>().Length == 0 && root.GetComponentsInChildren<Collider>().Count(c => c.gameObject.layer == LayerMask.NameToLayer("Ground")) == 1, "External framing adds no Ground colliders or out-of-map building surface");
        string artHash = Signature(decoration.GetComponent<MeshFilter>().sharedMesh.vertices);
        if (phase == 0) SessionState.SetString("M183.ForestArtHash", artHash);
        if (phase == 3) Check(artHash == SessionState.GetString("M183.ForestArtHash", ""), "Repeated same theme/seed reproduces exact decoration mesh layout");
        Check(root.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).All(r => r.sharedMaterial != null && r.sharedMaterial.shader.isSupported), "All generated environment renderers use supported assigned shaders");
        Check(Field<Transform>(generator, "portalAnchor").position == points[0] && Field<Transform>(generator, "castleAnchor").position == points[9], "Live portal/castle anchors align exactly to generated route endpoints");
        Check(Vector3.Dot(Field<Transform>(generator, "portalRoot").forward, (points[1] - points[0]).normalized) > .99f && Vector3.Dot(Field<Transform>(generator, "castleRoot").forward, (points[9] - points[8]).normalized) > .99f, "Existing portal and castle artwork orient to the generated route");
        if (phase == 0) AlgorithmChecks(generator);
        if (phase >= 3) yield break;
        // Actual build system on the generated ground, with temporary Play Mode funds.
        wave.enabled = false; ClearEnemies(); gold.AddGold(2000);
        var placement = Object.FindFirstObjectByType<TowerPlacement>(); var pointer = Object.FindFirstObjectByType<GroundPointer>(); pointer.enabled = false; Auto(pointer, "GroundNormal", Vector3.up);
        var towers = new List<TowerInstance>();
        foreach (string kind in new[] { "Archer", "Cannon", "Frost" })
        {
            var data = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_" + kind + ".asset"); placement.BeginPlacement(data);
            bool found = false; Vector3 location = Vector3.zero;
            for (float radius = 2; radius <= 24 && !found; radius += 2) for (int i = 0; i < 40 && !found; i++)
            { float a = i * 2 * Mathf.PI / 40; var p = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius); if ((bool)Call(placement, "IsPlacementValid", p)) { location = p; found = true; } }
            Check(found, kind + " has usable open free-form building space"); if (!found) yield break;
            int money = gold.CurrentGold; Call(placement, "PlaceTower", location); var instance = placement.GetComponentsInChildren<TowerInstance>().Last(); towers.Add(instance); instance.GetComponent<TowerAttack>().enabled = false;
            Check(instance.IsConstructed && instance.Data == data && gold.CurrentGold == money - data.Cost && !(bool)Call(placement, "IsPlacementValid", location), kind + " actual purchase uses correct prefab/cost and prevents tower overlap");
        }
        Check(!(bool)Call(placement, "IsPlacementValid", points[4]) && !(bool)Call(placement, "IsPlacementValid", blocks[0].position) && !(bool)Call(placement, "IsPlacementValid", new Vector3(26, 0, 0)), "Placement rejects enemy road, physical obstacles and battlefield exterior");
        var beforeDecoration = new List<bool>(); var sample = new List<Vector3>();
        for (int x = -22; x <= 22; x += 4) for (int z = -22; z <= 22; z += 4) { var p = new Vector3(x, 0, z); sample.Add(p); beforeDecoration.Add((bool)Call(placement, "IsPlacementValid", p)); }
        decoration.gameObject.SetActive(false); Physics.SyncTransforms(); bool cosmetic = sample.Select(p => (bool)Call(placement, "IsPlacementValid", p)).SequenceEqual(beforeDecoration); decoration.gameObject.SetActive(true);
        Check(cosmetic, "Toggling decorative vegetation cannot change otherwise legal placements"); placement.CancelPlacement();
        var goblin = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Project/ScriptableObjects/Enemies/ED_Goblin.asset");
        var enemy = spawner.SpawnEnemy(goblin, EnemyDifficulty.Calculate(goblin, 1)); float progress = enemy.PathProgress; Vector3 oldPos = enemy.transform.position;
        foreach (var x in Wait(.3f)) yield return x;
        Check(enemy.PathProgress > progress && enemy.transform.position != oldPos && Vector3.Distance(enemy.transform.position, points[0]) > .5f, "Real pooled enemy movement follows the generated route and advances PathProgress");
        ClearEnemies(); foreach (var x in Wait(1.1f)) yield return x;
        enemy = spawner.SpawnEnemy(goblin, EnemyDifficulty.Calculate(goblin, 1)); enemy.enabled = false; enemy.transform.position = towers[0].transform.position + Vector3.forward * 2; var health = enemy.GetComponent<EnemyHealth>();
        var healthSteps = new List<float>(); health.OnHealthChanged += h => healthSteps.Add(h.CurrentHealth); int startGold = gold.CurrentGold; towers[0].GetComponent<TowerAttack>().enabled = true;
        foreach (var x in Wait(4.3f)) yield return x;
        Check(healthSteps.SequenceEqual(new[] { 75f, 50f, 25f, 0f }) && !enemy.gameObject.activeSelf && gold.CurrentGold == startGold + 10, "Constructed Archer acquires moved collider, hits25 four times, pools kill and awards exactly10"); towers[0].GetComponent<TowerAttack>().enabled = false;
        foreach (var tower in towers)
        {
            int money = gold.CurrentGold, cost = tower.NextUpgrade.Cost; Check(tower.TryUpgrade() && gold.CurrentGold == money - cost && tower.Level == 2, tower.Data.TowerName + " upgrades through existing economy");
        }
        var sell = towers[2]; int sellGold = gold.CurrentGold, refund = sell.SellValue; Check(sell.TrySell() && gold.CurrentGold == sellGold + refund && !sell.TrySell(), "Selling refunds the existing70% investment exactly once");
        // Populate screenshot through existing pools. Temporary segment poses still use the real generated path.
        for (int i = 0; i < 8; i++) { var e = spawner.SpawnEnemy(goblin, EnemyDifficulty.Calculate(goblin, 1)); PlaceOnSegment(e, path, 2 + i % 5); }
        var camera = Camera.main; var controller = Object.FindFirstObjectByType<CameraController>(); controller.enabled = false; float zoom = camera.orthographicSize;
        ScreenCapture.CaptureScreenshot("Library/M18.3-" + new[] { "EmeraldForest", "ScorchedCanyon", "FrozenHighlands" }[phase] + "-GameView.png"); foreach (var x in Wait(.1f)) yield return x;
        camera.orthographicSize = 20; ScreenCapture.CaptureScreenshot("Library/M18.3-" + new[] { "EmeraldForest", "ScorchedCanyon", "FrozenHighlands" }[phase] + "-Wide.png"); foreach (var x in Wait(.1f)) yield return x;
        camera.orthographicSize = zoom; controller.enabled = true; ClearEnemies(); foreach (var x in Wait(1.1f)) yield return x;
        var roster = Field<BossRoster>(wave, "bossRoster"); var effects = Object.FindFirstObjectByType<CombatEffectPool>();
        foreach (int number in new[] { 5, 10, 15, 20 })
        {
            int summons = 0; var def = roster.GetBoss(number);
            var boss = spawner.SpawnBoss(def, EnemyDifficulty.Calculate(def.EnemyData, number), (d, count) => { summons += count; for (int i = 0; i < count; i++) { var reinforcement = spawner.SpawnEnemy(d, EnemyDifficulty.Calculate(d, number)); reinforcement.enabled = true; } });
            var h = boss.GetComponent<EnemyHealth>(); var ability = boss.GetComponent<BossAbilityController>(); var bossHUD = Object.FindFirstObjectByType<BossHUD>();
            Check(bossHUD.BoundHealth == h && h.MaxHealth == EnemyDifficulty.Calculate(def.EnemyData, number).MaxHealth, def.EnemyData.EnemyName.Trim() + " spawns with scaled stats and bound health bar on generated route");
            boss.enabled = false;
            if (number == 5)
            { Time.timeScale = 4; foreach (var x in Wait(8.15f)) yield return x; Time.timeScale = 1; Check(summons == 2 && spawner.ActiveCount == 3, "King summons exactly two pooled reinforcements on procedural map"); }
            if (number == 10)
            { Time.timeScale = 4; foreach (var x in Wait(6.15f)) yield return x; Time.timeScale = 1; boss.GetComponent<EnemyStatusEffects>().ApplySlow(.4f, 3); Check(ability.IsSpeedBurstActive && boss.GetComponent<BossVisualFeedback>().BurstVisible && Mathf.Approximately(boss.EffectiveMoveSpeed, boss.BaseMoveSpeed * 1.6f * .6f), "Alpha burst and Frost combination preserve effective speed and VFX"); }
            if (number == 15) { float hp = h.CurrentHealth; h.TakeDamage(100); Check(h.CurrentHealth == hp - 75, "Golem resistance remains exactly25%"); }
            if (number == 20) { h.TakeDamage(h.MaxHealth * .6f); Check(summons == 6 && spawner.ActiveCount == 7, "Titan multi-threshold hit summons six tracked Wolves once"); }
            var reinforcements = Object.FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None).Where(e => e != boss).ToArray();
            float[] previous = reinforcements.Select(e => e.PathProgress).ToArray(); foreach (var x in Wait(.1f)) yield return x;
            Check(reinforcements.Select((e, i) => e.PathProgress > previous[i]).All(v => v), "Summoned reinforcements follow generated waypoints");
            int fx = effects.ActiveCount; ClearEnemies();
            Check(bossHUD.BoundHealth == null && effects.ActiveCount > fx, "Boss HUD clears immediately and independent death VFX survive pooling"); foreach (var x in Wait(1.1f)) yield return x;
        }
        // Existing UI, pause, wave clearing and defeat on generated route using runtime-only short wave data.
        var original = Field<ExpeditionWaveData>(wave, "waveData"); var shortData = Object.Instantiate(original); Field(shortData, "waves", new[] { new WaveDefinition(2, .1f, 30), new WaveDefinition(1, .1f, 30) }); Field(wave, "waveData", shortData); Field(wave, "buildPhaseDuration", 1.2f); Auto(wave, "BuildTimeRemaining", 1.2f); wave.enabled = true;
        var start = Field<Button>(Object.FindFirstObjectByType<WaveHUD>(), "startWaveButton"); foreach (var x in Wait(.05f)) yield return x;
        var pixel = RectTransformUtility.WorldToScreenPoint(null, start.GetComponent<RectTransform>().position);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = pixel, buttons = 1 }); foreach (var x in InputFrames(3)) yield return x; InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = pixel }); foreach (var x in InputFrames(3)) yield return x; foreach (var x in Wait(.2f)) yield return x;
        Check(wave.SpawnedThisWave == 2 && wave.CurrentState == WaveState.Clearing, "Actual Start Wave HUD click starts generated-route expedition");
        ClearEnemies(); foreach (var x in Wait(.08f)) yield return x; float build = wave.BuildTimeRemaining; Time.timeScale = 0; foreach (var x in Wait(.1f, true)) yield return x;
        Check(wave.IsBuildPhase && build == wave.BuildTimeRemaining && !start.interactable, "Build countdown and Start Wave respect pause on all themes"); Time.timeScale = 1;
        foreach (var x in Wait(1.4f)) yield return x; Check(wave.CurrentWaveNumber == 2 && wave.IsWaveActive, "Build countdown automatically starts next procedural-map wave");
        ClearEnemies(); wave.enabled = false;
        var titanDef = roster.GetBoss(20); var titan = spawner.SpawnBoss(titanDef, EnemyDifficulty.Calculate(titanDef.EnemyData, 20), null); PlaceOnSegment(titan, path, 8); titan.transform.position = Vector3.MoveTowards(points[9], points[8], .005f); Field(titan, "waypointIndex", 9); Field(titan, "distanceTravelled", path.TotalLength - .005f);
        int escapeGold = gold.CurrentGold; foreach (var x in Wait(.12f, true)) yield return x;
        Check(Object.FindFirstObjectByType<CastleHealth>().IsDestroyed && Time.timeScale == 0 && gold.CurrentGold == escapeGold && spawner.SpawnEnemy() == null, "Titan escape destroys full-health castle, pays no gold and stops spawning/defeated combat");
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "No missing scripts in generated environment, enemies, towers or HUD");
        File.AppendAllText(Report, "INFO " + generator.CurrentThemeName + ": renderers=" + root.GetComponentsInChildren<Renderer>().Count(r => r.enabled) + " decorations=" + generator.PlacedDecorationCount + " owned meshes=" + Field<List<Mesh>>(generator, "ownedMeshes").Count + "\n");
    }
    static void AlgorithmChecks(ExpeditionMapGenerator generator)
    {
        var state = UnityEngine.Random.state; bool valid = true, repeat = true; var selection = new HashSet<EnvironmentTheme>();
        for (int seed = 0; seed < 2048; seed++)
        { var p = ProceduralRouteGenerator.Generate(seed); valid &= RouteValid(p); repeat &= p.SequenceEqual(ProceduralRouteGenerator.Generate(seed)); selection.Add(ExpeditionEnvironmentArt.SelectTheme(seed, new[] { Theme(0), Theme(1), Theme(2) }, null)); }
        Check(valid && repeat, "2048 actual route-generator seeds are deterministic, constrained and non-self-intersecting with road-width clearance");
        Check(selection.Count == 3 && JsonUtility.ToJson(state) == JsonUtility.ToJson(UnityEngine.Random.state), "Dedicated theme stream covers all three themes without changing UnityEngine.Random global state");
        bool footprints = true;
        for (int seed = 0; seed < 128; seed++)
        {
            var go = new GameObject("Isolated obstacle sampler fixture"); go.SetActive(false); var fixture = go.AddComponent<ExpeditionMapGenerator>();
            Auto(fixture, "CurrentSeed", seed); Field(fixture, "generatedRoot", go); var points = ProceduralRouteGenerator.Generate(seed); var roads = Roads(points);
            Call(fixture, "PlaceObstacles", points, roads, LayerMask.NameToLayer("BuildObstacle"), Theme(0).GroundMaterial);
            var r = Field<List<Rect>>(fixture, "obstacleFootprints"); footprints &= r.Count == 20;
            for (int i = 0; i < r.Count; i++) footprints &= roads.All(road => !Expand(road, 2).Overlaps(r[i])) && r.Where((v, j) => j != i).All(v => !Expand(v, 1.249f).Overlaps(r[i]));
            Field(fixture, "generatedRoot", null); Object.DestroyImmediate(go);
        }
        Check(footprints, "128 actual obstacle-sampler seeds place20 complete separated footprints with original road clearance");
        var enemyRoster = Field<EnemyRoster>(Object.FindFirstObjectByType<WaveManager>(), "enemyRoster"); var a = new System.Random(12345 ^ 0x4C957F2D); var b = new System.Random(12345 ^ 0x4C957F2D); bool same = true;
        for (int i = 0; i < 1000; i++) { var first = enemyRoster.SelectEnemy(20, a); ExpeditionEnvironmentArt.SelectTheme(i, new[] { Theme(0), Theme(1), Theme(2) }, null); same &= first == enemyRoster.SelectEnemy(20, b); }
        Check(same, "1000 seeded enemy selections remain independent of theme/decorative random draws");
        var tempTheme = Object.Instantiate(Theme(0)); Field(tempTheme, "decorationCount", 7); Field(tempTheme, "decorations", Array.Empty<GameObject>());
        var temporary = new GameObject("Optional decoration fixture"); var owned = new List<Mesh>(); var p2 = ProceduralRouteGenerator.Generate(12345);
        int count = ExpeditionEnvironmentArt.Dress(temporary.transform, tempTheme, 12345, 0, p2, Roads(p2), new List<Rect>(), owned);
        Check(count == 0, "Empty optional decorative variants are skipped without a generation error"); foreach (var mesh in owned) Object.DestroyImmediate(mesh); owned.Clear(); Object.DestroyImmediate(temporary);
        var broken = new GameObject("Optional prop with absent mesh",typeof(MeshFilter),typeof(MeshRenderer));
        Field(tempTheme,"decorations",new[]{broken});Field(tempTheme,"framingVisuals",new[]{broken});Field(tempTheme,"blockingVisuals",new[]{broken});Field(tempTheme,"atmosphere",null);Field(tempTheme,"endpointDressing",null);
        temporary=new GameObject("Missing optional mesh fixture");
        count=ExpeditionEnvironmentArt.Dress(temporary.transform,tempTheme,12345,0,p2,Roads(p2),new List<Rect>(),owned);
        var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.transform.SetParent(temporary.transform);var size=box.GetComponent<BoxCollider>().bounds.size;
        ExpeditionEnvironmentArt.FitObstacle(box,tempTheme,12345,0,1,1);
        Check(count==0 && box.GetComponent<Renderer>().enabled && box.GetComponent<BoxCollider>().bounds.size==size,"Missing optional meshes are skipped and keep visible authoritative obstacle fallback");
        foreach(var mesh in owned)Object.DestroyImmediate(mesh);Object.DestroyImmediate(temporary);Object.DestroyImmediate(broken);Object.DestroyImmediate(tempTheme);
        var oldSky=RenderSettings.ambientSkyColor;var oldMode=RenderSettings.ambientMode;var oldBackground=Camera.main.backgroundColor;var oldFlags=Camera.main.clearFlags;
        var scope=new GameObject("Lighting restoration fixture").AddComponent<EnvironmentLightingScope>();scope.Apply(Theme(1));Object.DestroyImmediate(scope.gameObject);
        Check(oldSky==RenderSettings.ambientSkyColor && oldMode==RenderSettings.ambientMode && oldBackground==Camera.main.backgroundColor && oldFlags==Camera.main.clearFlags,"Temporary theme lighting and camera clear settings restore when their scope is destroyed");
    }
}
