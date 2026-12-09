using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class BossVisualRegression
{
    const string Session = "M173.Run";
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly List<string> report = new List<string>();
    static IEnumerator routine;
    static int failures;
    static double deadline;
    static EnemySpawner spawner;
    static CombatEffectPool effects;
    static GoldManager gold;
    static BossHUD hud;
    static BossRoster roster;
    static BossVisualRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 17.3/Run Boss Regression")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new Exception("Save GameScene in Edit Mode before boss regression.");
        SessionState.SetBool(Session, true); EditorApplication.isPlaying = true;
    }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 17.3/Rebuild and Run Boss Regression")]
    static void RebuildRun() { BossVisualBuilder.Build(); Run(); }
    static void State(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode && routine != null)
        { EditorApplication.update -= Tick; Application.logMessageReceived -= Log; routine = null; }
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Session, false)) return;
        SessionState.SetBool(Session, false); report.Clear(); failures = 0; deadline = EditorApplication.timeSinceStartup + 240;
        Application.logMessageReceived += Log; routine = Test(); EditorApplication.update += Tick;
    }
    static void Tick()
    {
        try { if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Boss regression timeout"); if (routine.MoveNext()) return; }
        catch (Exception e) { Check(false, "UNEXPECTED " + e); }
        EditorApplication.update -= Tick; Application.logMessageReceived -= Log; routine = null;
        report.Add("RESULT: " + failures + " failures"); File.WriteAllLines("Library/M17.3-BossRegression.txt", report);
        Debug.Log("M17.3 boss regression finished: " + failures + " failures."); Time.timeScale = 1; EditorApplication.isPlaying = false;
    }
    static void Log(string message, string trace, LogType type)
    { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Check(false, "RUNTIME " + message + " " + trace); }
    static void Check(bool pass, string message) { report.Add((pass ? "PASS " : "FAIL ") + message); if (!pass) failures++; }
    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Flags).GetValue(o);
    static void Field(object o, string name, object value) => o.GetType().GetField(name, Flags).SetValue(o, value);
    static void Auto(object o, string name, object value) => o.GetType().GetProperty(name).SetValue(o, value);
    static IEnumerable Wait(float seconds, bool real = false)
    { double end = (real ? EditorApplication.timeSinceStartup : Time.timeAsDouble) + seconds; while ((real ? EditorApplication.timeSinceStartup : Time.timeAsDouble) < end) yield return null; }
    static EnemyMovement Spawn(int wave, Action<EnemyData, int> summon = null)
    {
        var boss = roster.GetBoss(wave);
        var enemy = spawner.SpawnBoss(boss, EnemyDifficulty.Calculate(boss.EnemyData, wave), summon ?? ((d, n) => { for (int i = 0; i < n; i++) spawner.SpawnEnemy(d, EnemyDifficulty.Calculate(d, wave)); }));
        enemy.enabled = true; return enemy;
    }
    static void ClearEnemies()
    { foreach (var h in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) h.TakeDamage(1000000); }
    static void Escape(EnemyMovement enemy)
    {
        var path = Field<WaypointPath>(enemy, "path"); var end = path.GetWaypoint(path.Count - 1);
        enemy.transform.position = Vector3.MoveTowards(end, path.GetWaypoint(path.Count - 2), .005f);
        Field(enemy, "waypointIndex", path.Count - 1); Field(enemy, "distanceTravelled", path.TotalLength - .005f); enemy.enabled = true;
    }
    static void Capture(string name, EnemyMovement enemy, float size)
    {
        var camera = Camera.main; var focus = enemy.transform.position + Vector3.up * (size > 5 ? 4 : 3);
        camera.transform.position = focus + new Vector3(7, 9, 13);
        camera.transform.LookAt(focus); camera.orthographicSize = size;
        ScreenCapture.CaptureScreenshot("Library/M17.3-" + name + "-GameView.png");
    }
    static IEnumerator Test()
    {
        foreach (var x in Wait(.15f)) yield return x;
        spawner = Object.FindFirstObjectByType<EnemySpawner>(); effects = Object.FindFirstObjectByType<CombatEffectPool>(); gold = Object.FindFirstObjectByType<GoldManager>(); hud = Object.FindFirstObjectByType<BossHUD>();
        var wave = Object.FindFirstObjectByType<WaveManager>(); roster = Field<BossRoster>(wave, "bossRoster");
        var production = Field<ExpeditionWaveData>(wave, "waveData"); string rosterJson = EditorJsonUtility.ToJson(roster), waveJson = EditorJsonUtility.ToJson(production);
        Check(production.name == "WD_StandardExpedition" && Field<EnemyRoster>(wave, "enemyRoster").name == "ER_Standard" && roster.name == "BR_Standard", "Production standard wave/enemy/boss rosters are assigned");
        Check(Field<float>(wave, "buildPhaseDuration") == 20 && Field<int>(gold, "startingGold") == 350 && Object.FindFirstObjectByType<CastleHealth>().MaxHealth == 20 && !Field<bool>(spawner, "logSpawnStats"), "Production build20/gold350/castle20/debug logging off");
        wave.enabled = false;
        foreach (var tester in Object.FindObjectsByType<EnemySpawnTester>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { tester.StopAllCoroutines(); tester.enabled = false; }
        foreach (var tower in Object.FindObjectsByType<TowerAttack>(FindObjectsSortMode.None)) tower.enabled = false;
        ClearEnemies();
        var camera = Camera.main; Vector3 oldPos = camera.transform.position; Quaternion oldRot = camera.transform.rotation; float oldZoom = camera.orthographicSize;
        var cameraScripts = camera.GetComponentsInParent<MonoBehaviour>().Where(c => c.GetType().Assembly.GetName().Name == "Assembly-CSharp" && c.GetType().Name.Contains("Camera")).ToArray(); foreach (var c in cameraScripts) c.enabled = false;
        Check(hud.BoundHealth == null && !Field<GameObject>(hud, "panel").activeSelf, "Boss HUD hidden without a boss");
        Check(hud.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).All(g => !g.raycastTarget) && Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length == 1, "Boss UI is nonblocking and reuses one EventSystem");
        var hudRect = Field<GameObject>(hud, "panel").GetComponent<RectTransform>(); var waveRect = Object.FindFirstObjectByType<WaveHUD>().GetComponent<RectTransform>();
        Check(hudRect.anchoredPosition.y + hudRect.rect.height * (1 - hudRect.pivot.y) < waveRect.anchoredPosition.y - waveRect.rect.height * waveRect.pivot.y, "Boss bar is below the existing WavePanel");
        int[] numbers = { 5, 10, 15, 20 }, rewards = { 75, 100, 150, 200 }, castleDamage = { 5, 8, 10, 20 };
        float[] baseHP = { 600, 500, 1000, 1500 }, speeds = { 2.6f, 4.4f, 1.4f, 1.8f };
        for (int i = 0; i < 4; i++)
        {
            int n = numbers[i]; var def = roster.GetBoss(n); var data = def.EnemyData; string label = data.EnemyName.Trim();
            Check(data.BaseMaxHealth == baseHP[i] && data.BaseMoveSpeed == speeds[i] && data.KillReward == rewards[i] && def.CastleDamage == castleDamage[i], label + " unchanged base HP/speed/reward/castle damage");
            Check((int)def.Ability == i, label + " original ability assignment");
            var expected = EnemyDifficulty.Calculate(data, n); var e = Spawn(n); e.enabled = false; e.transform.SetPositionAndRotation(new Vector3(0, 0, -7), Quaternion.identity);
            var h = e.GetComponent<EnemyHealth>(); var anim = e.GetComponent<EnemyVisualAnimator>(); var vfx = e.GetComponent<BossVisualFeedback>(); var feedback = e.GetComponent<EnemyVisualFeedback>();
            var model = e.transform.Find("Visual/Model"); var renderers = model.GetComponentsInChildren<MeshRenderer>(); Bounds bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            Check(e.transform.localScale == Vector3.one && bounds.size.y > (i == 3 ? 4.5f : i == 2 ? 3.5f : i == 1 ? 2.2f : 3), label + " distinct appropriately scaled child model with unit gameplay root");
            Check(bounds.min.y >= -.03f && bounds.min.y < .1f, label + " feet rest on terrain");
            Check(renderers.Length <= 12 && renderers.Select(r => r.sharedMaterial).Distinct().Count() == 1 && renderers.All(r => r.sharedMaterial.shader.isSupported), label + " shared supported URP palette and bounded renderer count");
            int tris = model.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3); report.Add("INFO " + label + " triangles=" + tris + " renderers=" + renderers.Length + " dimensions=" + bounds.size);
            var capsule = e.GetComponent<CapsuleCollider>(); Check(capsule.enabled && capsule.isTrigger && e.gameObject.layer == LayerMask.NameToLayer("Enemy") && (i != 1 || capsule.direction == 2), label + " Enemy trigger capsule targets without blocking placement");
            Check(model.GetComponentsInChildren<Collider>().Length == 0 && e.GetComponentsInChildren<Animator>().All(a => !a.applyRootMotion), label + " visuals have no physical colliders or root motion");
            Check(h.MaxHealth == Mathf.Round(baseHP[i] * (1 + .08f * (n - 1))) && Mathf.Approximately(e.BaseMoveSpeed, speeds[i] * Mathf.Min(1 + .015f * (n - 1), 1.3f)), label + " exact scheduled-wave difficulty scaling");
            Check(hud.BoundHealth == h && Field<GameObject>(hud, "panel").activeSelf && Field<GameObject>(hud, "thresholdMarkers").activeSelf == (i == 3), label + " HUD binds initialized life and correct Titan markers");
            Check(Field<TMP_Text>(hud, "bossName").text == label.ToUpperInvariant() && Field<Image>(hud, "fill").fillAmount == 1, label + " HUD displays full health and correct name");
            Capture(label.Replace(" ", ""), e, i == 3 ? 5.6f : 4.6f); foreach (var x in Wait(.15f)) yield return x;
            camera.transform.SetPositionAndRotation(oldPos,oldRot);camera.orthographicSize=oldZoom;
            ScreenCapture.CaptureScreenshot("Library/M17.3-"+label.Replace(" ","")+"-NormalZoom.png");foreach(var x in Wait(.08f))yield return x;
            h.TakeDamage(25); foreach (var x in Wait(.025f)) yield return x;
            Check(Mathf.Approximately(h.CurrentHealth, expected.MaxHealth - (i == 2 ? 18.75f : 25)) && Mathf.Approximately(Field<Image>(hud, "fill").fillAmount, h.HealthPercentage), label + " health damage and event-driven fill update correctly");
            Check(Field<float>(feedback, "flash") > 0 && renderers.Any(r => r.HasPropertyBlock()), label + " hit flash uses property blocks");
            var probe = new GameObject("Runtime boss targeting probe").AddComponent<TowerTargeting>();
            Field(probe,"enemyMask",(LayerMask)(1 << LayerMask.NameToLayer("Enemy")));probe.transform.position=e.transform.position+Vector3.right*3;
            Check(probe.FindTarget(7)==h && probe.FindTarget(2)==null,label+" existing target query acquires moved trigger and rejects out-of-range boss");Object.Destroy(probe.gameObject);
            var projectilePool=Object.FindFirstObjectByType<ProjectilePool>();var arrow=AssetDatabase.LoadAssetAtPath<TowerProjectile>("Assets/_Project/Prefabs/Projectiles/Projectile_Arrow.prefab");
            int hits=0;Vector3 hitPoint=Vector3.zero;float beforeProjectile=h.CurrentHealth;
            projectilePool.TryLaunch(arrow,h,e.transform.position+new Vector3(0,2,-3),25,18,(target,p,d)=>{hits++;hitPoint=p;target.TakeDamage(d);});
            foreach(var x in Wait(.3f))yield return x;
            Check(hits==1 && Vector3.Distance(hitPoint,feedback.ImpactPosition)<.01f && Mathf.Approximately(h.CurrentHealth,beforeProjectile-(i==2?18.75f:25)),label+" real projectile reaches visual impact point and applies existing damage/resistance");
            // Reuse protection is tested with an arrow still in flight when this life ends.
            projectilePool.TryLaunch(arrow,h,e.transform.position+new Vector3(-15,2,0),25,10,(target,p,d)=>{hits++;target.TakeDamage(d);});
            var life = h.LifeVersion; int id = e.GetInstanceID(); int money = gold.CurrentGold; int fx = effects.ActiveCount;
            h.TakeDamage(1000000);
            Check(!e.gameObject.activeSelf && gold.CurrentGold == money + rewards[i] && spawner.ActiveBoss == null, label + " immediate pool return and exact kill reward");
            Check(hud.BoundHealth == null && !Field<GameObject>(hud, "panel").activeSelf, label + " HUD clears on death before recycled life");
            Check(effects.ActiveCount > fx, label + " independent death VFX survives original pooling");
            Check(Field<float>(anim, "phase") == 0 && vfx.Corruption == 0 && !vfx.BurstVisible && renderers.All(r => !r.HasPropertyBlock()), label + " pooled visual flags/gait/materials reset");
            var reused = Spawn(n); reused.enabled = false;
            Check(reused.GetInstanceID() == id && h.LifeVersion != life && h.CurrentHealth == expected.MaxHealth && hud.BoundHealth == h, label + " original pool reuse gives fresh life/full HP/clean HUD");
            foreach(var x in Wait(.08f))yield return x;
            Check(h.CurrentHealth==expected.MaxHealth && hits==1,label+" in-flight arrow cannot hit a recycled boss life");
            hud.enabled = false; Check(hud.BoundHealth == null, label + " HUD disabling unsubscribes"); hud.enabled = true; Check(hud.BoundHealth == h, label + " re-enabling HUD rebinds current boss");
            h.ResetHealth(expected.MaxHealth); Check(hud.BoundHealth == null, label + " unexpected LifeVersion change cannot retain stale binding");
            h.TakeDamage(1000000); foreach (var x in Wait(1.15f)) yield return x;
        }
        camera.transform.SetPositionAndRotation(oldPos, oldRot); camera.orthographicSize = oldZoom;
        foreach (var c in cameraScripts) c.enabled = true;
        // Live locomotion, effective speed, pause and pooled burst effects.
        for (int i = 0; i < 4; i++)
        {
            var e = Spawn(numbers[i]); var h = e.GetComponent<EnemyHealth>(); var anim = e.GetComponent<EnemyVisualAnimator>(); var ability = e.GetComponent<BossAbilityController>(); var vfx = e.GetComponent<BossVisualFeedback>();
            var pos = e.transform.position; foreach (var x in Wait(.12f)) yield return x;
            Check(Vector3.Distance(pos, e.transform.position) > .02f && Field<float>(anim, "phase") > 0, e.name + " actual movement drives gait");
            Check(Field<Transform[]>(anim, "legs").Length == (i == 1 ? 4 : 2), e.name + " correct biped/quadruped limb rig");
            e.GetComponent<EnemyStatusEffects>().ApplySlow(.4f, 3);
            Check(Mathf.Approximately(e.EffectiveMoveSpeed, e.BaseMoveSpeed * .6f), e.name + " Frost slows effective movement40%");
            float phase = Field<float>(anim, "phase"); float timer = Field<float>(ability, "abilityTimer"); pos = e.transform.position; Time.timeScale = 0;
            foreach (var x in Wait(.1f, true)) yield return x;
            Check(pos == e.transform.position && phase == Field<float>(anim, "phase") && timer == Field<float>(ability, "abilityTimer"), e.name + " pause freezes movement, gait and authoritative ability timer");
            Time.timeScale = 1; ClearEnemies(); foreach (var x in Wait(1.1f)) yield return x;
        }
        var king = Spawn(5); king.enabled = false; var ka = king.GetComponent<BossAbilityController>(); int events = 0;
        ka.AbilityActivated += a => { events++; };
        // Original interval is tested in scaled time, not by calling private ability methods.
        Time.timeScale = 1;
        foreach (var x in Wait(7.5f)) yield return x;
        Check(spawner.ActiveCount == 1 && events == 0, "Goblin King does not summon before eight seconds");
        foreach (var x in Wait(.7f)) yield return x;
        Check(spawner.ActiveCount == 3 && events == 1, "Goblin King summons exactly two registered Goblins at eight seconds");
        foreach (var x in Wait(8.05f)) yield return x;
        Check(spawner.ActiveCount == 5 && events == 2, "Goblin King repeats two Goblins at original eight-second interval");
        Time.timeScale = 1; ClearEnemies(); foreach (var x in Wait(1.1f)) yield return x;
        var alpha = Spawn(10); var aa = alpha.GetComponent<BossAbilityController>(); var av = alpha.GetComponent<BossVisualFeedback>();
        // Normal speed and half-second margin keep the boundary assertion valid on slow Editor frames.
        alpha.GetComponent<EnemyStatusEffects>().ApplySlow(.4f, 12); Time.timeScale = 1;
        foreach (var x in Wait(5.5f)) yield return x;
        Check(!aa.IsSpeedBurstActive && !av.BurstVisible, "Alpha has no speed trails before six seconds");
        foreach (var x in Wait(.7f)) yield return x;
        Check(aa.IsSpeedBurstActive && av.BurstVisible && Mathf.Approximately(alpha.EffectiveMoveSpeed, alpha.BaseMoveSpeed * .6f * 1.6f), "Alpha burst1.6 and Frost0.6 multiply authoritatively with visible trails");
        float burst = Field<float>(aa, "burstRemaining"); Time.timeScale = 0; foreach (var x in Wait(.12f, true)) yield return x;
        Check(burst == Field<float>(aa, "burstRemaining") && av.BurstVisible, "Pause freezes burst duration without dropping its state");
        Time.timeScale = 4; foreach (var x in Wait(2)) yield return x;
        Check(!aa.IsSpeedBurstActive && !av.BurstVisible && Field<TrailRenderer[]>(av, "burstTrails").All(t => !t.emitting && !t.enabled), "Alpha ends burst after two seconds and immediately disables trail rendering/emission");
        Time.timeScale = 1; ClearEnemies(); foreach (var x in Wait(1.1f)) yield return x;
        var golem = Spawn(15); golem.enabled = false; var gh = golem.GetComponent<EnemyHealth>(); float ghp = gh.CurrentHealth; int shieldFX = effects.ActiveCount;
        gh.TakeDamage(100); Check(gh.CurrentHealth == ghp - 75 && effects.ActiveCount > shieldFX, "Ancient Golem exactly25% resistance with shield hit response"); ClearEnemies(); foreach (var x in Wait(1.1f)) yield return x;
        var titan = Spawn(20); titan.enabled = false; var th = titan.GetComponent<EnemyHealth>(); var ta = titan.GetComponent<BossAbilityController>(); int activations = 0; ta.AbilityActivated += a => activations++;
        int count = spawner.ActiveCount; th.TakeDamage(th.MaxHealth * .6f);
        Check(spawner.ActiveCount == count + 6 && activations == 1, "One nonlethal Titan hit crossing75/50 spawns six Wolves and one coalesced visual pulse");
        Check(titan.GetComponent<BossVisualFeedback>().Corruption > .59f && Field<int>(ta, "triggeredThresholds") == 3, "Titan corruption intensity follows health and thresholds latch");
        th.TakeDamage(1); Check(spawner.ActiveCount == count + 6 && activations == 1, "Already-triggered Titan thresholds never duplicate reinforcements");
        th.TakeDamage(th.MaxHealth * .2f); Check(spawner.ActiveCount == count + 9 && activations == 2 && Field<int>(ta, "triggeredThresholds") == 7, "Titan25% threshold adds exactly three Wolves once");
        th.TakeDamage(1000000); Check(spawner.ActiveCount == count + 8 && activations == 2, "Lethal Titan hit creates no reinforcement activation");
        ClearEnemies(); foreach (var x in Wait(1.1f)) yield return x;
        titan = Spawn(20); titan.enabled = false; th = titan.GetComponent<EnemyHealth>(); ta = titan.GetComponent<BossAbilityController>();
        Check(Field<int>(ta, "triggeredThresholds") == 0 && titan.GetComponent<BossVisualFeedback>().Corruption == 0, "Reused Titan clears threshold and corruption state");
        th.TakeDamage(1000000); Check(spawner.ActiveCount == 0, "Full-health lethal Titan hit crosses no alive-only thresholds");
        foreach (var x in Wait(1.1f)) yield return x;
        // Actual WaveManager scheduling, temporary short definitions and seeded original rosters.
        // Keep a sentinel wave after20 so this presentation fixture can still test boss escapes.
        // Final expedition Victory is verified separately by the Milestone19.3 loop regression.
        var shortData = Object.Instantiate(production); var defs = new WaveDefinition[21];
        for (int i = 0; i < defs.Length; i++) defs[i] = new WaveDefinition(2, .12f, 1, (i + 1) % 5 == 0);
        Field(shortData, "waves", defs); Field(wave, "waveData", shortData); Field(wave, "buildPhaseDuration", 1000f);
        for (int i = 0; i < 4; i++)
        {
            int n = numbers[i]; Auto(wave, "CurrentWaveNumber", n - 1); Auto(wave, "CompletedWaveCount", n - 1); Auto(wave, "CurrentState", WaveState.WaitingToStart); Auto(wave, "BuildTimeRemaining", 1000f);
            wave.enabled = true; int spawnedBosses = 0; int slot = -1;
            Action<EnemyMovement, BossDefinition> observer = (e, b) => { spawnedBosses++; slot = wave.SpawnedThisWave; e.enabled = false; };
            spawner.BossSpawned += observer;
            Check(wave.StartNextWave(), "Start designated boss wave" + n);
            foreach (var x in Wait(.25f)) yield return x;
            spawner.BossSpawned -= observer;
            Check(spawnedBosses == 1 && slot == 1 && wave.SpawnedThisWave == 2 && wave.CurrentState == WaveState.Clearing, "Wave" + n + " spawns exactly one boss in its final scheduled slot");
            var activeBoss = spawner.ActiveBoss;
            foreach (var e in Object.FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None)) e.enabled = false;
            if (i == 0)
            {
                Time.timeScale = 4; foreach (var x in Wait(8.1f)) yield return x; Time.timeScale = 1;
                Check(wave.ReinforcementsSpawnedThisWave == 2 && spawner.ActiveCount == 4, "Real wave callback registers two Goblin reinforcements");
                activeBoss.GetComponent<EnemyHealth>().TakeDamage(1000000);
                foreach (var e in Object.FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None).Where(e => e.name.Contains("Enemy_Base")).Take(1)) e.GetComponent<EnemyHealth>().TakeDamage(1000000);
                foreach (var x in Wait(.06f)) yield return x;
                Check(wave.CurrentState == WaveState.Clearing && spawner.ActiveCount > 0, "Living summoned enemies prevent premature wave completion");
            }
            ClearEnemies(); foreach (var x in Wait(.1f)) yield return x;
            Check(wave.CompletedWaveCount == n && wave.IsBuildPhase, "Boss wave" + n + " completes after all tracked enemies return (nonterminal fixture)");
            wave.enabled = false; foreach (var x in Wait(1.1f)) yield return x;
        }
        // Escapes use exact per-boss damage, zero gold and clear UI. Reset castle only in Play Mode.
        var castle = Object.FindFirstObjectByType<CastleHealth>();
        for (int i = 0; i < 4; i++)
        {
            Auto(castle, "CurrentHealth", 20); var e = Spawn(numbers[i]); var h = e.GetComponent<EnemyHealth>(); int money = gold.CurrentGold; int fx = effects.ActiveCount; Escape(e);
            foreach (var x in Wait(.1f, i == 3)) yield return x;
            Check(!e.gameObject.activeSelf && castle.CurrentHealth == 20 - castleDamage[i] && gold.CurrentGold == money, roster.GetBoss(numbers[i]).EnemyData.EnemyName + " escape applies exact castle damage and no gold");
            Check(hud.BoundHealth == null && effects.ActiveCount == fx, "Escape clears boss HUD without death VFX");
        }
        Check(castle.IsDestroyed && Object.FindFirstObjectByType<GameManager>().CurrentState == GameState.Defeat && Time.timeScale == 0 && spawner.SpawnEnemy() == null, "Titan escape destroys full-health castle, stops spawning and clears HUD on defeat");
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "No missing scripts in scene/models/pools/HUD");
        Check(EditorJsonUtility.ToJson(roster) == rosterJson && EditorJsonUtility.ToJson(production) == waveJson, "Original boss roster/wave assets never changed by runtime test setup");
        report.Add("INFO Temporary wave definitions, camera review poses, timer acceleration and castle resets were Play Mode only. No hardware profiling or developer visual acceptance is claimed.");
    }
}
