using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

public static class TowerManagementSetup
{
    [MenuItem("Tools/ExpeditionDefenders/Milestone 13/Configure Tower Management")]
    public static void Configure()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/_Project/Scenes/GameScene.unity")
            throw new InvalidOperationException("Open and save GameScene in Edit Mode first.");
        ConfigureData("Archer", new[]{75,125}, new[]{35f,50f},new[]{7.5f,8f},new[]{1.15f,1.3f});
        ConfigureData("Cannon",new[]{110,175},new[]{70f,100f},new[]{6.5f,7f},new[]{.55f,.65f});
        ConfigureData("Frost", new[]{90,150},new[]{15f,20f},new[]{6.5f,7f},new[]{1.1f,1.2f});
        foreach (var kind in new[]{"Archer","Cannon","Frost"}) ConfigurePrefab(kind);
        foreach (var tower in Object.FindObjectsByType<TowerAttack>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(tower.gameObject.scene==scene) tower.gameObject.SetActive(false);
        var placement = Object.FindFirstObjectByType<TowerPlacement>();
        var game = Object.FindFirstObjectByType<GameManager>();
        var gold = Object.FindFirstObjectByType<GoldManager>();
        var camera = Camera.main;
        var selection = placement.GetComponent<TowerSelection>();
        if (selection == null) selection = placement.gameObject.AddComponent<TowerSelection>();
        Ref(selection,"targetCamera",camera); Ref(selection,"placement",placement); Ref(selection,"gameManager",game);
        var so=new SerializedObject(selection);so.FindProperty("towerMask").intValue=1<<LayerMask.NameToLayer("Tower");so.ApplyModifiedPropertiesWithoutUndo();
        ConfigureEventSystem();
        var previous=GameObject.Find("TowerManagementHUD");if(previous!=null)Object.DestroyImmediate(previous);
        var hud=new GameObject("TowerManagementHUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));hud.layer=5;
        hud.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        hud.GetComponent<Canvas>().pixelPerfect=true;
        var scaler=hud.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,800);scaler.matchWidthOrHeight=.5f;
        var header=Panel("Gold",hud.transform,new Vector2(0,1),new Vector2(20,-20),new Vector2(240,76));
        Label("Expedition",header,"EXPEDITION DEFENDERS",14,new Vector2(16,-10),new Vector2(212,22),Mint);
        var goldLabel=Label("GoldLabel",header,"GOLD  350",25,new Vector2(16,-31),new Vector2(212,34),Color.white);
        var panel=Panel("TowerPanel",hud.transform,new Vector2(1,1),new Vector2(-20,-20),new Vector2(324,424));
        var title=Label("TowerTitle",panel,"TOWER MANAGEMENT",18,new Vector2(18,-20),new Vector2(288,30),Mint);
        var hint=Label("SelectionHint",panel,"Select a constructed tower.",16,new Vector2(18,-80),new Vector2(288,312),Ivory);
        var details=Rect("SelectedTowerDetails",panel,new Vector2(0,1),Vector2.zero,new Vector2(324,424));
        var stats=Label("CurrentStats",details,"",18,new Vector2(18,-78),new Vector2(288,90),Ivory);
        var next=Label("NextLevel",details,"",16,new Vector2(18,-180),new Vector2(288,114),Ivory);
        TMP_Text upgradeText,sellText;
        var upgrade=Button("Upgrade",details,new Vector2(18,-312),new Vector2(288,42),new Color(.12f,.42f,.38f),out upgradeText);
        var sell=Button("Sell",details,new Vector2(18,-366),new Vector2(288,38),new Color(.34f,.29f,.20f),out sellText);
        var ui=hud.AddComponent<TowerManagementUI>();
        Ref(ui,"goldManager",gold);Ref(ui,"gameManager",game);Ref(ui,"selection",selection);
        Ref(ui,"goldLabel",goldLabel);Ref(ui,"titleLabel",title);Ref(ui,"statsLabel",stats);Ref(ui,"nextLabel",next);
        Ref(ui,"upgradeLabel",upgradeText);Ref(ui,"sellLabel",sellText);Ref(ui,"hintLabel",hint);Ref(ui,"details",details.gameObject);
        Ref(ui,"upgradeButton",upgrade);Ref(ui,"sellButton",sell);
        var footer=Panel("BuildControls",hud.transform,new Vector2(0,0),new Vector2(20,20),new Vector2(620,38));
        Label("Controls",footer,"1 Archer    2 Cannon    3 Frost    ·    B Build    ·    Esc Cancel",16,new Vector2(14,-8),new Vector2(596,24),Ivory);
        var ranges=GameObject.Find("TowerRangeIndicators");if(ranges!=null)Object.DestroyImmediate(ranges);
        ranges=new GameObject("TowerRangeIndicators");ranges.layer=2;
        var selected=Ring("SelectedRange",ranges.transform,camera);
        var preview=Ring("ConstructionRange",ranges.transform,camera);
        var controller=ranges.AddComponent<TowerRangeIndicators>();
        Ref(controller,"selection",selection);Ref(controller,"placement",placement);Ref(controller,"selectedIndicator",selected);Ref(controller,"placementIndicator",preview);
        Ref(controller,"selectedMaterial",RangeMaterial("Selected",new Color(.35f,.9f,1,.95f)));
        Ref(controller,"validMaterial",RangeMaterial("Valid",new Color(.37f,1,.68f,.95f)));
        Ref(controller,"invalidMaterial",RangeMaterial("Invalid",new Color(1,.29f,.25f,.95f)));
        EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        Debug.Log("Milestone 13 tower management configured and saved.");
    }
    [MenuItem("Tools/ExpeditionDefenders/Milestone 13/Apply HUD Text Clarity")]
    public static void ApplyHUDTextClarity()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path!="Assets/_Project/Scenes/GameScene.unity")
            throw new InvalidOperationException("Save GameScene in Edit Mode before updating HUD text.");
        var hud=GameObject.Find("TowerManagementHUD");
        if(hud==null)throw new InvalidOperationException("TowerManagementHUD was not found.");
        var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/TextMeshPro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if(font==null)throw new InvalidOperationException("The bundled SDF font must be imported first.");
        foreach(var old in hud.GetComponentsInChildren<Text>(true))
        {
            var go=old.gameObject;string content=old.text;Color color=old.color;int size=old.fontSize;
            bool centered=old.alignment==TextAnchor.MiddleCenter;
            Object.DestroyImmediate(old);
            var label=go.AddComponent<TextMeshProUGUI>();
            label.font=font;label.text=content;label.color=color;
            label.fontSize=go.name=="Expedition"?14:Mathf.Max(16,size);
            label.alignment=centered?TextAlignmentOptions.Center:TextAlignmentOptions.TopLeft;
            label.enableAutoSizing=false;label.extraPadding=true;label.raycastTarget=false;
            label.textWrappingMode=TextWrappingModes.Normal;label.overflowMode=TextOverflowModes.Overflow;
        }
        hud.GetComponent<Canvas>().pixelPerfect=true;
        var ui=hud.GetComponent<TowerManagementUI>();
        string[] fields={"goldLabel","titleLabel","statsLabel","nextLabel","upgradeLabel","sellLabel","hintLabel"};
        string[] paths={"Gold/GoldLabel","TowerPanel/TowerTitle","TowerPanel/SelectedTowerDetails/CurrentStats","TowerPanel/SelectedTowerDetails/NextLevel","TowerPanel/SelectedTowerDetails/Upgrade/Label","TowerPanel/SelectedTowerDetails/Sell/Label","TowerPanel/SelectionHint"};
        for(int n=0;n<fields.Length;n++)Ref(ui,fields[n],hud.transform.Find(paths[n]).GetComponent<TMP_Text>());
        // Keep the small heading inside its original gold panel without touching the HUD layout.
        var heading=hud.transform.Find("Gold/Expedition").GetComponent<RectTransform>();
        heading.sizeDelta=new Vector2(heading.sizeDelta.x,22);
        AssetDatabase.SaveAssetIfDirty(font);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("HUD labels migrated to SDF text with pixel-aligned canvas rendering.");
    }

    static void ConfigureData(string kind,int[] prices,float[] damage,float[] range,float[] rate)
    {
        var data=AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_"+kind+".asset");
        var so=new SerializedObject(data);var levels=so.FindProperty("upgrades");levels.arraySize=2;
        for(int i=0;i<2;i++)
        {
            var level=levels.GetArrayElementAtIndex(i);
            level.FindPropertyRelative("cost").intValue=prices[i];level.FindPropertyRelative("damage").floatValue=damage[i];
            level.FindPropertyRelative("attackRange").floatValue=range[i];level.FindPropertyRelative("attacksPerSecond").floatValue=rate[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(data);
    }
    static void ConfigurePrefab(string kind)
    {
        string path="Assets/_Project/Prefabs/Towers/Tower_"+kind+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            if(root.GetComponent<TowerInstance>()==null)root.AddComponent<TowerInstance>();
            var level=root.GetComponent<TowerLevelVisual>();if(level==null)level=root.AddComponent<TowerLevelVisual>();
            Ref(level,"badgeMesh",AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/EmeraldForest/Crystal.asset"));
            Ref(level,"badgeMaterial",AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/TowerPolish/Gold.mat"));
            var picker = root.transform.Find("SelectionCollider");
            if (picker == null)
            {
                picker = new GameObject("SelectionCollider", typeof(BoxCollider)).transform;
                picker.SetParent(root.transform, false);
            }
            picker.gameObject.layer = LayerMask.NameToLayer("Tower");
            float top = kind == "Archer" ? 4.6f : kind == "Cannon" ? 2.8f : 3.2f;
            var footprint = root.GetComponent<BoxCollider>();
            float baseTop = footprint.center.y + footprint.size.y * .5f;
            var pickCollider = picker.GetComponent<BoxCollider>();
            pickCollider.isTrigger = true;
            pickCollider.center = Vector3.up * (baseTop + top) * .5f;
            pickCollider.size = new Vector3(footprint.size.x, top - baseTop, footprint.size.z);
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    static void ConfigureEventSystem()
    {
        var events=Object.FindFirstObjectByType<EventSystem>();
        if(events==null)events=new GameObject("EventSystem",typeof(EventSystem)).GetComponent<EventSystem>();
        var module=events.GetComponent<InputSystemUIInputModule>();if(module==null)module=events.gameObject.AddComponent<InputSystemUIInputModule>();
        var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");module.actionsAsset=asset;
        var refs=AssetDatabase.LoadAllAssetsAtPath("Assets/InputSystem_Actions.inputactions").OfType<InputActionReference>().ToArray();
        InputActionReference Action(string name)=>refs.First(r=>r.action.id==asset.FindAction("UI/"+name,true).id);
        module.point=Action("Point");module.leftClick=Action("Click");module.rightClick=Action("RightClick");
        module.middleClick=Action("MiddleClick");module.scrollWheel=Action("ScrollWheel");module.move=Action("Navigate");module.submit=Action("Submit");module.cancel=Action("Cancel");
        events.sendNavigationEvents=false;
        EditorUtility.SetDirty(module);EditorUtility.SetDirty(events);
    }
    static RangeIndicator Ring(string name,Transform parent,Camera camera)
    {
        var go=new GameObject(name,typeof(LineRenderer),typeof(RangeIndicator));go.transform.SetParent(parent,false);go.layer=2;
        var line=go.GetComponent<LineRenderer>();line.enabled=false;line.alignment=LineAlignment.View;line.numCapVertices=2;
        var indicator=go.GetComponent<RangeIndicator>();Ref(indicator,"targetCamera",camera);return indicator;
    }
    static Material RangeMaterial(string name,Color color)
    {
        string path="Assets/_Project/Materials/MAT_Range"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(material,path);}
        material.name="MAT_Range"+name;material.SetColor("_BaseColor",color);material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);
        material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3100;
        EditorUtility.SetDirty(material);return material;
    }
    static Color Mint=>new Color(.57f,.89f,.79f);static Color Ivory=>new Color(.91f,.94f,.88f);
    static RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.gameObject.layer=5;rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=anchor;rect.pivot=anchor;rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
    }
    static RectTransform Panel(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size)
    {var rect=Rect(name,parent,anchor,position,size);var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.055f,.13f,.13f,.96f);return rect;}
    static TMP_Text Label(string name,Transform parent,string text,int size,Vector2 position,Vector2 dimensions,Color color)
    {
        var rect=Rect(name,parent,new Vector2(0,1),position,dimensions);
        var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/TextMeshPro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        label.text=text;label.fontSize=size;label.color=color;label.raycastTarget=false;
        label.enableAutoSizing=false;label.textWrappingMode=TextWrappingModes.Normal;
        label.overflowMode=TextOverflowModes.Overflow;label.extraPadding=true;
        return label;
    }
    static UnityEngine.UI.Button Button(string name,Transform parent,Vector2 position,Vector2 size,Color color,out TMP_Text text)
    {
        var rect=Rect(name,parent,new Vector2(0,1),position,size);var image=rect.gameObject.AddComponent<Image>();image.color=color;
        var button=rect.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;
        var colors=button.colors;colors.highlightedColor=new Color(1.15f,1.15f,1.15f);colors.disabledColor=new Color(.48f,.48f,.48f,.7f);button.colors=colors;
        button.navigation=new Navigation{mode=Navigation.Mode.None};
        text=Label("Label",rect,"",16,new Vector2(6,0),new Vector2(size.x-12,size.y),Color.white);text.alignment=TextAlignmentOptions.Center;
        return button;
    }
    static void Ref(Object target,string name,Object value)
    {var so=new SerializedObject(target);so.FindProperty(name).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
}
