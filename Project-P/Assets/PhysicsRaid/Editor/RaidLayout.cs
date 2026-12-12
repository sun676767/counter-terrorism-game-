using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[InitializeOnLoad]
public static class RaidLayout
{
    const string Folder="Assets/PhysicsRaid/Resources";
    const string Prefab=Folder+"/PhysicsRaid.prefab";
    static RaidLayout(){EditorApplication.delayCall+=Ensure;}
    static void Ensure()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var prefab=AssetDatabase.LoadAssetAtPath<RaidGame>(Prefab);
        if(!prefab){Generate();return;}
        if(prefab.reticle.transform.Find("Top"))return;
        using(var edit=new PrefabUtility.EditPrefabContentsScope(Prefab))
            Crosshair(edit.prefabContentsRoot.GetComponent<RaidGame>().reticle);
    }
    static void Crosshair(TMP_Text center)
    {
        center.text="";
        Vector2[] directions={Vector2.up,Vector2.down,Vector2.left,Vector2.right};
        string[] names={"Top","Bottom","Left","Right"};
        for(int i=0;i<directions.Length;i++)
        {
            var bar=new GameObject(names[i],typeof(RectTransform),typeof(Image));
            var image=bar.GetComponent<Image>();
            image.raycastTarget=false;
            var rect=image.rectTransform;
            rect.SetParent(center.transform,false);
            rect.anchoredPosition=directions[i]*8;
            rect.sizeDelta=i<2?new Vector2(2,7):new Vector2(7,2);
            var shadow=bar.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(1,-1);
        }
    }
    [MenuItem("Tools/Physics Raid/Generate UI Prefab")]
    static void Generate()
    {
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/PhysicsRaid","Resources");
        var rules=AssetDatabase.LoadAssetAtPath<RaidRules>(Folder+"/Campaign.asset");
        if(!rules){rules=ScriptableObject.CreateInstance<RaidRules>();AssetDatabase.CreateAsset(rules,Folder+"/Campaign.asset");}
        const string fontPath="Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
        if(!font)
        {
            Debug.LogError("Physics Raid requires the TMP Essential Resources font at "+fontPath);
            return;
        }
        var root=new GameObject("Physics Raid");
        try{
            var game=root.AddComponent<RaidGame>();game.rules=rules;
            var canvas=new GameObject("Interface",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.transform.SetParent(root.transform,false);
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            var events=new GameObject("Input events",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.transform.SetParent(root.transform,false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            TMP_Text Label(Transform parent,string title,int size,Vector2 anchor,Vector2 offset,Vector2 bounds){
                var label=new GameObject(title,typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                label.transform.SetParent(parent,false);
                var rect=label.rectTransform;rect.anchorMin=rect.anchorMax=anchor;rect.anchoredPosition=offset;rect.sizeDelta=bounds;
                label.font=font;label.fontSize=size;label.alignment=TextAlignmentOptions.Center;label.text=title;label.raycastTarget=false;
                label.color=Color.white;return label;
            }
            Button Action(string title,float y){
                var obj=new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button));
                obj.transform.SetParent(canvas.transform,false);
                var rect=(RectTransform)obj.transform;rect.sizeDelta=new Vector2(290,52);rect.anchoredPosition=Vector2.up*y;
                obj.GetComponent<Image>().color=new Color(.08f,.22f,.24f);
                Label(obj.transform,title,24,Vector2.one*.5f,Vector2.zero,rect.sizeDelta);
                return obj.GetComponent<Button>();
            }
            game.panel=Label(canvas.transform,"PHYSICS RAID",58,Vector2.one*.5f,Vector2.up*100,new Vector2(1000,170));
            game.reticle=Label(canvas.transform,"+",21,Vector2.one*.5f,Vector2.zero,new Vector2(40,40));
            Crosshair(game.reticle);
            game.hud=Label(canvas.transform,"Status",22,new Vector2(0,1),new Vector2(258,-54),new Vector2(480,76));
            game.hud.alignment=TextAlignmentOptions.MidlineLeft;
            game.primary=Action("Deploy",-45);game.buy=Action("Upgrade",-112);
            PrefabUtility.SaveAsPrefabAsset(root,Prefab);AssetDatabase.SaveAssets();
        }finally{Object.DestroyImmediate(root);}
    }
}