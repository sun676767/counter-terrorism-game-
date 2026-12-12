using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class RaidInterface
{
    static readonly Color Navy=new(.055f,.102f,.126f,.97f), Panel=new(.102f,.173f,.191f,.98f),
        Teal=new(.40f,.88f,.77f), Muted=new(.67f,.77f,.75f), White=new(.95f,.94f,.87f), Amber=new(.99f,.65f,.34f);
    readonly RectTransform canvas;
    readonly TMP_FontAsset font;
    RectTransform sheet,play;
    TMP_Text health,task,weapon,contract,clock;
    Image healthBar;
    string lastName,lastHint;
    int lastHealth,lastHostiles,lastTime,lastSlot,lastAmmo,lastCharge;
    public RaidInterface(Transform parent,TMP_FontAsset font)
    {
        canvas=(RectTransform)parent;this.font=font;
        BuildHud();
    }

    RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 pivot,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=anchor;rect.pivot=pivot;
        rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(w,h);
        return rect;
    }
    RectTransform Card(string name,Transform p,Vector2 a,Vector2 pivot,float x,float y,float w,float h,Color tint)
    {
        var r=Rect(name,p,a,pivot,x,y,w,h);
        var image=r.gameObject.AddComponent<Image>();image.color=tint;image.raycastTarget=false;
        return r;
    }
    static readonly Vector2 TL=new(0,1),BL=Vector2.zero,BR=Vector2.right;
    TMP_Text Label(Transform p,string text,float x,float y,float w,float h,int size,Color color,bool bold=false)
    {
        var rect=Rect("Label",p,TL,TL,x,-y,w,h);
        var t=rect.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=size;t.color=color;
        t.text=text;t.alignment=TextAlignmentOptions.MidlineLeft;t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
        t.raycastTarget=false;return t;
    }
    void Button(string id,Transform p,string title,string detail,int y,Action action,bool selected=false,bool enabled=true,float height=48)
    {
        var row=Card(id,p,TL,TL,26,-y,426,height,selected?new Color(.16f,.29f,.29f):Panel);
        var image=row.GetComponent<Image>();image.raycastTarget=true;
        var b=row.gameObject.AddComponent<Button>();b.targetGraphic=image;b.interactable=enabled;
        var colors=b.colors;colors.highlightedColor=new Color(.86f,1,.94f);colors.disabledColor=new Color(.58f,.63f,.64f);
        b.colors=colors;b.onClick.AddListener(()=>action());
        if(selected)Card("Selection",row,TL,TL,0,0,4,height,Teal);
        Label(row,title,14,0,249,height,20,enabled?White:Muted,true);
        var tail=Label(row,detail,234,0,178,height,15,selected?Teal:Muted);
        tail.alignment=TextAlignmentOptions.MidlineRight;
    }
    void NewSheet(string kicker,string heading)
    {
        CloseSheet();play.gameObject.SetActive(false);
        sheet=Card("Operations desk",canvas,new Vector2(.045f,.5f),new Vector2(0,.5f),0,0,478,604,Navy);
        Card("Top rule",sheet,TL,TL,0,0,478,4,Teal);
        Label(sheet,kicker,26,21,430,25,14,Teal,true).characterSpacing=3;
        Label(sheet,heading,25,50,432,54,41,White,true);
        Card("Divider",sheet,TL,TL,26,-119,426,1,new Color(.30f,.40f,.41f));
    }
    void CloseSheet()
    {
        if(sheet){sheet.gameObject.SetActive(false);UnityEngine.Object.Destroy(sheet.gameObject);sheet=null;}
    }
    static string Kind(RaidObjective objective,bool brief)=>objective switch {
        RaidObjective.Rescue=>brief?"Rescue":"Hostage rescue",RaidObjective.Sweep=>brief?"Sweep":"Hostile sweep",_=>brief?"Defuse":"Bomb disposal" };
    // numbered lists a Day campaign (Lab 3); at most five rows are shown around the selection.
    public void Board(string site,RaidContract[] contracts,bool[] open,bool numbered,int selected,int credits,Action<int> select,Action deploy)
    {
        NewSheet("PHYSICS RAID     /     FIELD OPERATIONS","Mission board");
        Label(sheet,site,26,134,270,26,16,Muted,true);
        var balance=Label(sheet,$"{credits} CR",302,134,148,26,16,Amber,true);balance.alignment=TextAlignmentOptions.Right;
        int shown=Mathf.Min(contracts.Length,5),first=Mathf.Clamp(selected-2,0,contracts.Length-shown);
        int row=shown<=3?59:47,height=shown<=3?48:42;
        for(int k=0;k<shown;k++)
        {
            int i=first+k;var c=contracts[i];
            string mission=numbered?$"Day {i+1}  /  {Kind(c.objective,true)}":Kind(c.objective,false);
            Button("Contract "+i,sheet,mission,open[i]?c.difficulty+"   /   "+c.reward+" CR":"LOCKED",175+k*row,()=>select(i),i==selected,open[i],height);
        }
        var current=contracts[selected];
        int y=175+(shown-1)*row+height+17;
        if(shown<=3)
        {
            Label(sheet,current.orders,26,y,423,61,20,White);
            Label(sheet,"WASD   Move      E   Interact      1–4   Equip\nLMB   Fire / hold to throw      RMB   Aim\nEsc   Withdraw",26,y+64,428,83,16,Muted);
        }
        else
        {
            Label(sheet,current.orders,26,y,423,54,18,White);
            Label(sheet,"WASD Move   E Interact   1–4 Equip   LMB Fire   RMB Aim   Esc Withdraw",26,y+56,428,40,13,Muted);
        }
        Button("Deploy",sheet,"Deploy",numbered?$"DAY {selected+1}  /  ENTRY":"EXTERIOR ENTRY",528,deploy,true);
    }
    public void Result(bool won,string reason,int reward,int credits,Action next)
    {
        NewSheet("PHYSICS RAID     /     AFTER ACTION",won?"Contract complete":"Operation failed");
        Label(sheet,reason,26,154,420,90,25,White);
        Label(sheet,"CONTRACT PAYOUT",26,286,300,27,15,Muted,true);
        Label(sheet,(won?"+":"")+reward+" CR",26,319,420,64,45,won?Teal:Amber,true);
        Label(sheet,"Balance     "+credits+" CR",26,414,420,40,21,White);
        Button("Quartermaster",sheet,"Quartermaster","CONTINUE",528,next,true);
    }
    public void Shop(RaidInventory stock,RaidRules rules,bool parts,Action tab,Action<int> supply,Action<int,RaidPart> fit,Action upgrade,Action board)
    {
        NewSheet("PHYSICS RAID     /     SUPPLY DEPOT","Quartermaster");
        Button("Shop tab",sheet,parts?"Workbench":"Ammunition",parts?"VIEW AMMUNITION  >":"VIEW WORKBENCH  >",135,tab,true);
        Label(sheet,$"AVAILABLE     {stock.credits} CR",26,193,192,33,17,Amber,true);
        if(parts)Label(sheet,"Brake   −48% kick    /    Optic   32°",218,193,235,33,14,Muted);
        for(int i=0;i<4;i++)
        {
            int k=i;
            if(!parts)
            {
                Button("Supply "+i,sheet,rules.weapons[i].label+"   ×"+RaidInventory.Pack(i),stock.ammo[i]+" held    /    "+RaidInventory.Price(i)+" CR",
                    241+i*52,()=>supply(k),false,stock.credits>=RaidInventory.Price(i));
                continue;
            }
            int slot=i/2;var part=(RaidPart)(i%2);
            bool owns=stock.Owns(slot,part),equipped=stock.Has(slot,part);
            string title=rules.weapons[slot].label+"  /  "+(part==RaidPart.Brake?"Brake":"Optic");
            Button("Part "+i,sheet,title,owns?(equipped?"FITTED   /   remove":"OWNED   /   fit"):RaidInventory.PartPrice(part)+" CR",241+i*52,
                ()=>fit(slot,part),equipped,owns||stock.credits>=RaidInventory.PartPrice(part));
        }
        if(parts)Button("Power",sheet,"Power +15%","Tier "+stock.power+"    /    "+rules.upgradePrice+" CR",449,upgrade,false,stock.credits>=rules.upgradePrice);
        else Label(sheet,"Field issue tops the sidearm up to 12 rounds.",26,453,420,43,16,Muted);
        Button("Board",sheet,"Mission board","SELECT CONTRACT",528,board,true);
    }
    void BuildHud()
    {
        play=Rect("Field display",canvas,BL,BL,0,0,0,0);
        play.anchorMax=Vector2.one;play.offsetMax=play.offsetMin=Vector2.zero;
        var orders=Card("Task",play,TL,TL,22,-20,412,82,Navy);
        Card("Signal",orders,TL,TL,0,0,4,82,Teal);
        contract=Label(orders,"",15,7,387,25,15,Teal,true);
        task=Label(orders,"",15,33,390,42,19,White,true);
        var vitals=Card("Vitals",play,BL,BL,22,22,242,65,Navy);
        health=Label(vitals,"",13,6,222,38,21,White,true);
        Card("Health track",vitals,TL,TL,13,-48,215,4,Panel);
        healthBar=Card("Health level",vitals,TL,TL,13,-48,215,4,Teal).GetComponent<Image>();
        var ammo=Card("Loadout",play,BR,BR,-22,22,284,75,Navy);
        weapon=Label(ammo,"",14,6,260,64,20,White,true);
        clock=Label(orders,"",270,6,125,25,16,Amber,true);clock.alignment=TextAlignmentOptions.MidlineRight;
    }
    public void Deploy()
    {
        CloseSheet();play.gameObject.SetActive(true);
        lastName=lastHint=null;lastHealth=lastHostiles=lastTime=lastSlot=lastAmmo=lastCharge=int.MinValue;
    }
    public void HideHud()=>play.gameObject.SetActive(false);
    public void Status(RaidContract c,RaidTask objective,float hp,int hostiles,RaidRules.Weapon w,int slot,int ammo,float charge)
    {
        if(lastName!=c.name){lastName=c.name;contract.text=c.name.ToUpperInvariant();}
        if(lastHint!=objective.Hint || lastHostiles!=hostiles)
        {
            lastHint=objective.Hint;lastHostiles=hostiles;
            task.text=c.objective==RaidObjective.Sweep?$"{hostiles} hostiles remaining":lastHint;
        }
        int seconds=c.objective==RaidObjective.Defuse?Mathf.CeilToInt(objective.Seconds):-1;
        if(seconds!=lastTime){lastTime=seconds;clock.text=seconds<0?"":$"{seconds/60:00}:{seconds%60:00}";}
        int vitals=Mathf.CeilToInt(Mathf.Max(0,hp));
        if(vitals!=lastHealth)
        {
            lastHealth=vitals;health.text=$"VITALS    {vitals:00}";
            healthBar.rectTransform.sizeDelta=new Vector2(215*Mathf.Clamp01(hp/100),4);
        }
        int percent=charge<0?-1:Mathf.RoundToInt(charge*100);
        if(lastSlot==slot && lastAmmo==ammo && lastCharge==percent)return;
        lastSlot=slot;lastAmmo=ammo;lastCharge=percent;
        string hint=slot==2?(percent>=0?$"THROW   {percent}%":"HOLD LMB   /   THROW"):slot==3?"LMB   /   LAUNCH":"RMB   /   AIM";
        weapon.text=$"{w.label.ToUpperInvariant()}    /    {ammo:00}\n<size=65%><color=#9BC6BF>{hint}</color></size>";
    }
}
