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

public static class BossVisualBuilder
{
    const string Art="Assets/_Project/Art/Bosses/";
    const string Mats="Assets/_Project/Materials/Bosses/";
    const string Fx="Assets/_Project/Prefabs/VFX/";
    static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    static readonly Dictionary<string,int> paletteIndices=new Dictionary<string,int>();
    static Material sharedPalette;
    static readonly Dictionary<string,PooledCombatEffect> deaths=new Dictionary<string,PooledCombatEffect>();
    static string currentKind;
    [MenuItem("Tools/ExpeditionDefenders/Milestone 17.3/Build Boss Presentation")]
    public static void Build()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode||scene.isDirty||scene.path!="Assets/_Project/Scenes/GameScene.unity")
            throw new InvalidOperationException("Open and save GameScene in Edit Mode before generating boss visuals.");
        Directory.CreateDirectory(Art);Directory.CreateDirectory(Mats);AssetDatabase.Refresh();
        Palette();Shapes();
        foreach(string kind in new[]{"GoblinKing","AlphaWolf","AncientGolem","CorruptedTitan"})
        {currentKind=kind; BossEffect("Death_"+kind,kind,true);BossEffect("Ability_"+kind,kind,false);}
        currentKind="Shared";BossEffect("BossReinforcementPortal","GoblinKing",false);BossEffect("BossShieldImpact","AncientGolem",false);
        foreach(string kind in new[]{"GoblinKing","AlphaWolf","AncientGolem","CorruptedTitan"}){currentKind=kind;BuildBoss(kind);}
        var pool=Object.FindFirstObjectByType<CombatEffectPool>();var so=new SerializedObject(pool);var array=so.FindProperty("prewarmEffects");
        // Preserve every existing family. The global 64-instance cap is unchanged.
        foreach(var effect in deaths.Values)
        {
            bool exists=false;for(int i=0;i<array.arraySize;i++)if(array.GetArrayElementAtIndex(i).objectReferenceValue==effect)exists=true;
            if(exists)continue;int index=array.arraySize;array.arraySize++;array.GetArrayElementAtIndex(index).objectReferenceValue=effect;
        }
        so.FindProperty("prewarmPerEffect").intValue=2;
        so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pool);
        var wave=Object.FindFirstObjectByType<WaveManager>();var relay=wave.GetComponent<BossReinforcementFeedback>();if(relay==null)relay=wave.gameObject.AddComponent<BossReinforcementFeedback>();
        Ref(relay,"waveManager",wave);Ref(relay,"effects",pool);Ref(relay,"portalEffect",deaths["BossReinforcementPortal"]);
        BuildHUD();RestoreProduction();
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        foreach(var name in paletteIndices.Keys)Object.DestroyImmediate(materials[name]);
        Debug.Log("Milestone 17.3: four boss rigs, ability/death VFX and nonblocking boss HUD saved.");
    }
    static Color Hex(string code){ColorUtility.TryParseHtmlString(code,out var c);return c;}
    static void Palette()
    {
        materials.Clear();paletteIndices.Clear();
        string[] names={"Skin","SkinLight","SkinDark","Leather","LeatherLight","Boot","Fur","FurLight","FurDark","Stone","StoneLight","StoneDark","Moss","Robe","RobeLight","Hood","Gold","Ivory","Eye","Dark","Amber","Magic","RoyalSteel","RoyalLight","Burgundy","Obsidian","ObsidianEdge","Corruption","Silver","FurWhite","Rune"};
        string[] colors={"#68AC51","#94C774","#39773F","#795239","#AF8453","#3C3430","#8D9BA5","#D6DEE0","#374857","#80938B","#B1BCAD","#40595A","#53734B","#594781","#8B70B0","#342E54","#E3B765","#F1DDB5","#F9D778","#172D2B","#FFAC39","#7DDDF5","#394F67","#7F9CB0","#8A243D","#272539","#515064","#B55BFA","#B4C7D0","#F1E8D5","#FEDB85"};
        var colorTexture=new Texture2D(32,4,TextureFormat.RGBA32,false,true);
        var glowTexture=new Texture2D(32,4,TextureFormat.RGBA32,false,true);
        for(int x=0;x<32;x++)for(int y=0;y<4;y++)
        {
            var color=x<colors.Length?Hex(colors[x]):Color.white;
            colorTexture.SetPixel(x,y,color);
            glowTexture.SetPixel(x,y,x<names.Length&&(names[x]=="Amber"||names[x]=="Magic"||names[x]=="Corruption"||names[x]=="Rune")?color:Color.black);
        }
        Texture2D StoreTexture(Texture2D texture,string name)
        {
            texture.Apply();string path=Art+name+".png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            // Preserve the authored sRGB palette while sharing a single material across animated parts.
            importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        var baseMap=StoreTexture(colorTexture,"BossPalette");var glowMap=StoreTexture(glowTexture,"BossGlow");
        string sharedPath=Mats+"BossPalette.mat";sharedPalette=AssetDatabase.LoadAssetAtPath<Material>(sharedPath);
        if(sharedPalette==null){sharedPalette=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(sharedPalette,sharedPath);}
        sharedPalette.name="BossPalette";sharedPalette.SetColor("_BaseColor",Color.white);sharedPalette.SetTexture("_BaseMap",baseMap);
        sharedPalette.SetFloat("_Smoothness",.15f);sharedPalette.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        sharedPalette.SetTexture("_EmissionMap",glowMap);sharedPalette.SetColor("_EmissionColor",Color.white*1.3f);sharedPalette.EnableKeyword("_EMISSION");sharedPalette.enableInstancing=true;EditorUtility.SetDirty(sharedPalette);
        for(int i=0;i<names.Length;i++)
        {
            // Temporary authoring labels are baked into UV swatches; prefabs use only the shared palette material.
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=names[i],hideFlags=HideFlags.HideAndDontSave};
            materials[names[i]]=mat;paletteIndices[names[i]]=i;
        }
        materials["Soft"]=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/TowerPolish/Soft.mat");
        materials["Add"]=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/TowerPolish/Add.mat");
        materials["Shard"]=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/TowerPolish/Shard.mat");
    }
    static void Shapes()
    {
        meshes.Clear();
        string[] names={"Ear","Head","Torso","Limb","Boot","Rock","Robe","WolfBody","Muzzle","Tail"};
        string[] files={"Ear","GoblinHead","LeatherTorso","TaperedLimb","Boot","StonePlate","ShamanRobe","WolfBody","WolfMuzzle","WolfTail"};
        for(int i=0;i<names.Length;i++)meshes[names[i]]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Enemies/"+files[i]+".asset");
        meshes["Box"]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/BevelledBlock.asset");
        meshes["Crystal"]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/Crystal.asset");
        meshes["Ring"]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/TowerPolish/RuneRing.asset");
        meshes["Ball"]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/TowerPolish/FacetedBall.asset");
    }
    static Mesh Save(string name,Mesh mesh)
    {
        string path=Art+currentKind+"_"+name+".asset";mesh.name=name;var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(existing);return existing;
    }
    static Transform Group(string name,Transform parent,Vector3 pos=default)
    {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;t.gameObject.layer=2;return t;}
    static Transform Part(Transform parent,string name,string mesh,string material,Vector3 pos,Vector3 scale,Vector3 rotation=default)
    {
        var t=Group(name,parent,pos);t.localScale=scale;t.localRotation=Quaternion.Euler(rotation);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=meshes[mesh];t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=materials[material];return t;
    }
    static void Beam(Transform parent,string name,Vector3 start,Vector3 end,float width,string material)
    {var t=Part(parent,name,"Limb",material,start,new Vector3(width,(end-start).magnitude,width));t.rotation=parent.rotation*Quaternion.FromToRotation(Vector3.up,end-start);}
    static void Combine(Transform group,string name)
    {
        var filters=group.GetComponentsInChildren<MeshFilter>().ToArray();
        var temporary=new List<Mesh>();var combine=new List<CombineInstance>();
        foreach(var filter in filters)
        {
            var source=Object.Instantiate(filter.sharedMesh);temporary.Add(source);
            int swatch=paletteIndices[filter.GetComponent<MeshRenderer>().sharedMaterial.name];
            var uv=new Vector2[source.vertexCount];for(int n=0;n<uv.Length;n++)uv[n]=new Vector2((swatch+.5f)/32,.5f);source.uv=uv;
            combine.Add(new CombineInstance{mesh=source,transform=group.worldToLocalMatrix*filter.transform.localToWorldMatrix});
        }
        var mesh=new Mesh();mesh.CombineMeshes(combine.ToArray(),true,true);
        var child=Group("Palette Geometry",group);child.gameObject.AddComponent<MeshFilter>().sharedMesh=Save(name+"_Palette",mesh);
        child.gameObject.AddComponent<MeshRenderer>().sharedMaterial=sharedPalette;
        foreach(var source in temporary)Object.DestroyImmediate(source);
        foreach(var filter in filters)Object.DestroyImmediate(filter.gameObject);
    }
    sealed class Rig
    {public Transform body,tail,staff,crown,cape,head;public readonly List<Transform> legs=new List<Transform>();public readonly List<Transform> knees=new List<Transform>();public readonly List<Transform> arms=new List<Transform>();}
    static void BuildBoss(string kind)
    {
        string path="Assets/_Project/Prefabs/Enemies/Boss_"+kind+".prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var visual=root.transform.Find("Visual");
            var oldModel=visual.Find("Model");if(oldModel!=null)Object.DestroyImmediate(oldModel.gameObject);
            var oldEffects=visual.Find("BossEffects");if(oldEffects!=null)Object.DestroyImmediate(oldEffects.gameObject);
            visual.localScale=Vector3.one;
            var model=Group("Model",visual);Rig rig=kind=="GoblinKing"?Goblin(model):kind=="AlphaWolf"?Wolf(model):Golem(model);
            float scale=kind=="GoblinKing"?1.55f:kind=="AlphaWolf"?1.6f:kind=="AncientGolem"?1.35f:1.65f;
            model.localScale=Vector3.one*scale;
            var animator=root.GetComponent<EnemyVisualAnimator>();
            Ref(animator,"body",rig.body);Refs(animator,"legs",rig.legs);Refs(animator,"knees",rig.knees);Refs(animator,"arms",rig.arms);Ref(animator,"tail",rig.tail);Ref(animator,"staff",null);
            var so=new SerializedObject(animator);so.FindProperty("gait").enumValueIndex=kind=="AlphaWolf"?1:kind=="GoblinKing"?0:2;
            so.FindProperty("strideLength").floatValue=kind=="AlphaWolf"?4.3f:kind=="GoblinKing"?2.5f:3.2f;
            so.FindProperty("legSwing").floatValue=kind=="AlphaWolf"?35:kind=="GoblinKing"?29:14;
            so.FindProperty("armSwing").floatValue=kind=="GoblinKing"?23:12;so.FindProperty("bodyBob").floatValue=kind=="AlphaWolf"?.045f:.035f;so.ApplyModifiedPropertiesWithoutUndo();
            var secondary=root.GetComponent<BossVisualAnimator>();if(secondary==null)secondary=root.AddComponent<BossVisualAnimator>();
            Ref(secondary,"crown",rig.crown);Ref(secondary,"cape",rig.cape);Ref(secondary,"head",rig.head);Ref(secondary,"commandArm",kind=="GoblinKing"?rig.arms[1]:null);
            var point=root.transform.Find("VisualImpactPoint");point.localPosition=new Vector3(0,(kind=="AlphaWolf"?.8f:kind=="GoblinKing"?1.12f:1.55f)*scale,kind=="AlphaWolf"?.2f:0);
            var feedback=root.GetComponent<EnemyVisualFeedback>();Ref(feedback,"visualRoot",model);Ref(feedback,"impactPoint",point);Ref(feedback,"deathEffect",deaths["Death_"+kind]);
            var vfx=root.GetComponent<BossVisualFeedback>();if(vfx==null)vfx=root.AddComponent<BossVisualFeedback>();
            Ref(vfx,"abilityEffect",deaths["Ability_"+kind]);Ref(vfx,"shieldImpact",deaths.ContainsKey("BossShieldImpact")?deaths["BossShieldImpact"]:null);
            var fx=Group("BossEffects",visual);bool wolf=kind=="AlphaWolf",titan=kind=="CorruptedTitan";
            var color=Hex(titan?"#B16AF5":wolf?"#C5E7FA":"#FFCF68");
            var aura=Particles(fx,"Ability Aura","Add",color,0,.4f,wolf?.7f:.12f,wolf?.11f:.055f);
            aura.transform.localPosition=new Vector3(0,wolf?.2f:titan?2.4f:.2f,0);var main=aura.main;main.loop=true;main.maxParticles=24;main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var emission=aura.emission;emission.rateOverTime=wolf?15:titan?4:7;var shape=aura.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=wolf?.7f:titan?1.1f:1.1f;
            Ref(vfx,"persistentEffect",aura);
            var trails=new List<TrailRenderer>();
            if(wolf)for(int side=-1;side<=1;side+=2)
            {
                var t=Group("Burst Wind Trail",fx,new Vector3(side*.42f,.85f,-.6f));var trail=t.gameObject.AddComponent<TrailRenderer>();trails.Add(trail);
                trail.sharedMaterial=materials["Add"];trail.time=.16f;trail.startWidth=.1f;trail.endWidth=0;trail.startColor=new Color(.55f,.8f,1,.35f);trail.endColor=new Color(.55f,.8f,1,0);trail.emitting=false;trail.enabled=false;trail.minVertexDistance=.12f;trail.shadowCastingMode=ShadowCastingMode.Off;trail.receiveShadows=false;
            }
            var vo=new SerializedObject(vfx);var ta=vo.FindProperty("burstTrails");ta.arraySize=trails.Count;for(int i=0;i<trails.Count;i++)ta.GetArrayElementAtIndex(i).objectReferenceValue=trails[i];
            vo.FindProperty("coreColor").colorValue=color;vo.ApplyModifiedPropertiesWithoutUndo();Ref(vfx,"coreRenderer",rig.body.Find("Palette Geometry").GetComponent<Renderer>());
            var capsule=root.GetComponent<CapsuleCollider>();capsule.enabled=true;capsule.isTrigger=true;capsule.direction=wolf?2:1;
            capsule.radius=wolf?.61f:kind=="GoblinKing"?.57f:titan?.95f:.82f;
            capsule.height=wolf?3.35f:kind=="GoblinKing"?3.15f:titan?4.6f:3.7f;capsule.center=new Vector3(0,wolf?1.04f:capsule.height*.5f,wolf?.08f:0);
            root.layer=LayerMask.NameToLayer("Enemy");root.transform.localScale=Vector3.one;
            var slow=root.transform.Find("SlowIndicator");slow.localPosition=new Vector3(0,.06f,0);slow.localScale=Vector3.one*(wolf?1.1f:titan?1.55f:kind=="GoblinKing"?1:1.3f);
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    static Rig Humanoid(Transform model,bool heavy=false)
    {
        var r=new Rig();r.body=Group("Body",model,new Vector3(0,heavy?.9f:.62f,0));return r;
    }
    static void Leg(Rig r,Transform model,string kind,int side,float hipY,float spacing,string upper,string boot,float width)
    {
        var leg=Group(side<0?"Left Leg":"Right Leg",model,new Vector3(side*spacing,hipY,0));r.legs.Add(leg);
        Part(leg,"Shin","Limb",upper,new Vector3(0,-hipY+.13f,0),new Vector3(width,hipY-.1f,width));
        Part(leg,"Boot","Boot",boot,new Vector3(0,-hipY,.03f),new Vector3(width*1.35f,.23f,width*1.65f));Combine(leg,kind+"_Leg"+side);
    }
    static Rig Goblin(Transform model)
    {
        var r=Humanoid(model);var body=r.body;
        Part(body,"Leather Tunic","Torso","RoyalSteel",Vector3.zero,new Vector3(.67f,.64f,.7f));
        Part(body,"Chest Panel","Torso","RoyalLight",new Vector3(0,.13f,.1f),new Vector3(.48f,.39f,.55f));
        Part(body,"Belt","Box","Boot",new Vector3(0,.07f,.02f),new Vector3(.65f,.1f,.49f));
        Part(body,"Buckle","Box","Gold",new Vector3(0,.08f,.283f),new Vector3(.14f,.09f,.045f));
        Part(body,"Neck","Limb","Skin",new Vector3(0,.59f,0),new Vector3(.26f,.16f,.27f));
        Part(body,"Head","Head","Skin",new Vector3(0,.72f,0),new Vector3(.85f,.61f,.82f));
        for(int side=-1;side<=1;side+=2)
        {
            Part(body,"Ear","Ear","Skin",new Vector3(side*.34f,1.05f,0),new Vector3(.28f,.48f,.35f),new Vector3(0,0,-side*62));
            Part(body,"Ear Fold","Ear","SkinLight",new Vector3(side*.37f,1.06f,.035f),new Vector3(.12f,.28f,.13f),new Vector3(0,0,-side*62));
            Part(body,"Eye","Ball","Eye",new Vector3(side*.18f,1.06f,.302f),new Vector3(.12f,.085f,.045f));
            Part(body,"Pupil","Ball","Dark",new Vector3(side*.17f,1.055f,.343f),new Vector3(.033f,.057f,.015f));
            Part(body,"Brow","Box","SkinDark",new Vector3(side*.175f,1.14f,.32f),new Vector3(.25f,.06f,.09f),new Vector3(0,0,side*17));
            Part(body,"Fang","Crystal","Ivory",new Vector3(side*.105f,.84f,.36f),new Vector3(.045f,.12f,.043f));
            var arm=Group(side<0?"Left Arm":"Club Arm",body,new Vector3(side*.38f,.51f,0));r.arms.Add(arm);
            Part(arm,"Arm","Limb","Skin",new Vector3(0,-.43f,0),new Vector3(.24f,.43f,.23f));
            Part(arm,"Royal Pauldron","Rock","Gold",new Vector3(0,-.08f,-.02f),new Vector3(.3f,.2f,.32f));
            Part(arm,"Hand","Head","SkinLight",new Vector3(0,-.48f,.02f),new Vector3(.22f,.2f,.24f));
            if(side==1)
            {
                Part(arm,"Club Grip","Limb","LeatherLight",new Vector3(0,-.51f,.05f),new Vector3(.12f,.53f,.12f),new Vector3(22,0,0));
                Part(arm,"Royal Axe Blade","Ear","Silver",new Vector3(.05f,.12f,.25f),new Vector3(.85f,.6f,.18f),new Vector3(22,0,0));
                Part(arm,"Axe Blade Face","Rock","RoyalLight",new Vector3(.18f,.15f,.25f),new Vector3(.68f,.42f,.13f),new Vector3(22,0,-12));
                Part(arm,"Iron Band","Box","Gold",new Vector3(0,.05f,.3f),new Vector3(.31f,.1f,.28f),new Vector3(22,0,0));
            }
            Combine(arm,"Goblin_Arm"+side);
            Leg(r,model,"Goblin",side,.62f,.18f,"SkinDark","Boot",.24f);
        }
        Part(body,"Nose","Head","SkinLight",new Vector3(0,.93f,.32f),new Vector3(.15f,.2f,.4f),new Vector3(-20,0,0));
        Part(body,"Mouth","Box","Dark",new Vector3(0,.86f,.35f),new Vector3(.24f,.04f,.035f));
        // Combine only stationary body parts; animated arm subtrees must retain their pivots.
        r.crown=Group("Royal Crown",body,new Vector3(0,1.32f,-.02f));
        Part(r.crown,"Gold Circlet","Ring","Gold",Vector3.zero,new Vector3(.36f,.12f,.32f));
        for(int i=0;i<5;i++)
        {float a=i*Mathf.PI*2/5;Part(r.crown,"Crown Point","Crystal","Gold",new Vector3(Mathf.Sin(a)*.27f,0,Mathf.Cos(a)*.24f),new Vector3(.08f,.32f,.08f));}
        Part(r.crown,"Ruby","Crystal","Burgundy",new Vector3(0,.08f,.31f),new Vector3(.07f,.14f,.045f));Combine(r.crown,"Crown");
        r.cape=Group("Royal Cape",body,new Vector3(0,.61f,-.28f));
        Part(r.cape,"Burgundy Cape","Robe","Burgundy",new Vector3(0,-1.02f,-.13f),new Vector3(.9f,1.05f,.24f),new Vector3(-8,0,0));
        for(int side=-1;side<=1;side+=2)Beam(r.cape,"Cape Gold Piping",new Vector3(side*.22f,0,0),new Vector3(side*.43f,-.96f,-.27f),.045f,"Gold");Combine(r.cape,"Cape");
        Part(body,"Royal Chest Emblem","Crystal","Gold",new Vector3(0,.34f,.35f),new Vector3(.12f,.23f,.04f));
        CombineBody(body,"Goblin_Body",r.arms.Concat(new[]{r.crown,r.cape}));return r;
    }
    static void CombineBody(Transform body,string name,IEnumerable<Transform> preserve)
    {
        var held=preserve.Where(t=>t!=null).ToArray();var parent=body.parent;
        foreach(var t in held)t.SetParent(parent,true);Combine(body,name);foreach(var t in held)t.SetParent(body,true);
    }
    static Rig Wolf(Transform model)
    {
        var r=new Rig();r.body=Group("Body",model,new Vector3(0,.78f,0));
        Part(r.body,"Lean Torso","WolfBody","Fur",Vector3.zero,Vector3.one);
        Part(r.body,"Shoulder Ruff","Rock","FurLight",new Vector3(0,-.11f,.38f),new Vector3(.68f,.61f,.63f),new Vector3(-12,0,0));
        r.head=Group("Alpha Head",r.body,Vector3.zero);
        Part(r.head,"Skull","Head","FurDark",new Vector3(0,.14f,.66f),new Vector3(.53f,.42f,.63f),new Vector3(8,0,0));
        Part(r.head,"Muzzle","Muzzle","FurLight",new Vector3(0,.26f,.81f),new Vector3(.32f,.3f,.5f));
        Part(r.head,"Nose","Ball","Dark",new Vector3(0,.27f,1.29f),new Vector3(.105f,.075f,.055f));
        for(int side=-1;side<=1;side+=2)
        {
            Part(r.head,"Pointed Ear","Ear","FurDark",new Vector3(side*.18f,.47f,.66f),new Vector3(.25f,.31f,.4f),new Vector3(-10,0,-side*9));
            Part(r.head,"Ear Interior","Ear","FurLight",new Vector3(side*.18f,.49f,.69f),new Vector3(.12f,.19f,.13f),new Vector3(-10,0,-side*9));
            Part(r.head,"Eye","Ball","Magic",new Vector3(side*.175f,.405f,.905f),new Vector3(.055f,.038f,.019f));
            Part(r.head,"Alpha Brow","Box","FurDark",new Vector3(side*.17f,.47f,.94f),new Vector3(.18f,.05f,.06f),new Vector3(0,0,side*19));
            Part(r.head,"Eye Pupil","Ball","Dark",new Vector3(side*.175f,.405f,.926f),new Vector3(.018f,.028f,.008f));
            Part(r.head,"Cheek Fur","Ear","FurDark",new Vector3(side*.21f,.22f,.75f),new Vector3(.15f,.24f,.2f),new Vector3(0,0,-side*90));
            Part(r.head,"Alpha Fang","Crystal","Ivory",new Vector3(side*.115f,.16f,1.16f),new Vector3(.055f,.2f,.055f),new Vector3(180,0,0));
            Part(r.body,"Silver Mane","Ear","FurWhite",new Vector3(side*.3f,.28f,.35f),new Vector3(.24f,.6f,.38f),new Vector3(-25,0,-side*50));
            Part(r.body,"Mane Ridge","Ear","Silver",new Vector3(side*.18f,.35f,.1f),new Vector3(.22f,.44f,.3f),new Vector3(-50,0,-side*25));
            for(int end=0;end<2;end++)
            {
                var leg=Group((end==0?"Front":"Hind")+(side<0?" Left Leg":" Right Leg"),model,new Vector3(side*.27f,.69f,end==0?.45f:-.56f));
                // Serialize front pair first so the gallop phase offsets are coherent.
                int index=end*2+(side<0?0:1);while(r.legs.Count<=index)r.legs.Add(null);r.legs[index]=leg;
                Part(leg,"Thigh","Limb","Fur",new Vector3(0,-.34f,-.04f),new Vector3(.25f,.35f,.29f),new Vector3(end==0?8:-18,0,0));
                var knee=Group("Hock",leg,new Vector3(0,-.32f,end==0?-.03f:.04f));while(r.knees.Count<=index)r.knees.Add(null);r.knees[index]=knee;
                Part(knee,"Shin","Limb","FurDark",new Vector3(0,-.25f,0),new Vector3(.14f,.27f,.15f));
                Part(knee,"Paw","Boot","FurDark",new Vector3(0,-.37f,.055f),new Vector3(.21f,.13f,.31f));
                for(int claw=0;claw<3;claw++)Part(knee,"Claw","Crystal","Ivory",new Vector3((claw-1)*.065f,-.34f,.23f),new Vector3(.035f,.14f,.035f),new Vector3(90,0,0));
                var hold=knee.parent;knee.SetParent(model,true);Combine(leg,"Wolf_UpperLeg"+index);knee.SetParent(hold,true);Combine(knee,"Wolf_LowerLeg"+index);
            }
        }
        r.tail=Group("Tail",r.body,new Vector3(0,.05f,-.75f));
        Part(r.tail,"Bushy Tail","Tail","Fur",Vector3.zero,new Vector3(.8f,.8f,.9f),new Vector3(15,180,0));
        Part(r.tail,"Dark Tail Tip","Tail","FurDark",new Vector3(0,-.04f,-.6f),new Vector3(.52f,.52f,.4f),new Vector3(15,180,0));
        Combine(r.tail,"Wolf_Tail");Combine(r.head,"AlphaHead");CombineBody(r.body,"Wolf_Body",new[]{r.tail,r.head});return r;
    }
    static Rig Golem(Transform model)
    {
        bool titan=currentKind=="CorruptedTitan";
        string stone=titan?"ObsidianEdge":"Stone", dark=titan?"Obsidian":"StoneDark", light=titan?"RoyalSteel":"StoneLight", magic=titan?"Corruption":"Amber";
        var r=Humanoid(model,true);var body=r.body;
        Part(body,"Basalt Torso","Rock",dark,new Vector3(0,.02f,0),new Vector3(1.35f,1.22f,.95f));
        for(int side=-1;side<=1;side+=2)
        {
            Part(body,"Chest Plate","Rock",stone,new Vector3(side*.35f,.35f,.32f),new Vector3(.68f,.76f,.46f),new Vector3(0,0,side*-12));
            Part(body,"Brow","Rock",light,new Vector3(side*.18f,1.61f,.28f),new Vector3(.4f,.14f,.17f),new Vector3(0,0,side*9));
            Part(body,"Eye","Ball",magic,new Vector3(side*.17f,1.53f,.34f),new Vector3(.08f,.055f,.035f));
            var arm=Group(side<0?"Left Heavy Arm":"Right Heavy Arm",body,new Vector3(side*.91f,.93f,0));r.arms.Add(arm);
            Part(arm,"Shoulder Boulder","Rock",light,new Vector3(0,-.2f,0),new Vector3(.66f,.53f,.77f));
            Part(arm,"Upper Arm","Rock",dark,new Vector3(0,-.66f,0),new Vector3(.43f,.57f,.51f));
            Part(arm,"Forearm Plate","Rock",stone,new Vector3(0,-1.12f,.08f),new Vector3(.58f,.62f,.65f));
            Part(arm,"Knuckles","Rock",light,new Vector3(0,-1.17f,.28f),new Vector3(.57f,.25f,.36f));
            Part(arm,"Moss","Rock",titan?"Corruption":"Moss",new Vector3(-side*.08f,.21f,-.06f),new Vector3(.42f,.08f,.46f));Combine(arm,"Golem_Arm"+side);
            var leg=Group(side<0?"Left Stone Leg":"Right Stone Leg",model,new Vector3(side*.37f,.9f,0));r.legs.Add(leg);
            Part(leg,"Leg Joint","Rock",dark,new Vector3(0,-.68f,0),new Vector3(.48f,.7f,.53f));
            Part(leg,"Shin Plate","Rock",stone,new Vector3(0,-.58f,.13f),new Vector3(.52f,.5f,.42f));
            Part(leg,"Massive Foot","Boot",light,new Vector3(0,-.9f,.05f),new Vector3(.64f,.3f,.84f));Combine(leg,"Golem_Leg"+side);
        }
        Part(body,"Head","Rock",stone,new Vector3(0,1.16f,0),new Vector3(.74f,.7f,.72f));
        Part(body,"Jaw","Rock",light,new Vector3(0,1.16f,.18f),new Vector3(.56f,.25f,.4f));
        Part(body,"Core Socket","Ring",dark,new Vector3(0,.67f,.51f),new Vector3(.28f,.35f,.28f),new Vector3(90,0,0));
        Part(body,"Amber Heart","Crystal",magic,new Vector3(0,.4f,.53f),new Vector3(.19f,.55f,.13f));
        Part(body,"Core Highlight","Crystal","Gold",new Vector3(-.05f,.53f,.61f),new Vector3(.055f,.21f,.035f));
        for(int side=-1;side<=1;side+=2)
        {
            Part(body,"Ancient Shoulder Plate","Rock",stone,new Vector3(side*.82f,1.25f,-.04f),new Vector3(.9f,.42f,.83f),new Vector3(0,0,-side*18));
            if(titan)
            {
                Part(body,"Obsidian Horn","Crystal",dark,new Vector3(side*.42f,1.63f,-.08f),new Vector3(.21f,.86f,.23f),new Vector3(-12,0,-side*26));
                Part(body,"Shoulder Corruption Spire","Crystal",magic,new Vector3(side*1.02f,1.26f,.12f),new Vector3(.27f,.85f,.3f),new Vector3(10,0,-side*35));
                Beam(body,"Emissive Fracture",new Vector3(side*.22f,.2f,.49f),new Vector3(side*.53f,.7f,.46f),.055f,magic);
            }
            else
            {
                Part(body,"Moss Mantle","Rock","Moss",new Vector3(side*.84f,1.63f,-.06f),new Vector3(.5f,.07f,.5f));
                Beam(body,"Carved Rune Shadow",new Vector3(side*.38f,.46f,.56f),new Vector3(side*.38f,.86f,.56f),.075f,dark);
                Beam(body,"Rune Inlay",new Vector3(side*.38f,.49f,.6f),new Vector3(side*.38f,.82f,.6f),.025f,"Rune");
                Beam(body,"Rune Cross",new Vector3(side*.25f,.66f,.58f),new Vector3(side*.5f,.66f,.58f),.035f,"Rune");
            }
        }
        CombineBody(body,"Golem_Body",r.arms);return r;
    }
    static ParticleSystem Particles(Transform parent,string name,string mat,Color color,int count,float life,float speed,float size)
    {
        var go=Group(name,parent).gameObject;var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.playOnAwake=false;main.loop=false;main.duration=1;main.startColor=color;main.startLifetime=life;main.startSpeed=speed;main.startSize=size;main.maxParticles=Mathf.Max(8,count+4);main.useUnscaledTime=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=ps.emission;emission.rateOverTime=0;if(count>0)emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.13f;
        var fade=new Gradient();fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.7f,.3f),new GradientAlphaKey(0,1)});
        var colors=ps.colorOverLifetime;colors.enabled=true;colors.color=fade;
        var sizes=ps.sizeOverLifetime;sizes.enabled=true;sizes.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.7f,1,1.3f));
        var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=materials[mat];renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return ps;
    }
    static void BossEffect(string name,string kind,bool death)
    {
        var go=new GameObject(name);go.AddComponent<PooledCombatEffect>();
        var color=Hex(kind=="CorruptedTitan"?"#B475F4":kind=="AlphaWolf"?"#D6EDFF":kind=="GoblinKing"?"#C2E87E":"#FFD07A");
        var pulse=Particles(go.transform,"Magic Pulse","Add",color,death?16:12,.55f,death?2.4f:1.8f,death?.12f:.09f);
        var shape=pulse.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=death?.45f:.65f; pulse.transform.localRotation=Quaternion.Euler(90,0,0);
        var dust=Particles(go.transform,"Soft Dust","Soft",new Color(color.r,color.g,color.b,.25f),death?10:5,.7f,.8f,death?.5f:.28f);
        if(death)
        {
            var chips=Particles(go.transform,"Stone and Armour Fragments","Shard",kind=="CorruptedTitan"?Hex("#5B456E"):kind=="AlphaWolf"?Hex("#B5C1C3"):Hex("#A8A189"),14,.85f,2.3f,.17f);
            var renderer=chips.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=meshes["Rock"];var main=chips.main;main.gravityModifier=1;
        }
        foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
        var prefab=PrefabUtility.SaveAsPrefabAsset(go,Fx+name+".prefab");deaths[name]=prefab.GetComponent<PooledCombatEffect>();Object.DestroyImmediate(go);
    }
    static void RestoreProduction()
    {
        var wave=Object.FindFirstObjectByType<WaveManager>();
        Ref(wave,"waveData",AssetDatabase.LoadAssetAtPath<ExpeditionWaveData>("Assets/_Project/ScriptableObjects/Waves/WD_StandardExpedition.asset"));
        Ref(wave,"enemyRoster",AssetDatabase.LoadAssetAtPath<EnemyRoster>("Assets/_Project/ScriptableObjects/Enemies/ER_Standard.asset"));
        Ref(wave,"bossRoster",AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset"));
        var gold=new SerializedObject(Object.FindFirstObjectByType<GoldManager>());gold.FindProperty("startingGold").intValue=350;gold.ApplyModifiedPropertiesWithoutUndo();
        var so=new SerializedObject(wave);so.FindProperty("buildPhaseDuration").floatValue=20;so.ApplyModifiedPropertiesWithoutUndo();
        so=new SerializedObject(Object.FindFirstObjectByType<EnemySpawner>());so.FindProperty("logSpawnStats").boolValue=false;so.ApplyModifiedPropertiesWithoutUndo();
    }
    static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform));go.layer=5;var rect=go.GetComponent<RectTransform>();rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=pos;rect.sizeDelta=size;return rect;
    }
    static UnityEngine.UI.Image Image(RectTransform rect,Color color)
    {var image=rect.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=color;image.raycastTarget=false;return image;}
    static TMPro.TextMeshProUGUI Text(string name,Transform parent,Vector2 pos,Vector2 size,float fontSize,Color color)
    {
        var rect=Rect(name,parent,pos,size);var text=rect.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
        text.font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Project/UI/TextMeshPro/Fonts & Materials/LiberationSans SDF.asset");
        if(text.font==null)text.font=Object.FindFirstObjectByType<WaveHUD>().GetComponentsInChildren<TMPro.TMP_Text>(true)[0].font;
        text.fontSize=fontSize;text.color=color;text.alignment=TMPro.TextAlignmentOptions.Center;text.raycastTarget=false;text.text="";return text;
    }
    static Sprite BarSprite()
    {
        string path=Art+"BossBar.png";var texture=new Texture2D(4,4,TextureFormat.RGBA32,false);
        texture.SetPixels(Enumerable.Repeat(Color.white,16).ToArray());texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    static void BuildHUD()
    {
        var canvas=Object.FindFirstObjectByType<WaveHUD>().GetComponentInParent<Canvas>();
        var hud=canvas.transform.Find("BossPresentation");if(hud!=null)Object.DestroyImmediate(hud.gameObject);
        var root=Rect("BossPresentation",canvas.transform,Vector2.zero,Vector2.zero);
        var panel=Rect("BossHealthPanel",root,new Vector2(0,-148),new Vector2(430,78));Image(panel,new Color(.055f,.09f,.085f,.94f));
        Image(Rect("Gold Trim",panel,new Vector2(0,0),new Vector2(430,2)),new Color(.78f,.62f,.34f));
        var name=Text("BossName",panel,new Vector2(0,-7),new Vector2(410,25),20,new Color(1,.85f,.59f));name.fontStyle=TMPro.FontStyles.Bold;
        var track=Rect("Health Track",panel,new Vector2(0,-36),new Vector2(398,24));Image(track,new Color(.08f,.055f,.075f,1));
        var fillRect=Rect("Health Fill",track,new Vector2(0,-2),new Vector2(394,20));var fill=Image(fillRect,new Color(.84f,.36f,.22f));
        fill.sprite=BarSprite();fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;
        var markers=Rect("TitanThresholds",track,Vector2.zero,new Vector2(398,24));
        foreach(float fraction in new[]{.25f,.5f,.75f})Image(Rect("Threshold "+fraction,markers,new Vector2((fraction-.5f)*394,-2),new Vector2(2,20)),new Color(.96f,.82f,1,.65f));
        var hp=Text("HealthText",track,new Vector2(0,-2),new Vector2(390,21),15,Color.white);
        var announce=Text("EntranceAnnouncement",root,new Vector2(0,-237),new Vector2(500,32),21,new Color(1,.87f,.59f));announce.fontStyle=TMPro.FontStyles.Bold;
        var controller=root.gameObject.AddComponent<BossHUD>();Ref(controller,"spawner",Object.FindFirstObjectByType<EnemySpawner>());Ref(controller,"gameManager",Object.FindFirstObjectByType<GameManager>());
        Ref(controller,"panel",panel.gameObject);Ref(controller,"bossName",name);Ref(controller,"healthText",hp);Ref(controller,"announcement",announce);Ref(controller,"fill",fill);Ref(controller,"thresholdMarkers",markers.gameObject);
        panel.gameObject.SetActive(false);announce.gameObject.SetActive(false);
    }
    static void Ref(Object obj,string field,Object value){var so=new SerializedObject(obj);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void Refs(Object obj,string field,IEnumerable<Transform> values)
    {var so=new SerializedObject(obj);var array=so.FindProperty(field);var list=values.ToArray();array.arraySize=list.Length;for(int i=0;i<list.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=list[i];so.ApplyModifiedPropertiesWithoutUndo();}
}
