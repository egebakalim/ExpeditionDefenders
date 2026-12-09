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

public static class EnemyVisualBuilder
{
    const string Art="Assets/_Project/Art/Enemies/";
    const string Mats="Assets/_Project/Materials/Enemies/";
    const string Fx="Assets/_Project/Prefabs/VFX/";
    static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    static readonly Dictionary<string,int> paletteIndices=new Dictionary<string,int>();
    static Material sharedPalette;
    static readonly Dictionary<string,PooledCombatEffect> deaths=new Dictionary<string,PooledCombatEffect>();
    [MenuItem("Tools/ExpeditionDefenders/Milestone 16.3/Build Enemy Visuals")]
    public static void Build()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode||scene.isDirty||scene.path!="Assets/_Project/Scenes/GameScene.unity")
            throw new InvalidOperationException("Open and save GameScene in Edit Mode before generating enemy visuals.");
        Directory.CreateDirectory(Art);Directory.CreateDirectory(Mats);AssetDatabase.Refresh();
        Palette();Shapes();
        foreach(string kind in new[]{"Goblin","Wolf","Golem","Shaman"})
        { DeathEffect(kind); BuildEnemy(kind); }
        var pool=Object.FindFirstObjectByType<CombatEffectPool>();
        var so=new SerializedObject(pool);var array=so.FindProperty("prewarmEffects");
        foreach(var effect in deaths.Values)
        {
            bool exists=false;for(int i=0;i<array.arraySize;i++)if(array.GetArrayElementAtIndex(i).objectReferenceValue==effect)exists=true;
            if(exists)continue;int index=array.arraySize;array.arraySize++;array.GetArrayElementAtIndex(index).objectReferenceValue=effect;
        }
        so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pool);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        foreach(var name in paletteIndices.Keys)Object.DestroyImmediate(materials[name]);
        Debug.Log("Milestone 16.3: four enemy models, locomotion rigs, hit feedback and pooled death effects saved.");
    }
    static Color Hex(string code){ColorUtility.TryParseHtmlString(code,out var c);return c;}
    static void Palette()
    {
        materials.Clear();paletteIndices.Clear();
        string[] names={"Skin","SkinLight","SkinDark","Leather","LeatherLight","Boot","Fur","FurLight","FurDark","Stone","StoneLight","StoneDark","Moss","Robe","RobeLight","Hood","Gold","Ivory","Eye","Dark","Amber","Magic"};
        string[] colors={"#68AC51","#94C774","#39773F","#795239","#AF8453","#3C3430","#69594B","#AD9472","#383C40","#80938B","#B1BCAD","#40595A","#53734B","#594781","#8B70B0","#342E54","#E3B765","#F1DDB5","#F9D778","#172D2B","#FFAC39","#7DDDF5"};
        var colorTexture=new Texture2D(32,4,TextureFormat.RGBA32,false,true);
        var glowTexture=new Texture2D(32,4,TextureFormat.RGBA32,false,true);
        for(int x=0;x<32;x++)for(int y=0;y<4;y++)
        {
            var color=x<colors.Length?Hex(colors[x]):Color.white;
            colorTexture.SetPixel(x,y,color);
            glowTexture.SetPixel(x,y,x<names.Length&&(names[x]=="Amber"||names[x]=="Magic")?color:Color.black);
        }
        Texture2D StoreTexture(Texture2D texture,string name)
        {
            texture.Apply();string path=Art+name+".png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            // Preserve the authored sRGB palette while sharing a single material across animated parts.
            importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        var baseMap=StoreTexture(colorTexture,"EnemyPalette");var glowMap=StoreTexture(glowTexture,"EnemyGlow");
        string sharedPath=Mats+"EnemyPalette.mat";sharedPalette=AssetDatabase.LoadAssetAtPath<Material>(sharedPath);
        if(sharedPalette==null){sharedPalette=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(sharedPalette,sharedPath);}
        sharedPalette.name="EnemyPalette";sharedPalette.SetColor("_BaseColor",Color.white);sharedPalette.SetTexture("_BaseMap",baseMap);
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
    sealed class Geometry
    {
        readonly List<Vector3> vertices=new List<Vector3>();readonly List<int> triangles=new List<int>();
        public void Tri(Vector3 a,Vector3 b,Vector3 c){int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);}
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){Tri(a,b,c);Tri(a,c,d);}
        public Mesh Mesh(){var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;}
    }
    // Authored cross-sections give heads, muscles, paws and stone plates distinct tapered silhouettes.
    static Mesh Loft(float[] y,float[] width,float[] depth,float[] forward=null,int sides=8,bool horizontal=false,float irregular=0)
    {
        var g=new Geometry();var rings=new Vector3[y.Length][];
        for(int r=0;r<y.Length;r++)
        {
            rings[r]=new Vector3[sides];
            for(int i=0;i<sides;i++)
            {
                float a=(i+.5f)*Mathf.PI*2/sides;float uneven=1+Mathf.Sin(i*2.7f+r*.9f)*irregular;
                Vector3 p=new Vector3(Mathf.Sin(a)*width[r]*uneven,y[r],Mathf.Cos(a)*depth[r]*uneven+(forward==null?0:forward[r]));
                rings[r][i]=horizontal?new Vector3(p.x,p.z,p.y):p;
            }
        }
        for(int r=0;r<y.Length-1;r++)for(int i=0;i<sides;i++)
        {
            int n=(i+1)%sides;
            if(horizontal)g.Quad(rings[r][n],rings[r][i],rings[r+1][i],rings[r+1][n]);
            else g.Quad(rings[r][i],rings[r][n],rings[r+1][n],rings[r+1][i]);
        }
        for(int i=1;i<sides-1;i++)
        {
            if(horizontal){g.Tri(rings[0][0],rings[0][i],rings[0][i+1]);g.Tri(rings[y.Length-1][0],rings[y.Length-1][i+1],rings[y.Length-1][i]);}
            else{g.Tri(rings[0][0],rings[0][i+1],rings[0][i]);g.Tri(rings[y.Length-1][0],rings[y.Length-1][i],rings[y.Length-1][i+1]);}
        }
        return g.Mesh();
    }
    static Mesh Ear()
    {
        var g=new Geometry();var a=new Vector3(-.5f,0,0);var b=new Vector3(.5f,0,0);var tip=new Vector3(.12f,1,-.09f);var back=new Vector3(0,.12f,-.32f);var fold=new Vector3(0,.35f,.13f);
        g.Tri(a,b,fold);g.Tri(b,tip,fold);g.Tri(tip,a,fold);g.Tri(b,a,back);g.Tri(a,tip,back);g.Tri(tip,b,back);return g.Mesh();
    }
    static void Shapes()
    {
        meshes.Clear();
        meshes["Box"]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/BevelledBlock.asset");
        meshes["Crystal"]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/Crystal.asset");
        meshes["Ring"]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/TowerPolish/RuneRing.asset");
        meshes["Ball"]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/TowerPolish/FacetedBall.asset");
        meshes["Ear"]=Save("Ear",Ear());
        meshes["Head"]=Save("GoblinHead",Loft(new[]{0f,.18f,.5f,.83f,1f},new[]{.27f,.45f,.52f,.5f,.32f},new[]{.27f,.39f,.4f,.35f,.21f},new[]{.06f,.06f,0f,-.04f,-.05f}));
        meshes["Torso"]=Save("LeatherTorso",Loft(new[]{0f,.16f,.65f,.86f,1f},new[]{.35f,.39f,.5f,.48f,.27f},new[]{.28f,.32f,.32f,.26f,.2f}));
        meshes["Limb"]=Save("TaperedLimb",Loft(new[]{0f,.15f,.55f,1f},new[]{.24f,.31f,.4f,.46f},new[]{.25f,.28f,.35f,.4f}));
        meshes["Boot"]=Save("Boot",Loft(new[]{0f,.12f,.43f,1f},new[]{.46f,.5f,.4f,.3f},new[]{.5f,.55f,.38f,.28f},new[]{.14f,.14f,.04f,0f}));
        meshes["Rock"]=Save("StonePlate",Loft(new[]{0f,.16f,.65f,.85f,1f},new[]{.32f,.5f,.48f,.43f,.3f},new[]{.3f,.5f,.45f,.39f,.27f},null,7,false,.13f));
        meshes["Robe"]=Save("ShamanRobe",Loft(new[]{0f,.12f,.58f,.87f,1f},new[]{.5f,.49f,.33f,.39f,.28f},new[]{.4f,.39f,.3f,.29f,.2f},null,10));
        meshes["WolfBody"]=Save("WolfBody",Loft(new[]{-.85f,-.6f,0f,.48f,.7f},new[]{.13f,.28f,.32f,.35f,.22f},new[]{.16f,.27f,.28f,.34f,.22f},new[]{0f,0f,.02f,.06f,.1f},10,true));
        meshes["Muzzle"]=Save("WolfMuzzle",Loft(new[]{0f,.25f,.75f,1f},new[]{.5f,.44f,.32f,.24f},new[]{.37f,.31f,.23f,.2f},null,6,true));
        meshes["Tail"]=Save("WolfTail",Loft(new[]{0f,.2f,.55f,1f},new[]{.18f,.27f,.2f,.02f},new[]{.16f,.25f,.2f,.02f},new[]{0f,0f,.05f,.16f},7,true));
    }
    static Mesh Save(string name,Mesh mesh)
    {
        string path=Art+name+".asset";mesh.name=name;var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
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
    {public Transform body,tail,staff;public readonly List<Transform> legs=new List<Transform>();public readonly List<Transform> knees=new List<Transform>();public readonly List<Transform> arms=new List<Transform>();}
    static void BuildEnemy(string kind)
    {
        string path="Assets/_Project/Prefabs/Enemies/Enemy_"+(kind=="Goblin"?"Base":kind)+".prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var visual=root.transform.Find("Visual");if(visual==null)visual=Group("Visual",root.transform);
            // Retain the old Visual transform/component IDs, but retire the capsule artwork and its disabled collider.
            visual.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);visual.localScale=Vector3.one;
            var oldRenderer=visual.GetComponent<MeshRenderer>();if(oldRenderer!=null)oldRenderer.enabled=false;
            var oldCollider=visual.GetComponent<Collider>();if(oldCollider!=null)oldCollider.enabled=false;
            var oldModel=visual.Find("Model");if(oldModel!=null)Object.DestroyImmediate(oldModel.gameObject);
            var model=Group("Model",visual);Rig rig;
            if(kind=="Goblin")rig=Goblin(model);else if(kind=="Wolf")rig=Wolf(model);else if(kind=="Golem")rig=Golem(model);else rig=Shaman(model);
            var animator=root.GetComponent<EnemyVisualAnimator>();if(animator==null)animator=root.AddComponent<EnemyVisualAnimator>();
            Ref(animator,"body",rig.body);Refs(animator,"legs",rig.legs);Refs(animator,"knees",rig.knees);Refs(animator,"arms",rig.arms);Ref(animator,"tail",rig.tail);Ref(animator,"staff",rig.staff);
            var so=new SerializedObject(animator);so.FindProperty("gait").enumValueIndex=Array.IndexOf(new[]{"Goblin","Wolf","Golem","Shaman"},kind);
            so.FindProperty("strideLength").floatValue=kind=="Wolf"?2.8f:kind=="Golem"?2.3f:kind=="Shaman"?2.1f:1.6f;
            so.FindProperty("legSwing").floatValue=kind=="Wolf"?32:kind=="Golem"?17:kind=="Shaman"?13:28;
            so.FindProperty("armSwing").floatValue=kind=="Golem"?15:kind=="Shaman"?7:22;so.FindProperty("bodyBob").floatValue=kind=="Golem"?.045f:kind=="Shaman"?.02f:.04f;so.ApplyModifiedPropertiesWithoutUndo();
            var point=root.transform.Find("VisualImpactPoint");if(point==null)point=Group("VisualImpactPoint",root.transform);
            point.localPosition=new Vector3(0,kind=="Wolf"?.72f:kind=="Golem"?1.55f:kind=="Shaman"?1.12f:1.05f,kind=="Wolf"?.2f:0);
            var feedback=root.GetComponent<EnemyVisualFeedback>();if(feedback==null)feedback=root.AddComponent<EnemyVisualFeedback>();
            Ref(feedback,"visualRoot",model);Ref(feedback,"impactPoint",point);Ref(feedback,"deathEffect",deaths[kind]);
            var capsule=root.GetComponent<CapsuleCollider>();capsule.enabled=true;capsule.isTrigger=true;capsule.direction=kind=="Wolf"?2:1;
            capsule.radius=kind=="Golem"?.6f:kind=="Wolf"?.38f:.35f;
            capsule.height=kind=="Golem"?2.8f:kind=="Wolf"?2.1f:kind=="Shaman"?2.05f:1.9f;
            capsule.center=new Vector3(0,kind=="Golem"?1.4f:kind=="Wolf"?.65f:kind=="Shaman"?1.025f:.95f,kind=="Wolf"?.05f:0);
            root.layer=LayerMask.NameToLayer("Enemy");root.transform.localScale=Vector3.one;
            var slow=root.transform.Find("SlowIndicator");
            slow.localPosition=new Vector3(0,.06f,0);slow.localScale=Vector3.one*(kind=="Golem"?.95f:kind=="Wolf"?.72f:.62f);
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
        Part(body,"Leather Tunic","Torso","Leather",Vector3.zero,new Vector3(.67f,.64f,.7f));
        Part(body,"Chest Panel","Torso","LeatherLight",new Vector3(0,.13f,.1f),new Vector3(.48f,.39f,.55f));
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
            Part(arm,"Shoulder Leather","Rock","Leather",new Vector3(0,-.08f,-.02f),new Vector3(.3f,.2f,.32f));
            Part(arm,"Hand","Head","SkinLight",new Vector3(0,-.48f,.02f),new Vector3(.22f,.2f,.24f));
            if(side==1)
            {
                Part(arm,"Club Grip","Limb","LeatherLight",new Vector3(0,-.51f,.05f),new Vector3(.12f,.53f,.12f),new Vector3(22,0,0));
                Part(arm,"Club Head","Rock","LeatherLight",new Vector3(0,-.05f,.25f),new Vector3(.3f,.4f,.29f),new Vector3(22,0,0));
                Part(arm,"Iron Band","Box","StoneDark",new Vector3(0,.05f,.3f),new Vector3(.31f,.1f,.28f),new Vector3(22,0,0));
            }
            Combine(arm,"Goblin_Arm"+side);
            Leg(r,model,"Goblin",side,.62f,.18f,"SkinDark","Boot",.24f);
        }
        Part(body,"Nose","Head","SkinLight",new Vector3(0,.93f,.32f),new Vector3(.15f,.2f,.4f),new Vector3(-20,0,0));
        Part(body,"Mouth","Box","Dark",new Vector3(0,.86f,.35f),new Vector3(.24f,.04f,.035f));
        // Combine only stationary body parts; animated arm subtrees must retain their pivots.
        CombineBody(body,"Goblin_Body",r.arms);return r;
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
        Part(r.body,"Skull","Head","FurDark",new Vector3(0,.14f,.66f),new Vector3(.53f,.42f,.63f),new Vector3(8,0,0));
        Part(r.body,"Muzzle","Muzzle","FurLight",new Vector3(0,.26f,.81f),new Vector3(.32f,.3f,.5f));
        Part(r.body,"Nose","Ball","Dark",new Vector3(0,.27f,1.29f),new Vector3(.105f,.075f,.055f));
        for(int side=-1;side<=1;side+=2)
        {
            Part(r.body,"Pointed Ear","Ear","FurDark",new Vector3(side*.18f,.47f,.66f),new Vector3(.25f,.31f,.4f),new Vector3(-10,0,-side*9));
            Part(r.body,"Ear Interior","Ear","FurLight",new Vector3(side*.18f,.49f,.69f),new Vector3(.12f,.19f,.13f),new Vector3(-10,0,-side*9));
            Part(r.body,"Eye","Ball","Eye",new Vector3(side*.175f,.405f,.905f),new Vector3(.055f,.038f,.019f));
            Part(r.body,"Eye Pupil","Ball","Dark",new Vector3(side*.175f,.405f,.926f),new Vector3(.018f,.028f,.008f));
            Part(r.body,"Cheek Fur","Ear","FurDark",new Vector3(side*.21f,.22f,.75f),new Vector3(.15f,.24f,.2f),new Vector3(0,0,-side*90));
            for(int end=0;end<2;end++)
            {
                var leg=Group((end==0?"Front":"Hind")+(side<0?" Left Leg":" Right Leg"),model,new Vector3(side*.27f,.69f,end==0?.45f:-.56f));
                // Serialize front pair first so the gallop phase offsets are coherent.
                int index=end*2+(side<0?0:1);while(r.legs.Count<=index)r.legs.Add(null);r.legs[index]=leg;
                Part(leg,"Thigh","Limb","Fur",new Vector3(0,-.34f,-.04f),new Vector3(.25f,.35f,.29f),new Vector3(end==0?8:-18,0,0));
                var knee=Group("Hock",leg,new Vector3(0,-.32f,end==0?-.03f:.04f));while(r.knees.Count<=index)r.knees.Add(null);r.knees[index]=knee;
                Part(knee,"Shin","Limb","FurDark",new Vector3(0,-.25f,0),new Vector3(.14f,.27f,.15f));
                Part(knee,"Paw","Boot","FurDark",new Vector3(0,-.37f,.055f),new Vector3(.21f,.13f,.31f));
                var hold=knee.parent;knee.SetParent(model,true);Combine(leg,"Wolf_UpperLeg"+index);knee.SetParent(hold,true);Combine(knee,"Wolf_LowerLeg"+index);
            }
        }
        r.tail=Group("Tail",r.body,new Vector3(0,.05f,-.75f));
        Part(r.tail,"Bushy Tail","Tail","Fur",Vector3.zero,new Vector3(.8f,.8f,.9f),new Vector3(15,180,0));
        Part(r.tail,"Dark Tail Tip","Tail","FurDark",new Vector3(0,-.04f,-.6f),new Vector3(.52f,.52f,.4f),new Vector3(15,180,0));
        Combine(r.tail,"Wolf_Tail");CombineBody(r.body,"Wolf_Body",new[]{r.tail});return r;
    }
    static Rig Golem(Transform model)
    {
        var r=Humanoid(model,true);var body=r.body;
        Part(body,"Basalt Torso","Rock","StoneDark",new Vector3(0,.02f,0),new Vector3(1.35f,1.22f,.95f));
        for(int side=-1;side<=1;side+=2)
        {
            Part(body,"Chest Plate","Rock","Stone",new Vector3(side*.35f,.35f,.32f),new Vector3(.68f,.76f,.46f),new Vector3(0,0,side*-12));
            Part(body,"Brow","Rock","StoneLight",new Vector3(side*.18f,1.61f,.28f),new Vector3(.4f,.14f,.17f),new Vector3(0,0,side*9));
            Part(body,"Eye","Ball","Amber",new Vector3(side*.17f,1.53f,.34f),new Vector3(.08f,.055f,.035f));
            var arm=Group(side<0?"Left Heavy Arm":"Right Heavy Arm",body,new Vector3(side*.91f,.93f,0));r.arms.Add(arm);
            Part(arm,"Shoulder Boulder","Rock","StoneLight",new Vector3(0,-.2f,0),new Vector3(.66f,.53f,.77f));
            Part(arm,"Upper Arm","Rock","StoneDark",new Vector3(0,-.66f,0),new Vector3(.43f,.57f,.51f));
            Part(arm,"Forearm Plate","Rock","Stone",new Vector3(0,-1.12f,.08f),new Vector3(.58f,.62f,.65f));
            Part(arm,"Knuckles","Rock","StoneLight",new Vector3(0,-1.17f,.28f),new Vector3(.57f,.25f,.36f));
            Part(arm,"Moss","Rock","Moss",new Vector3(-side*.08f,.21f,-.06f),new Vector3(.42f,.08f,.46f));Combine(arm,"Golem_Arm"+side);
            var leg=Group(side<0?"Left Stone Leg":"Right Stone Leg",model,new Vector3(side*.37f,.9f,0));r.legs.Add(leg);
            Part(leg,"Leg Joint","Rock","StoneDark",new Vector3(0,-.68f,0),new Vector3(.48f,.7f,.53f));
            Part(leg,"Shin Plate","Rock","Stone",new Vector3(0,-.58f,.13f),new Vector3(.52f,.5f,.42f));
            Part(leg,"Massive Foot","Boot","StoneLight",new Vector3(0,-.9f,.05f),new Vector3(.64f,.3f,.84f));Combine(leg,"Golem_Leg"+side);
        }
        Part(body,"Head","Rock","Stone",new Vector3(0,1.16f,0),new Vector3(.74f,.7f,.72f));
        Part(body,"Jaw","Rock","StoneLight",new Vector3(0,1.16f,.18f),new Vector3(.56f,.25f,.4f));
        Part(body,"Core Socket","Ring","StoneDark",new Vector3(0,.67f,.51f),new Vector3(.28f,.35f,.28f),new Vector3(90,0,0));
        Part(body,"Amber Heart","Crystal","Amber",new Vector3(0,.4f,.53f),new Vector3(.19f,.55f,.13f));
        Part(body,"Core Highlight","Crystal","Gold",new Vector3(-.05f,.53f,.61f),new Vector3(.055f,.21f,.035f));
        CombineBody(body,"Golem_Body",r.arms);return r;
    }
    static Rig Shaman(Transform model)
    {
        var r=Humanoid(model);var body=r.body;
        Part(body,"Flowing Robe","Robe","Robe",new Vector3(0,-.43f,0),new Vector3(.94f,1.28f,.94f));
        Part(body,"Front Robe Panel","Robe","RobeLight",new Vector3(0,-.38f,.19f),new Vector3(.35f,1.11f,.42f));
        Part(body,"Belt","Box","Gold",new Vector3(0,.24f,0),new Vector3(.63f,.08f,.49f));
        Part(body,"Hood","Head","Hood",new Vector3(0,.81f,0),new Vector3(.83f,.69f,.89f));
        Part(body,"Hood Border","Ring","RobeLight",new Vector3(0,1.16f,.35f),new Vector3(.31f,.37f,.31f),new Vector3(90,0,0));
        Part(body,"Shadowed Face","Ball","Dark",new Vector3(0,1.15f,.34f),new Vector3(.25f,.29f,.04f));
        for(int side=-1;side<=1;side+=2)
        {
            Part(body,"Magical Eye","Ball","Magic",new Vector3(side*.09f,1.2f,.38f),new Vector3(.035f,.035f,.014f));
            Part(body,"Shoulder Mantle","Rock","RobeLight",new Vector3(side*.35f,.66f,0),new Vector3(.39f,.24f,.53f),new Vector3(0,0,-side*14));
            var arm=Group(side<0?"Left Sleeve":"Staff Sleeve",body,new Vector3(side*.4f,.66f,0));r.arms.Add(arm);
            Part(arm,"Sleeve","Robe","Robe",new Vector3(0,-.42f,0),new Vector3(.29f,.47f,.33f));
            Part(arm,"Hand","Head","SkinLight",new Vector3(0,-.44f,.07f),new Vector3(.16f,.15f,.2f));Combine(arm,"Shaman_Sleeve"+side);
            Leg(r,model,"Shaman",side,.62f,.17f,"Hood","Boot",.22f);
        }
        Part(body,"Pendant","Crystal","Ivory",new Vector3(0,.35f,.33f),new Vector3(.08f,.21f,.06f));
        r.staff=Group("Crystal Staff",body,new Vector3(.59f,.56f,.17f));r.staff.localRotation=Quaternion.Euler(0,0,-6);
        Beam(r.staff,"Crooked Shaft",new Vector3(0,-1.1f,0),new Vector3(0,.68f,.06f),.13f,"LeatherLight");
        Beam(r.staff,"Staff Fork",new Vector3(0,.52f,.04f),new Vector3(.2f,.76f,.04f),.1f,"Gold");
        Part(r.staff,"Staff Crystal","Crystal","Magic",new Vector3(0,.62f,.04f),new Vector3(.16f,.46f,.16f));
        Part(r.staff,"Crystal Bracket","Ring","Gold",new Vector3(0,.65f,.04f),Vector3.one*.19f);
        Combine(r.staff,"Shaman_Staff");
        var motes=Particles(r.staff,"Staff Motes","Add",Hex("#A993FF"),0,.45f,.1f,.055f);
        motes.transform.localPosition=new Vector3(0,.86f,.04f);var main=motes.main;main.loop=true;main.maxParticles=6;main.simulationSpace=ParticleSystemSimulationSpace.Local;
        var emission=motes.emission;emission.rateOverTime=5;var shape=motes.shape;shape.radius=.17f;
        CombineBody(body,"Shaman_Body",r.arms.Concat(new[]{r.staff}));return r;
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
    static void DeathEffect(string kind)
    {
        var go=new GameObject("Death_"+kind);go.AddComponent<PooledCombatEffect>();
        string dustColor=kind=="Goblin"?"#929B66":kind=="Wolf"?"#887965":kind=="Golem"?"#A9B0A2":"#8272BA";
        var color=Hex(dustColor);color.a=.32f;
        Particles(go.transform,"Dissipating Dust","Soft",color,kind=="Golem"?9:6,.65f,.7f,kind=="Golem"?.35f:.24f);
        var chips=Particles(go.transform,"Fragments","Shard",kind=="Golem"?Hex("#A0B2A5"):kind=="Shaman"?Hex("#B294EF"):kind=="Wolf"?Hex("#8F7B62"):Hex("#91BC66"),kind=="Golem"?10:7,.65f,kind=="Golem"?2.2f:1.5f,kind=="Golem"?.18f:.09f);
        var renderer=chips.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=meshes[kind=="Golem"?"Rock":"Crystal"];renderer.alignment=ParticleSystemRenderSpace.World;
        var main=chips.main;main.gravityModifier=kind=="Shaman"?-.1f:.8f;
        if(kind=="Golem"||kind=="Shaman")Particles(go.transform,"Magic Embers","Add",kind=="Golem"?Hex("#FFD172"):Hex("#9DDFFF"),8,.45f,1.3f,.07f);
        foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
        var prefab=PrefabUtility.SaveAsPrefabAsset(go,Fx+go.name+".prefab");deaths[kind]=prefab.GetComponent<PooledCombatEffect>();Object.DestroyImmediate(go);
    }
    static void Ref(Object obj,string field,Object value){var so=new SerializedObject(obj);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void Refs(Object obj,string field,IEnumerable<Transform> values)
    {var so=new SerializedObject(obj);var array=so.FindProperty(field);var list=values.ToArray();array.arraySize=list.Length;for(int i=0;i<list.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=list[i];so.ApplyModifiedPropertiesWithoutUndo();}
}
