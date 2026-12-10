#if EXPEDITION_STANDALONE_VERIFY
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public sealed partial class PortfolioStandaloneVerification
{
    EnemyData[] enemyData;BossDefinition titan;int spawned;
    void Synthetic(int towerCount,int enemies,bool twice)
    {
        Cache();waves.enabled=false;gold.AddGold(100000);typeof(CastleHealth).GetProperty("CurrentHealth").SetValue(Find<CastleHealth>(),1000000);
        var roster=Field<EnemyRoster>(waves,"enemyRoster");enemyData=Field<EnemyData[]>(roster,"enemies");titan=Field<BossRoster>(waves,"bossRoster").GetBoss(20);spawned=0;
        string[] kinds={"archer","cannon","frost","arcane","war_banner","storm"};
        for(int i=0;i<towerCount;i++){var tower=Build(kinds[i%6]);if(tower!=null&&i%2==0){tower.TryUpgrade();tower.TryUpgrade();}}
        if(twice)game.SetDoubleSpeed();TopUp(enemies);
    }
    void TopUp(int population)
    {
        while(spawner.ActiveCount<population)
        {
            EnemyMovement enemy;
            if(spawner.ActiveBoss==null&&population>0)enemy=spawner.SpawnBoss(titan,EnemyDifficulty.Calculate(titan.EnemyData,20),(d,n)=>{for(int i=0;i<n;i++)spawner.SpawnEnemy(d,EnemyDifficulty.Calculate(d,20));});
            else {var d=enemyData[spawned%enemyData.Length];enemy=spawner.SpawnEnemy(d,EnemyDifficulty.Calculate(d,20));}
            if(enemy==null)throw new Exception("Synthetic spawn failed");
            int segment=1+spawned%(path.Count-2);Vector3 p=Vector3.Lerp(path.GetWaypoint(segment-1),path.GetWaypoint(segment),(spawned*.61803398875f)%1);float distance=0;
            for(int j=1;j<segment;j++)distance+=Vector3.Distance(path.GetWaypoint(j-1),path.GetWaypoint(j));distance+=Vector3.Distance(path.GetWaypoint(segment-1),p);
            enemy.transform.position=p;Set(enemy,"waypointIndex",segment);Set(enemy,"distanceTravelled",distance);spawned++;
        }
    }
    [Serializable]class ProfileResult
    {
        public string source="Rendered macOS Universal Mono Development player; isolated synthetic fixture, not release or Windows FPS",scenario,device,cpu,gpu,os,unity,quality;
        public int width,height,towers,targetEnemies,peakEnemies,samples,gcCollections;public double warmupSeconds=10,sampleSeconds=30,meanMs,p95Ms,p99Ms,maxMs;public string[] counters;public double[] counterMeans;
    }
    IEnumerator Profile()
    {
        Screen.SetResolution(1920,1080,FullScreenMode.Windowed);QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        yield return new WaitForSecondsRealtime(2);
        string[] names={"Idle","Late","Stress120","Late2x"};int[] counts={0,40,120,40};
        var available=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(available);
        string[] wanted={"Main Thread","GPU Frame Time","GC Allocated In Frame","Total Used Memory","Total Reserved Memory","GC Used Memory","GC Reserved Memory","Draw Calls Count","Batches Count","SetPass Calls Count","Physics.Simulate","ED.Targeting","ED.BannerQuery","ED.Storm","ED.StatusRefresh","ED.ProjectileLaunch"};
        for(int phase=0;phase<names.Length;phase++)
        {
            yield return Load("GameScene");Synthetic(phase==0?0:30,counts[phase],phase==3);
            double until=Time.realtimeSinceStartupAsDouble+10;while(Time.realtimeSinceStartupAsDouble<until){TopUp(counts[phase]);yield return null;}
            Check(Camera.main.pixelWidth==1920&&Camera.main.pixelHeight==1080,names[phase]+": actual1920x1080 render");
            var recorders=new Dictionary<string,ProfilerRecorder>();ProfilerRecorderHandle.GetAvailable(available);
            foreach(var handle in available){var d=ProfilerRecorderHandle.GetDescription(handle);if(!wanted.Contains(d.Name)||recorders.ContainsKey(d.Name))continue;var r=new ProfilerRecorder(handle,1,ProfilerRecorderOptions.StartImmediately|ProfilerRecorderOptions.SumAllSamplesInFrame|ProfilerRecorderOptions.WrapAroundWhenCapacityReached);if(r.Valid)recorders.Add(d.Name,r);else r.Dispose();}
            string[] keys=recorders.Keys.ToArray();var counters=recorders.Values.ToArray();double[] sums=new double[keys.Length];var times=new List<double>(32768);
            var frameData=new List<(double ms,long gc,int e)>(32768);int peak=0,gc=GC.CollectionCount(0);double last=Time.realtimeSinceStartupAsDouble;until=last+30;
            while(Time.realtimeSinceStartupAsDouble<until)
            {
                yield return null;double now=Time.realtimeSinceStartupAsDouble,ms=(now-last)*1000;last=now;TopUp(counts[phase]);times.Add(ms);peak=Math.Max(peak,spawner.ActiveCount);
                for(int i=0;i<counters.Length;i++)sums[i]+=counters[i].LastValue;
                frameData.Add((ms,recorders.TryGetValue("GC Allocated In Frame",out var allocation)?allocation.LastValue:-1,spawner.ActiveCount));
            }
            foreach(var r in counters)r.Dispose();var sorted=times.OrderBy(v=>v).ToArray();
            var result=new ProfileResult{scenario=names[phase],device=SystemInfo.deviceModel,cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,os=SystemInfo.operatingSystem,unity=Application.unityVersion,quality=QualitySettings.names[QualitySettings.GetQualityLevel()],width=Camera.main.pixelWidth,height=Camera.main.pixelHeight,towers=towers.Count,targetEnemies=counts[phase],peakEnemies=peak,samples=times.Count,gcCollections=GC.CollectionCount(0)-gc,meanMs=times.Average(),p95Ms=sorted[(int)Math.Ceiling(sorted.Length*.95)-1],p99Ms=sorted[(int)Math.Ceiling(sorted.Length*.99)-1],maxMs=sorted.Last(),counters=keys,counterMeans=sums.Select(v=>v/times.Count).ToArray()};
            File.WriteAllText(output+"/standalone-"+names[phase]+".json",JsonUtility.ToJson(result,true));
            File.WriteAllText(output+"/standalone-"+names[phase]+"-frames.csv","frame,ms,gcBytes,enemies\n"+string.Join("\n",frameData.Select((v,i)=>string.Format(CultureInfo.InvariantCulture,"{0},{1:F4},{2},{3}",i,v.ms,v.gc,v.e))));
        }
        File.WriteAllText(output+"/standalone-soak.csv","cycle,phase,managedBytes,unityAllocatedBytes,meshes,materials,audioManagers,audioSources,eventSystems,generatedMeshes\n");
        for(int cycle=0;cycle<10;cycle++)
        {
            yield return Load("MainMenu");var unload=Resources.UnloadUnusedAssets();yield return unload;GC.Collect();yield return Frames();Snapshot(cycle,"menu");Services("Soak menu"+cycle);
            yield return Load("GameScene");Synthetic(30,120,false);double until=Time.realtimeSinceStartupAsDouble+20;
            while(Time.realtimeSinceStartupAsDouble<until){TopUp(120);yield return null;}game.Pause();yield return Frames(3);Check(Time.timeScale==0,"Soak pause"+cycle);game.Resume();Snapshot(cycle,"combat");
            var old=game;game.RestartExpedition();yield return Frames();Check(old==null,"Soak restart destroys old manager"+cycle);Snapshot(cycle,"restart");
        }
        yield return Load("MainMenu");yield return Resources.UnloadUnusedAssets();GC.Collect();yield return new WaitForSecondsRealtime(2);Snapshot(10,"final-menu");Services("Final soak menu");
    }
    void Snapshot(int cycle,string phase)
    {
        var meshes=Resources.FindObjectsOfTypeAll<Mesh>();int generated=meshes.Count(m=>m.name=="GeneratedRoadMesh"||m.name=="ThemedGroundSurface"||m.name=="Nonblocking Vegetation Mesh"||m.name=="Exterior Framing Mesh"||m.name=="Nonbuildable Boundary Mesh");
        File.AppendAllText(output+"/standalone-soak.csv",$"{cycle},{phase},{Profiler.GetMonoUsedSizeLong()},{Profiler.GetTotalAllocatedMemoryLong()},{meshes.Length},{Resources.FindObjectsOfTypeAll<Material>().Length},{FindObjectsByType<AudioManager>(FindObjectsSortMode.None).Length},{AudioManager.Instance.GetComponentsInChildren<AudioSource>().Length},{FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length},{generated}\n");
        if(phase.Contains("menu"))Check(generated==0,"No generated map meshes in menu"+cycle);
    }
}
#endif
