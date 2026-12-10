#if EXPEDITION_STANDALONE_VERIFY
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// Explicit CLI-only verification in a separate verification player/product identity.
// Entire type, bootstrap and helpers are absent from release assemblies.
public sealed partial class PortfolioStandaloneVerification : MonoBehaviour
{
    static string output, mode;
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    readonly Dictionary<string,TowerData> data=new();
    readonly List<TowerInstance> towers=new();
    readonly List<Vector3> route=new();
    readonly Dictionary<string,List<Vector3>> sites=new();
    TowerPlacement placement; GoldManager gold; GameManager game; WaveManager waves; EnemySpawner spawner; WaypointPath path;
    int passes,failures,upgrades,purchases; bool beamCaptured,chainCaptured; int chainSegments;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-ed-verify");if(i<0||i+1>=args.Length)return;
        mode=args[i+1];i=Array.IndexOf(args,"-ed-output");if(i<0||i+1>=args.Length)throw new Exception("Verification output required");
        output=Path.GetFullPath(args[i+1]);Directory.CreateDirectory(output);
        if(Application.productName!="Expedition Defenders Verification")throw new Exception("Refusing verification against production identity");
        if(mode=="flows") { var fresh=ProgressionSaveData.CreateDefault();fresh.crystals=300;Directory.CreateDirectory(Application.persistentDataPath);File.WriteAllText(ProgressionSaveSystem.SavePath,JsonUtility.ToJson(fresh,true));if(File.Exists(ProgressionSaveSystem.BackupPath))File.Delete(ProgressionSaveSystem.BackupPath); }
        var go=new GameObject("Explicit standalone verification");Object.DontDestroyOnLoad(go);go.AddComponent<PortfolioStandaloneVerification>();
    }
    void Start()
    {
        Application.runInBackground=true;Application.logMessageReceived+=Log;
        File.WriteAllText(output+"/"+mode+"-checks.txt","Actual macOS standalone " + (Debug.isDebugBuild ? "Development" : "non-Development") + "/Mono verification; isolated product/save identity. UI tests invoke real UnityEvent handlers; native input smoke is reported separately.\n");
        if(mode=="profile") { beamCaptured=true;chainCaptured=true; }
        StartCoroutine(Run());
    }
    void Log(string text,string trace,LogType type)
    {if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){failures++;File.AppendAllText(output+"/"+mode+"-checks.txt","FAIL RUNTIME "+text+" "+trace+"\n");Application.Quit(1);}}
    void Check(bool condition,string message)
    {if(condition)passes++;else failures++;File.AppendAllText(output+"/"+mode+"-checks.txt",(condition?"PASS ":"FAIL ")+message+"\n");}
    static T Find<T>() where T:Object=>Object.FindFirstObjectByType<T>();
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,Flags).GetValue(o);
    static void Set(object o,string name,object value)=>o.GetType().GetField(name,Flags).SetValue(o,value);
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Flags).Invoke(o,args);
    static void Click(object o,string field){var button=Field<Button>(o,field);if(!button.interactable)throw new Exception("Disabled button "+field);button.onClick.Invoke();}
    static IEnumerator Frames(int count=12){for(int i=0;i<count;i++)yield return null;}
    IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(output+"/"+name+".png");yield return null;}
    IEnumerator Load(string scene){SceneManager.LoadScene(scene);yield return Frames();}
    void Services(string context)
    {
        Check(Object.FindObjectsByType<AudioManager>(FindObjectsSortMode.None).Length==1,context+": one audio service");
        Check(AudioManager.Instance.GetComponentsInChildren<AudioSource>().Length==18,context+":18 sources");
        Check(Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length==1,context+": one EventSystem");
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).All(t=>t.GetComponents<MonoBehaviour>().All(m=>m!=null)),context+": no missing scripts");
    }
    void Cache()
    {
        placement=Find<TowerPlacement>();gold=Find<GoldManager>();game=Find<GameManager>();waves=Find<WaveManager>();spawner=Find<EnemySpawner>();path=Find<WaypointPath>();
        towers.Clear();sites.Clear();route.Clear();upgrades=purchases=0;
        var pointer=Find<GroundPointer>();pointer.enabled=false;typeof(GroundPointer).GetProperty("GroundNormal").SetValue(pointer,Vector3.up);
        for(int segment=1;segment<path.Count;segment++){Vector3 a=path.GetWaypoint(segment-1),b=path.GetWaypoint(segment);int n=Mathf.CeilToInt(Vector3.Distance(a,b));for(int j=0;j<n;j++)route.Add(Vector3.Lerp(a,b,(float)j/n));}
        var controller=Find<CameraController>();controller.enabled=false;Camera.main.transform.position=new Vector3(20,31,-27);Camera.main.transform.LookAt(Vector3.zero);Camera.main.orthographicSize=27;
    }
    List<Vector3> Candidates(TowerData d)
    {
        if(sites.TryGetValue(d.TowerId,out var list))return list;
        var scored=new List<(Vector3 p,float score)>();
        for(float z=-22;z<=22;z+=2.2f)for(float x=-22;x<=22;x+=2.2f){var p=new Vector3(x,0,z);float score=0;for(int i=0;i<route.Count;i++)if((p-route[i]).sqrMagnitude<d.AttackRange*d.AttackRange)score+=1+.15f*(1-(float)i/route.Count);if(score>2)scored.Add((p,score));}
        list=scored.OrderByDescending(s=>s.score).ThenBy(s=>s.p.z).ThenBy(s=>s.p.x).Select(s=>s.p).ToList();sites.Add(d.TowerId,list);return list;
    }
    TowerInstance Build(string id)
    {
        var d=data[id];if(gold.CurrentGold<d.Cost)return null;placement.BeginPlacement(d);if(!placement.IsPlacing)return null;Physics.SyncTransforms();
        IEnumerable<Vector3> candidates=Candidates(d);if(id=="war_banner")candidates=candidates.OrderByDescending(p=>towers.Where(t=>t!=null&&t.Data.TowerId!="war_banner"&&(t.transform.position-p).sqrMagnitude<d.AttackRange*d.AttackRange).Sum(t=>t.Damage*t.AttacksPerSecond));
        Vector3? site=null;foreach(var p in candidates)if((bool)Call(placement,"IsPlacementValid",p)){site=p;break;}
        if(!site.HasValue){placement.CancelPlacement();return null;}
        TowerInstance tower=null;Action<TowerInstance> handler=t=>tower=t;placement.TowerConstructed+=handler;Call(placement,"PlaceTower",site.Value);placement.TowerConstructed-=handler;placement.CancelPlacement();
        if(tower!=null){towers.Add(tower);purchases++;if(tower.TryGetComponent<ArcaneAttack>(out var arcane))arcane.BeamFired+=Beam;if(tower.TryGetComponent<StormAttack>(out var storm))storm.LightningSegmentFired+=Chain;}
        return tower;
    }
    void Beam(Vector3 a,Vector3 b,bool boss){if(boss&&!beamCaptured){beamCaptured=true;StartCoroutine(Shot("arcane-beam"));}}
    void Chain(Vector3 a,Vector3 b){if(++chainSegments>=3&&!chainCaptured){chainCaptured=true;StartCoroutine(Shot("storm-chain"));}}
    IEnumerator Run()
    {
        yield return Frames();foreach(var d in Field<TowerData[]>(Find<MainMenuUI>(),"towers"))data.Add(d.TowerId,d);
        File.WriteAllText(output+"/runtime.json",JsonUtility.ToJson(new RuntimeInfo{unity=Application.unityVersion,product=Application.productName,save=Application.persistentDataPath,device=SystemInfo.deviceModel,cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,os=SystemInfo.operatingSystem,quality=QualitySettings.names[QualitySettings.GetQualityLevel()],development=Debug.isDebugBuild,width=Camera.main.pixelWidth,height=Camera.main.pixelHeight},true));
        if(mode=="cold")
        {Check(ProgressionSaveSystem.TryGetSnapshot(out var save,out _)&&save.unlockedTowerIds.Count==6&&save.victories>=1&&save.defeats>=1,"Progression survives actual process restart");Check(Mathf.Approximately(AudioManager.Instance.MasterVolume,.37f)&&Mathf.Approximately(AudioManager.Instance.MusicVolume,.21f),"Audio preferences survive actual process restart");Services("Cold player");}
        else if(mode=="flows")yield return Flows();
        else if(mode=="profile")yield return Profile();
        else throw new Exception("Unknown verification mode");
        File.AppendAllText(output+"/"+mode+"-checks.txt",$"RESULT: {passes} passed, {failures} failures\n");
        if(SceneManager.GetActiveScene().name!="MainMenu")yield return Load("MainMenu");
        Click(Find<MainMenuUI>(),"quitButton");
    }
    [Serializable] class RuntimeInfo{public string unity,product,save,device,cpu,gpu,os,quality;public bool development;public int width,height;}
    IEnumerator Flows()
    {
        Services("Startup");Check(ProgressionSaveSystem.TryGetSnapshot(out var fresh,out _)&&fresh.unlockedTowerIds.Count==3,"Fresh fixture has exactly three starter towers");
        yield return Shot("main-menu");var menu=Find<MainMenuUI>();Click(menu,"collectionButton");yield return Frames();yield return Shot("collection");Click(menu,"homeButton");Click(menu,"startButton");yield return Frames();Cache();
        Check(gold.CurrentGold==350&&Find<CastleHealth>().CurrentHealth==20&&waves.TotalWaves==20,"Production350gold/20HP/20waves start");
        placement.BeginPlacement(data["arcane"]);Check(!placement.IsPlacing,"Locked ownership rejected through actual placement entry point");
        placement.BeginPlacement(data["archer"]);Check(!(bool)Call(placement,"IsPlacementValid",path.GetWaypoint(1)),"Road placement rejected");Check(!(bool)Call(placement,"IsPlacementValid",new Vector3(26,0,26)),"Outside footprint rejected");placement.CancelPlacement();
        var tower=Build("archer");Check(tower!=null&&gold.CurrentGold==250,"Legal construction charges100");
        placement.BeginPlacement(data["archer"]);Check(!(bool)Call(placement,"IsPlacementValid",tower.transform.position),"Tower overlap rejected");placement.CancelPlacement();
        Check(tower.TryUpgrade()&&gold.CurrentGold==175&&tower.Level==2,"Actual upgrade costs75 and sets level2");Check(tower.TrySell()&&gold.CurrentGold==297,"Actual sale refunds122 once");Check(!tower.TrySell()&&gold.CurrentGold==297,"Double sell rejected");
        game.Pause();yield return Frames();Check(Time.timeScale==0&&game.IsPaused,"Pause freezes game");game.Resume();game.SetDoubleSpeed();Check(Time.timeScale==2,"2x speed");game.SetNormalSpeed();
        var old=game;game.RestartExpedition();yield return Frames();Cache();Check(old==null&&gold.CurrentGold==350&&Time.timeScale==1,"Actual restart resets scene and economy");
        game.Pause();var ui=Find<ExpeditionMenuUI>();Click(ui,"pauseMainMenuButton");yield return Frames();Check(SceneManager.GetActiveScene().name=="GameScene","Active abandonment needs confirmation");Click(ui,"confirmButton");yield return Frames();
        menu=Find<MainMenuUI>();Check(SceneManager.GetActiveScene().name=="MainMenu","Confirmed return to menu");Click(menu,"settingsButton");yield return Frames();var settings=Find<AudioSettingsUI>();
        Field<Slider>(settings,"master").value=.37f;Field<Slider>(settings,"music").value=.21f;Field<Slider>(settings,"sfx").value=.43f;Field<Slider>(settings,"ui").value=.64f;Click(settings,"closeButton");
        Click(menu,"summoningButton");yield return Frames();var summon=Find<TowerSummoningUI>();
        for(int i=0;i<3;i++){Click(summon,"summonButton");yield return new WaitForSecondsRealtime(1.4f);Check(summon.LastUnlockedTowerId!=null,"Actual committed summon "+i);if(i==0)yield return Shot("summon-reveal");Click(summon,"continueButton");}
        Check(ProgressionSaveSystem.TryGetSnapshot(out var unlocked,out _)&&unlocked.crystals==0&&unlocked.unlockedTowerIds.Count==6,"Three nonduplicate100-crystal unlock transactions");Click(menu,"homeButton");Click(menu,"startButton");yield return Frames();Cache();
        yield return LegalExpedition();yield return new WaitForSecondsRealtime(.5f);yield return Shot("victory");
        Check(Find<ExpeditionRewardManager>().HasSavedResult,"Victory settles to isolated standalone JSON");Click(Find<ExpeditionMenuUI>(),"resultMainMenuButton");yield return Frames();Services("After victory");
        yield return Load("GameSceneCanyon");Cache();yield return Shot("scorched-canyon");yield return Load("GameSceneFrozen");Cache();yield return Shot("frozen-highlands");
        double end=Time.realtimeSinceStartupAsDouble+90;while(!game.IsFinished&&Time.realtimeSinceStartupAsDouble<end){Time.timeScale=8;if(waves.CanStartWave)waves.StartNextWave();yield return null;}
        Check(game.CurrentState==GameState.Defeat&&Find<ExpeditionRewardManager>().EarnedCrystals==0,"Genuine undefended defeat and zero reward");yield return new WaitForSecondsRealtime(.4f);yield return Shot("defeat");Click(Find<ExpeditionMenuUI>(),"resultMainMenuButton");yield return Frames();
        menu=Find<MainMenuUI>();Click(menu,"statisticsButton");yield return Frames();yield return Shot("lifetime-statistics");Click(menu,"homeButton");Services("Completed flows");
    }
    void Decision()
    {
        if(towers.Count<4){Build("archer");return;}
        string[] composition={"archer","cannon","frost","arcane","war_banner","storm","archer","cannon"};
        if(towers.Count>=8&&upgrades<towers.Count-5){var t=towers.Where(x=>x.CanUpgrade&&x.Data.TowerId!="war_banner").OrderBy(x=>x.Level).ThenByDescending(x=>x.Data.TowerId=="archer"?2:x.Data.TowerId=="cannon"?1:0).FirstOrDefault();if(t!=null&&t.TryUpgrade()){upgrades++;return;}}
        if(towers.Count<32)Build(composition[(towers.Count-4)%composition.Length]);else{var t=towers.FirstOrDefault(x=>x.CanUpgrade);if(t!=null&&t.TryUpgrade())upgrades++;}
    }
    IEnumerator LegalExpedition()
    {
        double end=Time.realtimeSinceStartupAsDouble+420;float next=0;bool combat=false,boss=false;int earned=0,spent=0,last=350;
        Action<int> transaction=v=>{if(v>last)earned+=v-last;else spent+=last-v;last=v;};gold.OnGoldChanged+=transaction;
        while(!game.IsFinished&&Time.realtimeSinceStartupAsDouble<end)
        {
            Time.timeScale=8;if(Time.time>=next){next=Time.time+.5f;Decision();if(waves.CanStartWave)waves.StartNextWave();}
            if(!boss&&spawner.ActiveBoss!=null){boss=true;yield return Shot("boss-battle");}
            if(!combat&&waves.CurrentWaveNumber>=10&&spawner.ActiveCount>5){combat=true;yield return Shot("active-combat");yield return Shot("emerald-forest");}
            yield return null;
        }
        gold.OnGoldChanged-=transaction;
        Check(game.CurrentState==GameState.Victory&&waves.CompletedWaveCount==20&&spawner.BossesKilled==4,"Legitimate standalone mixed twenty-wave victory/four bosses (8x functional acceleration)");
        Check(350+earned-spent==gold.CurrentGold,"Legal expedition gold accounting");
        File.WriteAllText(output+"/standalone-expedition.json",JsonUtility.ToJson(new ExpeditionResult{outcome=game.CurrentState.ToString(),waves=waves.CompletedWaveCount,bosses=spawner.BossesKilled,kills=spawner.TotalKills,escaped=spawner.TotalEscaped,hp=Find<CastleHealth>().CurrentHealth,earned=earned,spent=spent,gold=gold.CurrentGold,built=purchases,upgraded=upgrades,crystals=Find<ExpeditionRewardManager>().EarnedCrystals,gameSeconds=Find<ExpeditionStatistics>().ElapsedGameTime},true));
    }
    [Serializable]class ExpeditionResult{public string outcome;public int waves,bosses,kills,escaped,hp,earned,spent,gold,built,upgraded,crystals;public float gameSeconds;}
}
#endif
