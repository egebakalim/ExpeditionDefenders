using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class TowerPolishRegression
{
    const string Session = "TowerPolishRegression.Run";
    static IEnumerator routine;
    static readonly List<string> report = new List<string>();
    static int failures;
    static EnemySpawner spawner;
    static GoldManager gold;
    static CombatEffectPool effects;
    static TowerPlacement placement;
    static List<TowerAttack> towers = new List<TowerAttack>();
    static BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static TowerPolishRegression() { EditorApplication.playModeStateChanged += State; }
    [MenuItem("Tools/ExpeditionDefenders/Part 12.5/Build and Run Regression")]
    static void BuildAndRun() { TowerPolishBuilder.Build(); Run(); }
    [MenuItem("Tools/ExpeditionDefenders/Part 12.5/Run Regression")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new Exception("Save the scene in Edit Mode first.");
        SessionState.SetBool(Session, true);
        EditorApplication.isPlaying = true;
    }
    static void State(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode && routine != null)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= Log;
            routine = null;
        }
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Session, false))
        {
            SessionState.SetBool(Session, false);
            failures = 0; report.Clear(); towers.Clear();
            Application.logMessageReceived += Log;
            routine = Test(); EditorApplication.update += Tick;
        }
    }
    static void Tick()
    {
        try { if (routine.MoveNext()) return; }
        catch (Exception e) { Check(false, "UNEXPECTED " + e); }
        EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
        report.Add("RESULT: " + failures + " failures");
        File.WriteAllLines("Library/Part12.5Regression.txt", report);
        Debug.Log("Part 12.5 regression finished: " + failures + " failures.");
        routine = null;
        Time.timeScale = 1; EditorApplication.isPlaying = false;
    }
    static void Log(string message, string trace, LogType type)
    { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Check(false, "RUNTIME " + message + " " + trace); }
    static void Check(bool condition, string message)
    { report.Add((condition ? "PASS " : "FAIL ") + message); if (!condition) failures++; }
    static object Field(object o, string name) => o.GetType().GetField(name, flags).GetValue(o);
    static T Field<T>(object o, string name) => (T)Field(o, name);
    static void Field(object o, string name, object value) => o.GetType().GetField(name, flags).SetValue(o, value);
    static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, flags).Invoke(o, args);
    static IEnumerable Wait(float seconds, bool realtime = false)
    {
        double until = (realtime ? EditorApplication.timeSinceStartup : Time.timeAsDouble) + seconds;
        while ((realtime ? EditorApplication.timeSinceStartup : Time.timeAsDouble) < until) yield return null;
    }
    static EnemyHealth Enemy(Vector3 position)
    {
        var movement = spawner.SpawnEnemy(); movement.enabled = false; movement.transform.position = position;
        Physics.SyncTransforms(); return movement.GetComponent<EnemyHealth>();
    }
    static void ClearEnemies()
    { foreach (var enemy in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) enemy.TakeDamage(10000); }
    static void KeyDown(Key key) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key)); }
    static void KeyUp() { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); }
    static TowerProjectile ActiveProjectile(string kind) => Object.FindObjectsByType<TowerProjectile>(FindObjectsSortMode.None)
        .FirstOrDefault(p => p.name.Contains(kind));
    static void Capture(string name, Vector3 focus, float size, bool gameplay = false)
    {
        var go = new GameObject("Temporary review camera", typeof(Camera));
        var camera = go.GetComponent<Camera>(); camera.CopyFrom(Camera.main);
        camera.enabled = false; camera.orthographic = true; camera.orthographicSize = size;
        if (gameplay) camera.transform.SetPositionAndRotation(Camera.main.transform.position, Camera.main.transform.rotation);
        else { camera.transform.position = focus + new Vector3(10, 11, -16); camera.transform.LookAt(focus); }
        var rt = new RenderTexture(1600, 1000, 24); var previous = RenderTexture.active;
        camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
        var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); texture.Apply();
        File.WriteAllBytes("Library/Part12.5-" + name + ".png", texture.EncodeToPNG());
        camera.targetTexture = null; RenderTexture.active = previous;
        rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(texture); Object.DestroyImmediate(go);
    }
    static IEnumerator Test()
    {
        foreach (var x in Wait(.3f)) yield return x;
        spawner = Object.FindFirstObjectByType<EnemySpawner>(); gold = Object.FindFirstObjectByType<GoldManager>();
        effects = Object.FindFirstObjectByType<CombatEffectPool>(); placement = Object.FindFirstObjectByType<TowerPlacement>();
        var tester = Object.FindFirstObjectByType<EnemySpawnTester>();
        Check(tester != null && spawner.ActiveCount > 0, "Existing EnemySpawnTester spawned a real pooled enemy on Start");
        tester.StopAllCoroutines(); tester.enabled = false;
        foreach (var t in Object.FindObjectsByType<TowerAttack>(FindObjectsSortMode.None)) t.enabled = false;
        ClearEnemies();
        foreach(var x in Wait(1.2f))yield return x;
        int prewarmExpected=Mathf.Min(Field<PooledCombatEffect[]>(effects,"prewarmEffects").Where(p=>p!=null).Sum(p=>Mathf.Max(Field<int>(effects,"prewarmPerEffect"),p.MinimumPrewarm)),Field<int>(effects,"maxInstances"));
        Check(effects.TotalCount == prewarmExpected && effects.ActiveCount == 0, "Configured cosmetic pools prewarm and return all initial test death effects");
        gold.AddGold(2000);
        var pointer = Object.FindFirstObjectByType<GroundPointer>(); pointer.enabled = false;
        typeof(GroundPointer).GetProperty("GroundNormal").SetValue(pointer, Vector3.up);
        string[] kinds = {"Archer", "Cannon", "Frost"};
        Key[] keys = {Key.Digit1, Key.Digit2, Key.Digit3};
        int[] costs = {100,150,120}; float[] widths = {2,2.5f,1.5f}; float[] damage = {25,50,10};
        Vector3[] positions = {new Vector3(-5,0,-9), new Vector3(0,0,-9), new Vector3(5,0,-9)};
        for (int i=0;i<3;i++)
        {
            KeyDown(keys[i]); foreach(var x in Wait(.1f)) yield return x; KeyUp();
            var data = Field<TowerData>(placement,"selectedTower");
            Check(placement.IsPlacing && data != null && data.TowerName.Contains(kinds[i]), "Key " + (i+1) + " selects " + kinds[i]);
            if(data == null) yield break;
            Check(data.Cost == costs[i] && data.Damage == damage[i] && data.Footprint == Vector2.one*widths[i], kinds[i]+" balance and footprint unchanged");
            var prefab = data.TowerPrefab; var preview = data.PreviewPrefab;
            var coll = prefab.GetComponent<BoxCollider>();
            Check(prefab.layer == LayerMask.NameToLayer("Tower") && coll.size.x == widths[i] && coll.size.z == widths[i], kinds[i]+" exact stationary root collider");
            Check(preview.GetComponentsInChildren<MonoBehaviour>(true).Length==0 && preview.GetComponentsInChildren<Collider>(true).Length==0 && preview.GetComponentsInChildren<ParticleSystem>(true).Length==0, kinds[i]+" preview contains only visuals");
            // Management/support feedback is deliberately absent from previews. Compare the authored
            // artwork subtree exactly; keep the separate no-scripts/no-colliders preview assertions.
            var realVisuals = prefab.transform.Find("Visuals"); var previewVisuals = preview.transform.Find("Visuals");
            var realMeshes = realVisuals != null ? realVisuals.GetComponentsInChildren<MeshFilter>(true).Select(m=>m.sharedMesh).OrderBy(m=>m.name).ToArray() : Array.Empty<Mesh>();
            var previewMeshes = previewVisuals != null ? previewVisuals.GetComponentsInChildren<MeshFilter>(true).Select(m=>m.sharedMesh).OrderBy(m=>m.name).ToArray() : Array.Empty<Mesh>();
            Check(realMeshes.Length>0 && realMeshes.SequenceEqual(previewMeshes), kinds[i]+" preview uses identical authored model meshes");
            var previewInstance = Field<GameObject>(placement,"preview");
            Call(placement,"UpdatePreviewMaterial",true);
            Check(previewInstance.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m==Field<Material>(placement,"validMaterial"))), kinds[i]+" green preview feedback");
            Call(placement,"UpdatePreviewMaterial",false);
            Check(previewInstance.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m==Field<Material>(placement,"invalidMaterial"))), kinds[i]+" red preview feedback");
            // Find valid open grass near the review row through the actual placement validator.
            bool found=false;
            for(float z=-9;z>=-18&&!found;z-=1)
            { var p=new Vector3(positions[i].x,0,z); if((bool)Call(placement,"IsPlacementValid",p)) {positions[i]=p;found=true;} }
            Check(found,kinds[i]+" open free-form ground available"); if(!found) yield break;
            int before=gold.CurrentGold; Call(placement,"PlaceTower",positions[i]);
            var built=placement.GetComponentsInChildren<TowerAttack>(true).FirstOrDefault(t=>t.Data==data && !towers.Contains(t));
            Check(built!=null && gold.CurrentGold==before-costs[i],kinds[i]+" actual placement spends correct cost");
            if(built==null) yield break;
            towers.Add(built);built.enabled=false;
            Check(!(bool)Call(placement,"IsPlacementValid",positions[i]),kinds[i]+" existing tower footprint blocks overlap");
            int count=placement.GetComponentsInChildren<TowerAttack>().Length;
            Call(placement,"PlaceTower",positions[i]);
            Check(gold.CurrentGold==before-costs[i] && placement.GetComponentsInChildren<TowerAttack>().Length==count,kinds[i]+" blocked purchase spends no gold");
            placement.CancelPlacement(); foreach(var x in Wait(.05f)) yield return x;
        }
        KeyDown(Key.B);foreach(var x in Wait(.1f))yield return x;KeyUp();
        Check(placement.IsPlacing,"B placement shortcut preserved");
        KeyDown(Key.Escape);foreach(var x in Wait(.1f))yield return x;KeyUp();
        Check(!placement.IsPlacing,"Escape cancellation preserved");
        placement.BeginPlacement(towers[0].Data);int allGold=gold.CurrentGold;gold.TrySpend(allGold);
        Call(placement,"PlaceTower",new Vector3(-10,0,-14));
        Check(gold.CurrentGold==0 && placement.GetComponentsInChildren<TowerAttack>().Length==3,"Insufficient gold creates no tower");
        gold.AddGold(allGold);placement.CancelPlacement();
        var outside=Enemy(towers[0].transform.position+Vector3.left*7.01f);
        Check(towers[0].GetComponent<TowerTargeting>().FindTarget(7)==null,"Root outside seven-unit range is ignored despite overlapping capsule");
        var low=Enemy(towers[0].transform.position+Vector3.forward*2);var high=Enemy(towers[0].transform.position+Vector3.right*4);
        Field(low.GetComponent<EnemyMovement>(),"distanceTravelled",1f);Field(high.GetComponent<EnemyMovement>(),"distanceTravelled",20f);
        Check(towers[0].GetComponent<TowerTargeting>().FindTarget(7)==high,"Target priority remains highest PathProgress within range");ClearEnemies();
        Capture("Models",new Vector3(0,1,-9),6);
        Capture("Gameplay",Vector3.zero,12,true);
        foreach(var x in Wait(.1f))yield return x;
        // Archer: four actual automatically timed attacks, with visual head aiming and exact muzzle origin.
        var archer=towers[0]; var rootPosition=archer.transform.position;var rootRotation=archer.transform.rotation;
        var health=Enemy(rootPosition+new Vector3(3,0,1));int rewardBefore=gold.CurrentGold;
        var hp=new List<float>();health.OnHealthChanged+=e=>hp.Add(e.CurrentHealth);
        var times=new List<float>(); bool exactArrowOrigin = true;
        archer.AttackSucceeded+=e=>{times.Add(Time.time);var shot=ActiveProjectile("Arrow");exactArrowOrigin &= shot!=null && Vector3.Distance(shot.transform.position,Field<Transform>(archer,"firePoint").position)<.001f;};
        archer.enabled=true;
        foreach(var x in Wait(.08f))yield return x;
        var arrow=ActiveProjectile("Arrow");var fire=Field<Transform>(archer,"firePoint");
        Check(arrow!=null,"Archer launches pooled arrow from actual TowerAttack");
        Check(exactArrowOrigin,"Archer launches exactly at FirePoint on successful-attack event");
        if(arrow!=null)
        {
            Check(Vector3.Distance(arrow.transform.position,fire.position)<2.5f,"Arrow begins near Archer FirePoint before travel");
            Check(arrow.GetComponentsInChildren<TrailRenderer>().All(t=>t.emitting),"Arrow trail emits during flight");
        }
        var feedback=archer.GetComponent<TowerVisualFeedback>();var yaw=Field<Transform>(feedback,"yawPivot");
        Vector3 flat=health.transform.position-yaw.position;flat.y=0;
        Check(Vector3.Dot(yaw.forward,flat.normalized)>.99f,"Archer head faces actual acquired target");
        foreach(var x in Wait(3.8f))yield return x;
        archer.enabled=false;
        Check(hp.SequenceEqual(new float[]{75,50,25,0}),"Archer applies exactly 25 HP per hit: 75,50,25,0");
        Check(times.Count==4 && times.Zip(times.Skip(1),(a,b)=>b-a).All(t=>t>=.98f&&t<1.2f),"Archer successful attacks retain one-second cooldown");
        Check(!health.gameObject.activeSelf && gold.CurrentGold==rewardBefore+10,"Killed enemy returns to pool and rewards exactly 10 gold");
        Check(archer.transform.position==rootPosition&&archer.transform.rotation==rootRotation,"Archer root and collider stay stationary while aiming");
        foreach(var p in Object.FindObjectsByType<TowerProjectile>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            Check(p.GetComponentsInChildren<TrailRenderer>(true).All(t=>t.positionCount==0&&!t.emitting),"Returned projectile has no old trail: "+p.name);
        // Cannon: one automatic shot, recoil recovery and splash cutoff, survives source destruction.
        var cannon=towers[1];var center=cannon.transform.position+new Vector3(0,0,4);
        var primary=Enemy(center);var near=Enemy(center+Vector3.right*2);var far=Enemy(center+Vector3.right*2.6f);
        var extra=near.gameObject.AddComponent<SphereCollider>();extra.isTrigger=true;
        int attacks=0;Vector3 launchOrigin=Vector3.zero;
        cannon.AttackSucceeded+=e=>{attacks++;var p=ActiveProjectile("Cannonball");if(p!=null)launchOrigin=p.transform.position;};
        cannon.enabled=true;foreach(var x in Wait(.08f))yield return x;cannon.enabled=false;
        var cannonVisual=cannon.GetComponent<TowerVisualFeedback>();var recoil=Field<Transform>(cannonVisual,"recoilTransform");
        Check(attacks==1 && recoil.localPosition.z<-.05f,"Cannon successful shot triggers visible barrel recoil");
        var muzzle=Field<Transform>(cannon,"firePoint");
        Check(Vector3.Distance(launchOrigin,muzzle.position)<.3f,"Cannon projectile originates at barrel FirePoint");
        var pivot=Field<Transform>(cannonVisual,"yawPivot");Vector3 to=primary.transform.position-pivot.position;to.y=0;
        Check(Vector3.Dot(pivot.forward,to.normalized)>.99f,"Cannon rotating head faces target");
        foreach(var x in Wait(.18f))yield return x;
        Object.Destroy(cannon.gameObject);
        foreach(var x in Wait(.35f))yield return x;
        Check(primary.CurrentHealth==50&&near.CurrentHealth==50&&far.CurrentHealth==100,"Cannon 50 damage, radius 2.5, collider deduplication after tower destruction");
        Check(ActiveProjectile("Cannonball")==null&&effects.ActiveCount>0,"Explosion survives returned cannonball and destroyed firing tower");
        ClearEnemies();foreach(var x in Wait(1.3f))yield return x;
        // Capture a separate real cannon impact with its source still visible.
        var photoCannon = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Towers/Tower_Cannon.prefab"), positions[1], Quaternion.identity);
        var photoAttack = photoCannon.GetComponent<TowerAttack>();photoAttack.enabled=false;
        var photoEnemy = Enemy(center);
        photoCannon.GetComponent<CannonAttack>().TryAttack(photoEnemy,Field<Transform>(photoAttack,"firePoint").position,50);
        while(photoEnemy.CurrentHealth==100)yield return null;
        foreach(var x in Wait(.04f))yield return x;
        Capture("CannonCombat",center-Vector3.forward*2,4.5f);
        foreach(var x in Wait(.18f))yield return x;
        Capture("CannonBlast",center-Vector3.forward*2,4.5f);
        var blastRing = effects.GetComponentsInChildren<ParticleSystem>().FirstOrDefault(p=>p.name=="Expanding Blast");
        if(blastRing!=null)
        {
            var ringParticles = new ParticleSystem.Particle[8];int ringCount=blastRing.GetParticles(ringParticles);
            report.Add("Blast ring diagnostic: active="+ringCount+" alignment="+blastRing.GetComponent<ParticleSystemRenderer>().alignment);
            if(ringCount>0) report.Add("Blast ring position="+ringParticles[0].position+" size="+ringParticles[0].GetCurrentSize(blastRing));
        }
        Object.Destroy(photoCannon);ClearEnemies();
        // Frost: pulse, slow and status visual cleanup.
        var frost=towers[2];health=Enemy(frost.transform.position+new Vector3(0,0,3));
        var status=health.GetComponent<EnemyStatusEffects>();var indicator=Field<GameObject>(status,"slowIndicator");
        frost.enabled=true;foreach(var x in Wait(.08f))yield return x;frost.enabled=false;
        var crystal=Field<Transform>(frost.GetComponent<TowerVisualFeedback>(),"floatingCrystal");
        Check(crystal.localScale.x>1,"Frost successful shot pulses the crystal");
        foreach(var x in Wait(.28f))yield return x;
        float slowImpactTime = Time.time;
        Check(health.CurrentHealth==90&&Mathf.Abs(status.MovementSpeedMultiplier-.6f)<.001f&&indicator.activeSelf,"Frost damage10, slow40%, visible indicator");
        Check(health.GetComponent<EnemyMovement>().BaseMoveSpeed==4&&Mathf.Abs(health.GetComponent<EnemyMovement>().EffectiveMoveSpeed-2.4f)<.001f,"Frost preserves base speed and effective slow speed");
        Capture("FrostCombat",frost.transform.position+Vector3.forward,3.5f);
        var crystalBefore=crystal.localPosition;var rotationBefore=crystal.localRotation;
        Time.timeScale=0;var particle=indicator.GetComponentInChildren<ParticleSystem>();float particleTime=particle.time;
        int activeBefore=effects.ActiveCount;
        foreach(var x in Wait(.35f,true))yield return x;
        Check(crystal.localPosition==crystalBefore&&crystal.localRotation==rotationBefore&&Mathf.Approximately(particle.time,particleTime)&&indicator.activeSelf&&effects.ActiveCount==activeBefore,"Pause freezes crystals, slow time, particles and effect lifetimes");
        Time.timeScale=1;
        foreach(var x in Wait(2.1f))yield return x;
        report.Add("Expiry sample: " + (Time.time - slowImpactTime) + " scaled seconds after confirmed hit");
        Check(!status.IsSlowed&&!indicator.activeSelf&&indicator.GetComponentsInChildren<ParticleSystem>(true).All(p=>p.particleCount==0),"Frost indicator and particles clear after two-second expiry");
        status.ApplySlow(.4f,2);health.TakeDamage(1000);
        Check(!indicator.activeSelf&&particle.particleCount==0,"Death clears slow visual and particles");
        health=Enemy(frost.transform.position+Vector3.forward*4);status=health.GetComponent<EnemyStatusEffects>();indicator=Field<GameObject>(status,"slowIndicator");
        Check(health.CurrentHealth==100&&!status.IsSlowed&&!indicator.activeSelf,"Pooled enemy reuse restores full health and clears frost visuals");
        status.ApplySlow(.4f,2);int escapedGold=gold.CurrentGold;
        Call(spawner,"HandleEnemyReachedEnd",health.GetComponent<EnemyMovement>());
        Check(!health.gameObject.activeSelf&&!indicator.activeSelf&&gold.CurrentGold==escapedGold,"Escape clears frost indicator and gives no kill reward");
        // LifeVersion and projectile reset, all three prefabs.
        var projectilePool=Object.FindFirstObjectByType<ProjectilePool>();
        foreach(string name in new[]{"Arrow","Cannonball","Frost"})
        {
            var prefab=AssetDatabase.LoadAssetAtPath<TowerProjectile>("Assets/_Project/Prefabs/Projectiles/Projectile_"+name+".prefab");
            health=Enemy(new Vector3(15,0,-10));int hits=0;
            projectilePool.TryLaunch(prefab,health,new Vector3(-15,1,-10),1,10,(e,p,d)=>hits++);
            var p=ActiveProjectile(name);Check(p!=null,name+" pool launch");
            if(p==null)continue;
            Check(p.GetComponentsInChildren<TrailRenderer>().All(t=>t.positionCount<=1),name+" reused trail begins without old points");
            foreach(var x in Wait(.1f))yield return x;
            var pausedPosition = p.transform.position;
            var pausedTrails = p.GetComponentsInChildren<TrailRenderer>();
            int[] pausedTrailCounts = pausedTrails.Select(t=>t.positionCount).ToArray();
            var pausedSystems = p.GetComponentsInChildren<ParticleSystem>();
            float[] pausedParticleTimes = pausedSystems.Select(s=>s.time).ToArray();
            Time.timeScale=0;foreach(var x in Wait(.2f,true))yield return x;
            Check(p.transform.position==pausedPosition && pausedTrails.Select(t=>t.positionCount).SequenceEqual(pausedTrailCounts) && pausedSystems.Select(s=>s.time).SequenceEqual(pausedParticleTimes),name+" pause freezes projectile position, trail history and smoke");
            Time.timeScale=1;
            health.ResetHealth();foreach(var x in Wait(.1f))yield return x;
            Check(hits==0&&!p.gameObject.activeSelf,name+" LifeVersion cancels stale shot");
            Check(p.GetComponentsInChildren<ParticleSystem>(true).All(s=>s.particleCount==0&&!s.isPlaying)&&p.GetComponentsInChildren<TrailRenderer>(true).All(t=>t.positionCount==0&&!t.emitting),name+" release clears smoke and trails");
            health.TakeDamage(1000);
        }
        // Recoil recovery on a fresh cosmetic-only cannon.
        var recovery=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Towers/Tower_Cannon.prefab"),new Vector3(0,0,-16),Quaternion.identity);
        var recoveryAttack=recovery.GetComponent<TowerAttack>();recoveryAttack.enabled=false;
        var recoveryVisual=recovery.GetComponent<TowerVisualFeedback>();var recoilTransform=Field<Transform>(recoveryVisual,"recoilTransform");
        Call(recoveryVisual,"HandleAttack",(EnemyHealth)null);foreach(var x in Wait(.08f))yield return x;
        Check(recoilTransform.localPosition.z<0,"Cannon recoil moves only barrel child");
        foreach(var x in Wait(.35f))yield return x;
        Check(recoilTransform.localPosition==Vector3.zero,"Cannon recoil recovers fully");Object.Destroy(recovery);
        foreach(var x in Wait(1.2f))yield return x;
        var effectPrefabs=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Project/Prefabs/VFX"}).Select(id=>AssetDatabase.LoadAssetAtPath<PooledCombatEffect>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
        // Measure steady-state reuse after warming the requested concurrency. The
        // configured prewarm may be smaller than a three-simultaneous-effect burst.
        foreach(var prefab in effectPrefabs) for(int j=0;j<3;j++)effects.Play(prefab,new Vector3(0,2,-9),Quaternion.identity);
        foreach(var x in Wait(1.3f))yield return x;
        int total=effects.TotalCount;
        for(int cycle=0;cycle<5;cycle++)
        {
            foreach(var prefab in effectPrefabs) for(int j=0;j<3;j++)effects.Play(prefab,new Vector3(0,2,-9),Quaternion.identity);
            foreach(var x in Wait(1.3f))yield return x;
            Check(effects.ActiveCount==0,"VFX burst cycle "+cycle+" returns all effects");
        }
        Check(effects.TotalCount==total,"Steady-state repeated effects reuse warmed instances without growth");
        for(int n=0;n<100;n++)effects.Play(effectPrefabs[0],Vector3.zero,Quaternion.identity);
        Check(effects.TotalCount<=64&&effects.SkippedCount>0,"VFX saturation respects global64 cap and skips cosmetics only");
        foreach(var x in Wait(1.3f))yield return x;
        Check(effects.ActiveCount==0,"Saturated effects all return to pool");
        // Defeat through real CastleHealth, with active frost animation and VFX.
        health=Enemy(frost.transform.position+Vector3.forward*2);status=health.GetComponent<EnemyStatusEffects>();status.ApplySlow(.4f,2);
        effects.Play(effectPrefabs[0],frost.transform.position,Quaternion.identity);
        frost.enabled=true;Object.FindFirstObjectByType<CastleHealth>().TakeDamage(10000);
        foreach(var x in Wait(.08f,true))yield return x;
        crystalBefore=crystal.localPosition;rotationBefore=crystal.localRotation;float hpBefore=health.CurrentHealth;int effectCount=effects.ActiveCount;
        foreach(var x in Wait(.4f,true))yield return x;
        Check(Object.FindFirstObjectByType<GameManager>().CurrentState==GameState.Defeat&&Time.timeScale==0&&health.CurrentHealth==hpBefore&&crystal.localPosition==crystalBefore&&crystal.localRotation==rotationBefore&&effects.ActiveCount==effectCount,"Actual defeat freezes combat, crystal animation and active effects");
        Check(spawner.SpawnEnemy()==null,"Defeat stops enemy spawning");
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"No missing scripts in instantiated scene hierarchy");
        foreach(string folder in new[]{"Assets/_Project/Prefabs/Towers","Assets/_Project/Prefabs/Projectiles","Assets/_Project/Prefabs/VFX"})
            foreach(string id in AssetDatabase.FindAssets("t:Prefab",new[]{folder}))
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
                Check(prefab.GetComponentsInChildren<Transform>(true).All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"No missing scripts: "+prefab.name);
                Check(prefab.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader!=null&&m.shader.isSupported&&m.shader.name.StartsWith("Universal Render Pipeline/"))),"Supported URP materials: "+prefab.name);
            }
        report.Add("Screenshots: Library/Part12.5-Models.png, Gameplay.png, CannonCombat.png, FrostCombat.png");
    }
}
