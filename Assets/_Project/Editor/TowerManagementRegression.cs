using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class TowerManagementRegression
{
    const string Session="M13Regression.Run";
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly List<string> report=new List<string>();
    static IEnumerator routine;
    static int failures;
    static double deadline;
    static TowerPlacement placement;
    static TowerSelection selection;
    static GoldManager gold;
    static EnemySpawner spawner;
    static GroundPointer pointer;
    static TowerManagementUI ui;
    static RangeIndicator selectedRing,previewRing;
    static TowerInstance latest;
    static readonly List<TowerInstance> towers=new List<TowerInstance>();
    static TowerManagementRegression(){EditorApplication.playModeStateChanged+=State;}
    [MenuItem("Tools/ExpeditionDefenders/Milestone 13/Run Regression")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new Exception("Save GameScene in Edit Mode first.");
        SessionState.SetBool(Session,true);EditorApplication.isPlaying=true;
    }
    static void State(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.ExitingPlayMode&&routine!=null){EditorApplication.update-=Tick;Application.logMessageReceived-=Log;routine=null;}
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Session,false))return;
        SessionState.SetBool(Session,false);report.Clear();failures=0;towers.Clear();deadline=EditorApplication.timeSinceStartup+150;
        Application.logMessageReceived+=Log;routine=Test();EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try {if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Regression timeout");if(routine.MoveNext())return;}
        catch(Exception e){Check(false,"UNEXPECTED "+e);}
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;routine=null;
        report.Add("RESULT: "+failures+" failures");File.WriteAllLines("Library/Milestone13Regression.txt",report);
        Debug.Log("Milestone 13 regression finished: "+failures+" failures.");Time.timeScale=1;EditorApplication.isPlaying=false;
    }
    static void Log(string message,string trace,LogType type)
    {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)Check(false,"RUNTIME "+message+" "+trace);}
    static void Check(bool ok,string text){report.Add((ok?"PASS ":"FAIL ")+text);if(!ok)failures++;}
    static object Field(object o,string name)=>o.GetType().GetField(name,Flags).GetValue(o);
    static T Field<T>(object o,string name)=>(T)Field(o,name);
    static void Field(object o,string name,object value)=>o.GetType().GetField(name,Flags).SetValue(o,value);
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Flags).Invoke(o,args);
    static IEnumerable Wait(float seconds,bool real=false)
    {double until=(real?EditorApplication.timeSinceStartup:Time.timeAsDouble)+seconds;while((real?EditorApplication.timeSinceStartup:Time.timeAsDouble)<until)yield return null;}
    static void MouseAt(Vector2 p,bool down=false,bool right=false)
    {InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=p,buttons=(ushort)((down?1:0)|(right?2:0))});}
    static IEnumerable InputFrames(int count)
    {int start=Time.frameCount;while(Time.frameCount-start<count)yield return null;}
    static IEnumerable Click(Vector2 p,bool right=false)
    {MouseAt(p,!right,right);foreach(var x in InputFrames(3))yield return x;MouseAt(p);foreach(var x in InputFrames(3))yield return x;}
    static void KeyDown(Key key)=>InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));
    static void KeyUp()=>InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
    static TowerData Data(string kind)=>AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_"+kind+".asset");
    static Vector2 Screen(Vector3 p)=>Camera.main.WorldToScreenPoint(p);
    static Vector2 VisibleTowerPoint(TowerInstance tower)
    {
        float preferred = tower.Data.TowerName.Contains("Archer") ? 3.9f : tower.Data.TowerName.Contains("Frost") ? 2.3f : 1.7f;
        foreach(float height in new[]{preferred,1f,.5f,2f})
            foreach(float offset in new[]{0f,-.3f,.3f})
            {
                var pixel=Screen(tower.transform.position+new Vector3(offset,height,0));
                if(pixel.x<0||pixel.x>ScreenWidth*.72f||pixel.y<ScreenHeight*.15f||pixel.y>ScreenHeight*.9f)continue;
                if(Physics.Raycast(Camera.main.ScreenPointToRay(pixel),out var hit,200,1<<LayerMask.NameToLayer("Tower"),QueryTriggerInteraction.Collide)&&hit.collider.GetComponentInParent<TowerInstance>()==tower)return pixel;
            }
        throw new Exception("No unobstructed tower click ray for "+tower.Data.TowerName);
    }
    static Vector2 ButtonPoint(Button b)=>RectTransformUtility.WorldToScreenPoint(null,b.GetComponent<RectTransform>().TransformPoint(b.GetComponent<RectTransform>().rect.center));
    static Vector3 FindGround(TowerData data,bool visible=false)
    {
        placement.BeginPlacement(data);
        typeof(GroundPointer).GetProperty("GroundNormal").SetValue(pointer,Vector3.up);
        for(float z=-13;z<=14;z+=2)
            for(float x=-14;x<=14;x+=2)
            {
                var p=new Vector3(x,0,z);if(!(bool)Call(placement,"IsPlacementValid",p))continue;
                var s=Screen(p+Vector3.up);
                if(visible&&(s.x<ScreenWidth*.2f||s.x>ScreenWidth*.65f||s.y<ScreenHeight*.25f||s.y>ScreenHeight*.8f))continue;
                return p;
            }
        throw new Exception("No valid test ground found");
    }
    static float ScreenWidth=>Camera.main.pixelWidth;static float ScreenHeight=>Camera.main.pixelHeight;
    static TowerInstance Build(string kind)
    {
        var p=FindGround(Data(kind));Call(placement,"PlaceTower",p);placement.CancelPlacement();return latest;
    }
    static EnemyHealth Enemy(Vector3 position)
    {var movement=spawner.SpawnEnemy();movement.enabled=false;movement.transform.position=position;Physics.SyncTransforms();return movement.GetComponent<EnemyHealth>();}
    static void ClearEnemies(){foreach(var h in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))h.TakeDamage(10000);}
    static void Stats(TowerInstance t,int level,float damage,float range,float rate)
    {Check(t.Level==level&&Mathf.Approximately(t.Damage,damage)&&Mathf.Approximately(t.AttackRange,range)&&Mathf.Approximately(t.AttacksPerSecond,rate),$"{t.Data.TowerName} L{level}: damage{damage}, range{range}, rate{rate}");}

    static IEnumerator Test()
    {
        foreach(var x in Wait(.3f))yield return x;
        placement=Object.FindFirstObjectByType<TowerPlacement>();selection=Object.FindFirstObjectByType<TowerSelection>();
        gold=Object.FindFirstObjectByType<GoldManager>();spawner=Object.FindFirstObjectByType<EnemySpawner>();pointer=Object.FindFirstObjectByType<GroundPointer>();
        ui=Object.FindFirstObjectByType<TowerManagementUI>();selectedRing=GameObject.Find("SelectedRange").GetComponent<RangeIndicator>();previewRing=GameObject.Find("ConstructionRange").GetComponent<RangeIndicator>();
        var tester=Object.FindFirstObjectByType<EnemySpawnTester>();Check(tester!=null&&spawner.ActiveCount>0,"EnemySpawnTester retained and actually spawning pooled enemies");tester.StopAllCoroutines();tester.enabled=false;ClearEnemies();
        Check(Object.FindObjectsByType<TowerAttack>(FindObjectsSortMode.None).Length==0,"No active preplaced free combat towers");
        Check(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1&&EventSystem.current.currentInputModule is InputSystemUIInputModule,"Exactly one Input System EventSystem");
        Check(Field<TMP_Text>(ui,"goldLabel").text=="GOLD  "+gold.CurrentGold,"Initial/event-driven gold label matches GoldManager");
        gold.AddGold(10000);
        placement.TowerConstructed+=t=>{latest=t;towers.Add(t);t.GetComponent<TowerAttack>().enabled=false;};
        var snapshots=new Dictionary<TowerData,string>();foreach(string kind in new[]{"Archer","Cannon","Frost"})snapshots.Add(Data(kind),EditorJsonUtility.ToJson(Data(kind)));
        string[] kinds={"Archer","Cannon","Frost"};int[] costs={100,150,120};float[] widths={2,2.5f,1.5f};float[] baseDamage={25,50,10};float[] baseRange={7,6,6};float[] baseRate={1,.5f,1};
        // Use the real keyboard, mouse, ground detection and construction input for all three types.
        for(int i=0;i<3;i++)
        {
            var p=FindGround(Data(kinds[i]),true);placement.CancelPlacement();
            KeyDown((Key)((int)Key.Digit1+i));foreach(var x in Wait(.08f))yield return x;KeyUp();
            Check(placement.IsPlacing&&Field<TowerData>(placement,"selectedTower")==Data(kinds[i]),"Key "+(i+1)+" selects "+kinds[i]);
            MouseAt(Screen(p));foreach(var x in Wait(.12f))yield return x;
            Check(pointer.HasGroundHit&&Vector3.Distance(pointer.GroundPoint,p)<.1f,"Actual ground pointer reaches valid "+kinds[i]+" site");
            Check(previewRing.IsVisible&&Mathf.Approximately(previewRing.DisplayedRadius,baseRange[i]),kinds[i]+" construction range matches base range");
            int before=gold.CurrentGold;latest=null;
            foreach(var x in Click(Screen(p)))yield return x;
            Check(latest!=null&&gold.CurrentGold==before-costs[i],kinds[i]+" mouse construction spends "+costs[i]);
            if(latest==null)yield break;
            Check(selection.SelectedTower==null,"Construction click does not also select the new tower");
            Stats(latest,1,baseDamage[i],baseRange[i],baseRate[i]);
            var box=latest.GetComponent<BoxCollider>();Check(box.size.x==widths[i]&&box.size.z==widths[i],kinds[i]+" exact footprint retained");
            foreach(var x in Click(Screen(p),true))yield return x;
            Check(!placement.IsPlacing&&!previewRing.IsVisible,"Right click cancels construction and range");
            var initialPickRay=Camera.main.ScreenPointToRay(Screen(latest.transform.position+Vector3.up));
            if(Physics.Raycast(initialPickRay,out var pickHit,200,1<<LayerMask.NameToLayer("Tower"),QueryTriggerInteraction.Collide))
                report.Add(kinds[i]+" initial base projection hit "+pickHit.collider.name+" on "+pickHit.collider.GetComponentInParent<TowerInstance>().Data.TowerName);
            foreach(var x in Click(VisibleTowerPoint(latest)))yield return x;
            Check(selection.SelectedTower==latest&&selectedRing.IsVisible&&Mathf.Approximately(selectedRing.DisplayedRadius,baseRange[i]),kinds[i]+" selected by actual camera raycast with correct range");
        }
        var archer=towers[0];var cannon=towers[1];var frost=towers[2];
        foreach(var x in Click(Screen(archer.transform.position + Vector3.up * 3.9f)))yield return x;
        Check(selection.SelectedTower==archer,"Clicking Archer rooftop selects through upper trigger without changing footprint");
        var secondArcher=Build("Archer");
        var upgrade=Field<Button>(ui,"upgradeButton");var sell=Field<Button>(ui,"sellButton");
        selection.Select(archer);foreach(var x in Wait(.05f))yield return x;
        int goldBefore=gold.CurrentGold;
        // Put an independently paid test tower behind the UI to detect input leaks.
        var uiPoint=ButtonPoint(upgrade);var uiRay=Camera.main.ScreenPointToRay(uiPoint);new Plane(Vector3.up,Vector3.up).Raycast(uiRay,out float rayDistance);
        var behindPoint=uiRay.GetPoint(rayDistance);behindPoint.y=0;
        var behind=Object.Instantiate(Data("Archer").TowerPrefab,behindPoint,Quaternion.identity).GetComponent<TowerInstance>();
        gold.TrySpend(100);Call(behind,"InitializePurchased",gold,Object.FindFirstObjectByType<GameManager>(),100);behind.GetComponent<TowerAttack>().enabled=false;
        int beforeUI=gold.CurrentGold;
        foreach(var x in Click(uiPoint))yield return x;
        Check(archer.Level==2&&gold.CurrentGold==beforeUI-75&&selection.SelectedTower==archer,"Real Upgrade button spends75, upgrades selected tower and does not select tower behind UI");
        Check(selectedRing.DisplayedRadius==7.5f&&Field<TMP_Text>(ui,"statsLabel").text.Contains("35")&&Field<TMP_Text>(ui,"sellLabel").text.Contains("122"),"Upgrade events immediately refresh statistics, range7.5 and refund122 UI");
        Check(secondArcher.Level==1&&secondArcher.Damage==25,"Upgrading one Archer leaves the second Archer independent");
        var oldSize=archer.GetComponent<BoxCollider>().size;
        Check(archer.TryUpgrade(),"Archer L3 purchase accepted");Stats(archer,3,50,8,1.3f);
        Check(archer.TotalGoldInvested==300&&archer.SellValue==210&&selectedRing.DisplayedRadius==8,"Archer invested300, refund210, selected range8");
        Check(!upgrade.interactable&&Field<TMP_Text>(ui,"upgradeLabel").text=="MAX LEVEL","MAX LEVEL UI disables Upgrade");
        beforeUI=gold.CurrentGold;Check(!archer.TryUpgrade()&&gold.CurrentGold==beforeUI,"Maximum level rejects purchase without spending");
        Check(archer.GetComponent<BoxCollider>().size==oldSize&&archer.GetComponentsInChildren<Collider>(true).Count(c=>!c.isTrigger)==1,"Upgrade preserves the sole non-trigger placement collider dimensions");
        Check(archer.GetComponent<TowerLevelVisual>().GetComponentsInChildren<MeshRenderer>().Count(r=>r.name.StartsWith("Level Gem"))==2,"Level3 shows two lightweight gold level gems");
        Check(cannon.TryUpgrade(),"Cannon L2 upgrade");Stats(cannon,2,70,6.5f,.55f);
        Check(cannon.TryUpgrade(),"Cannon L3 upgrade");Stats(cannon,3,100,7,.65f);Check(cannon.TotalGoldInvested==435&&cannon.SellValue==304,"Cannon invested435 and refund304");
        Check(frost.TryUpgrade(),"Frost L2 upgrade");Stats(frost,2,15,6.5f,1.1f);
        Check(frost.TryUpgrade(),"Frost L3 upgrade");Stats(frost,3,20,7,1.2f);Check(frost.TotalGoldInvested==360&&frost.SellValue==252,"Frost invested360 and refund252");
        foreach(var pair in snapshots)Check(EditorJsonUtility.ToJson(pair.Key)==pair.Value,pair.Key.TowerName+" shared ScriptableObject unchanged at runtime");
        int funds=gold.CurrentGold;gold.TrySpend(funds);selection.Select(secondArcher);
        Check(!secondArcher.CanUpgrade&&!upgrade.interactable&&!secondArcher.TryUpgrade()&&secondArcher.Level==1&&gold.CurrentGold==0,"Insufficient funds disables UI and rejects upgrade with unchanged L1 stats");
        gold.AddGold(funds);Check(upgrade.interactable,"Gold event re-enables affordable upgrade button");
        bool nestedUpgrade=true,nestedSale=true;Action<int> nested=amount=>{nestedUpgrade=secondArcher.TryUpgrade();nestedSale=secondArcher.TrySell();};
        gold.OnGoldChanged+=nested;beforeUI=gold.CurrentGold;bool accepted=secondArcher.TryUpgrade();gold.OnGoldChanged-=nested;
        Check(accepted&&!nestedUpgrade&&!nestedSale&&gold.CurrentGold==beforeUI-75&&secondArcher.TotalGoldInvested==175,"Synchronous gold callbacks cannot reenter upgrade/sell transaction");
        var refundSite=secondArcher.transform.position;beforeUI=gold.CurrentGold;
        Check(secondArcher.TrySell()&&!secondArcher.TrySell()&&gold.CurrentGold==beforeUI+122,"L2 Archer sale refunds exactly122 once");
        Check(selection.SelectedTower==null&&!selectedRing.IsVisible&&!secondArcher.GetComponent<BoxCollider>().enabled&&!secondArcher.GetComponent<TowerAttack>().enabled,"Sale immediately clears selection/range and disables combat/collider");
        pointer.enabled=false;typeof(GroundPointer).GetProperty("GroundNormal").SetValue(pointer,Vector3.up);
        placement.BeginPlacement(Data("Archer"));Check((bool)Call(placement,"IsPlacementValid",refundSite),"Selling releases footprint immediately, before deferred Destroy");
        Call(placement,"PlaceTower",refundSite);Check(latest!=null&&latest!=secondArcher,"Construction immediately succeeds on released footprint");placement.CancelPlacement();pointer.enabled=true;
        // Construction over UI must neither build nor select the paid tower behind it.
        selection.Select(archer);placement.BeginPlacement(Data("Frost"));Check(selection.SelectedTower==null&&!selectedRing.IsVisible,"Starting construction clears selection/range");
        int count=towers.Count;beforeUI=gold.CurrentGold;foreach(var x in Click(uiPoint))yield return x;
        Check(count==towers.Count&&gold.CurrentGold==beforeUI&&selection.SelectedTower==null&&!previewRing.IsVisible,"UI click during construction never builds/selects behind UI and hides placement ring");
        KeyDown(Key.Escape);foreach(var x in Wait(.08f))yield return x;KeyUp();Check(!placement.IsPlacing,"Escape cancels construction");
        selection.Select(archer);KeyDown(Key.Escape);foreach(var x in Wait(.08f))yield return x;KeyUp();Check(selection.SelectedTower==null&&!selectedRing.IsVisible,"Escape clears tower selection");
        // A child collider resolves to the owning tower, followed by empty-ground deselection.
        var child=new GameObject("Temporary child collider");child.transform.SetParent(archer.transform,false);child.layer=LayerMask.NameToLayer("Tower");child.transform.localPosition=Vector3.up*2.5f;child.AddComponent<BoxCollider>();
        Physics.SyncTransforms();foreach(var x in Click(Screen(child.transform.position)))yield return x;
        Check(selection.SelectedTower==archer,"Child collider raycast resolves TowerInstance in parent");Object.Destroy(child);
        var empty=FindGround(Data("Archer"),true);placement.CancelPlacement();foreach(var x in Wait(.04f))yield return x;
        var emptyRay=Camera.main.ScreenPointToRay(Screen(empty));
        if(Physics.Raycast(emptyRay,out var obstructing,200,1<<LayerMask.NameToLayer("Tower"),QueryTriggerInteraction.Collide))
            report.Add("Initial empty-site projection actually hit " + obstructing.collider.name + "; choosing an unobstructed camera ray.");
        bool emptyFound=false;
        for(float z=-15;z<=15&&!emptyFound;z+=2)
            for(float x=-15;x<=15&&!emptyFound;x+=2)
            {
                var candidate=new Vector3(x,0,z);var pixel=Screen(candidate);
                if(pixel.x<ScreenWidth*.22f||pixel.x>ScreenWidth*.62f||pixel.y<ScreenHeight*.25f||pixel.y>ScreenHeight*.75f)continue;
                var ray=Camera.main.ScreenPointToRay(pixel);
                if(Physics.Raycast(ray,200,1<<LayerMask.NameToLayer("Tower"),QueryTriggerInteraction.Collide))continue;
                if(!Physics.Raycast(ray,200,pointer.GroundMask,QueryTriggerInteraction.Ignore))continue;
                empty=candidate;emptyFound=true;
            }
        Check(emptyFound,"A visibly empty ground ray is available for deselection");
        foreach(var x in Click(Screen(empty)))yield return x;Check(selection.SelectedTower==null,"Clicking empty ground clears selection");
        var disposable=Build("Archer");selection.Select(disposable);Object.Destroy(disposable.gameObject);foreach(var x in Wait(.05f))yield return x;
        Check(selection.SelectedTower==null&&!selectedRing.IsVisible,"Externally destroyed selected tower clears selection and ring safely");
        // U and Delete travel through the actual selection input.
        var shortcut=Build("Archer");selection.Select(shortcut);foreach(var x in Wait(.04f))yield return x;
        KeyDown(Key.U);foreach(var x in Wait(.08f))yield return x;KeyUp();Check(shortcut.Level==2,"U shortcut upgrades selected tower");
        beforeUI=gold.CurrentGold;KeyDown(Key.Delete);foreach(var x in Wait(.08f))yield return x;KeyUp();Check(gold.CurrentGold==beforeUI+122&&selection.SelectedTower==null,"Delete shortcut sells once for122");
        // L1 Archer shot, then upgrade while it is in flight: damage snapshot and cooldown remain authoritative.
        var shooter=Build("Archer");var attack=shooter.GetComponent<TowerAttack>();var health=Enemy(shooter.transform.position+Vector3.forward*4);
        var shots=new List<float>();attack.AttackSucceeded+=h=>shots.Add(Time.time);attack.enabled=true;
        while(shots.Count==0)yield return null;
        float timer=Field<float>(attack,"attackTimer");Check(shooter.TryUpgrade()&&Mathf.Approximately(timer,Field<float>(attack,"attackTimer")),"Upgrade leaves the remaining attack cooldown unchanged");
        foreach(var x in Wait(.45f))yield return x;
        Check(health.CurrentHealth==75&&shots.Count==1,"Already-launched L1 arrow retains25 damage; upgrade grants no free attack");
        foreach(var x in Wait(.85f))yield return x;attack.enabled=false;
        Check(health.CurrentHealth==40&&shots.Count==2&&shots[1]-shots[0]>=.98f,"Next Archer attack deals35 only after original one-second cooldown");ClearEnemies();
        health=Enemy(cannon.transform.position+Vector3.forward*3);beforeUI=gold.CurrentGold;
        cannon.GetComponent<TowerAttack>().enabled=true;foreach(var x in Wait(.08f))yield return x;cannon.GetComponent<TowerAttack>().enabled=false;
        foreach(var x in Wait(.45f))yield return x;
        Check(!health.gameObject.activeSelf&&health.IsDead&&gold.CurrentGold==beforeUI+10,"L3 Cannon launches effective100 damage and kill still returns enemy/rewards10");
        // Selling during flight preserves Cannon splash, projectile release and independent VFX.
        var source=Build("Cannon");var origin=source.transform.position+Vector3.forward*4;
        var primary=Enemy(origin);var near=Enemy(origin+Vector3.right*2);var far=Enemy(origin+Vector3.right*2.6f);
        var cannonAttack=source.GetComponent<TowerAttack>();int soldShot=0;
        cannonAttack.AttackSucceeded+=h=>{soldShot++;source.TrySell();};beforeUI=gold.CurrentGold;cannonAttack.enabled=true;
        foreach(var x in Wait(.65f))yield return x;
        Check(soldShot==1&&gold.CurrentGold==beforeUI+105&&primary.CurrentHealth==50&&near.CurrentHealth==50&&far.CurrentHealth==100,"Sold L1 Cannon refunds105; in-flight splash still deals50 within2.5 only");
        Check(Object.FindObjectsByType<TowerProjectile>(FindObjectsSortMode.None).Length==0&&Object.FindFirstObjectByType<CombatEffectPool>().ActiveCount>0,"Projectile returns while independent impact VFX continue after sale");ClearEnemies();
        // Upgraded Frost passes effective damage while preserving slow parameters.
        health=Enemy(frost.transform.position+Vector3.forward*3);var frostAttack=frost.GetComponent<TowerAttack>();frostAttack.enabled=true;
        foreach(var x in Wait(.08f))yield return x;frostAttack.enabled=false;foreach(var x in Wait(.4f))yield return x;
        Check(health.CurrentHealth==80&&Mathf.Approximately(health.GetComponent<EnemyStatusEffects>().MovementSpeedMultiplier,.6f),"L3 Frost deals20 and retains40% slow");
        foreach(var x in Wait(2.1f))yield return x;Check(!health.GetComponent<EnemyStatusEffects>().IsSlowed,"Frost slow still expires after two seconds");ClearEnemies();
        // Range geometry contains exact radius and remains collider-free through camera zoom changes.
        selection.Select(archer);var line=selectedRing.GetComponent<LineRenderer>();var points=new Vector3[line.positionCount];line.GetPositions(points);
        Check(points.All(p=>Mathf.Abs(p.magnitude-8)<.001f)&&line.positionCount==96,"Selected ring geometry has exact eight-unit effective radius");
        Check(Object.FindFirstObjectByType<TowerRangeIndicators>().GetComponentsInChildren<Collider>(true).Length==0,"Range visuals contain no raycast/blocking colliders");
        ScreenCapture.CaptureScreenshot("Library/Milestone13-Management.png");foreach(var x in Wait(.2f))yield return x;
        var cameraController=Camera.main.GetComponentInParent<MonoBehaviour>();
        float oldZoom=Camera.main.orthographicSize;Camera.main.orthographicSize=28;foreach(var x in Wait(.06f))yield return x;
        Check(line.widthMultiplier>=4*Camera.main.orthographicSize/Camera.main.pixelHeight-.0001f,"Range line adapts to zoom for minimum screen visibility");Camera.main.orthographicSize=oldZoom;
        var unowned=Object.Instantiate(Data("Archer").TowerPrefab,Vector3.zero,Quaternion.identity).GetComponent<TowerInstance>();beforeUI=gold.CurrentGold;
        Check(!unowned.CanOperate&&!unowned.TryUpgrade()&&!unowned.TrySell()&&unowned.TotalGoldInvested==0&&gold.CurrentGold==beforeUI,"Unpaid prefab instances cannot attack, upgrade or generate refunds");Object.Destroy(unowned.gameObject);
        // Exact refund examples and one-time sale at each requested maximum level.
        foreach(var t in new[]{archer,cannon,frost})
        {int refund=t.SellValue;beforeUI=gold.CurrentGold;Check(t.TrySell()&&!t.TrySell()&&gold.CurrentGold==beforeUI+refund,t.Data.TowerName+" max-level refund exactly"+refund+" once");}
        var baseSeller=Build("Archer");selection.Select(baseSeller);foreach(var x in Wait(.04f))yield return x;
        Canvas.ForceUpdateCanvases();beforeUI=gold.CurrentGold;foreach(var x in Click(ButtonPoint(sell)))yield return x;
        Check(gold.CurrentGold==beforeUI+70&&selection.SelectedTower==null,"Real Sell button refunds L1 Archer exactly70 and clears selection (gold"+gold.CurrentGold+", expected"+(beforeUI+70)+")");
        var blocked=Build("Archer");selection.Select(blocked);placement.BeginPlacement(Data("Cannon"));Time.timeScale=0;beforeUI=gold.CurrentGold;count=towers.Count;
        foreach(var x in Wait(.1f,true))yield return x;
        Check(!blocked.TryUpgrade()&&!blocked.TrySell()&&gold.CurrentGold==beforeUI&&!placement.IsPlacing,"Pause rejects upgrade/sale and cancels construction");
        placement.BeginPlacement(Data("Archer"));Check(!placement.IsPlacing&&towers.Count==count,"Pause rejects starting construction");
        Time.timeScale=1;selection.Select(blocked);foreach(var x in Wait(.05f))yield return x;
        Object.FindFirstObjectByType<CastleHealth>().TakeDamage(10000);foreach(var x in Wait(.1f,true))yield return x;
        beforeUI=gold.CurrentGold;Check(!blocked.TryUpgrade()&&!blocked.TrySell()&&gold.CurrentGold==beforeUI&&selection.SelectedTower==null&&!selectedRing.IsVisible,"Defeat rejects transactions and clears selection/range");
        placement.BeginPlacement(Data("Archer"));Check(!placement.IsPlacing,"Defeat rejects construction");
        Check(!gold.TrySpend(-1)&&gold.CurrentGold>=0,"Negative purchases rejected; gold remains nonnegative");
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"No missing scripts in runtime hierarchy");
        foreach(var pair in snapshots)Check(EditorJsonUtility.ToJson(pair.Key)==pair.Value,"Final shared data unchanged: "+pair.Key.TowerName);
        report.Add("Screenshot: Library/Milestone13-Management.png; test funds/objects existed only in Play Mode.");
    }
}
