using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// The core game. Features taught in the tutorial labs (ragdoll, trajectory forecast, weapon juice,
// Day campaign, ending) are reached only through RaidModule; with no module present this class
// plays the plain "base" version of PhysicsRaid.
public class RaidGame : MonoBehaviour, IRaidHost
{
    // Existing prefab bindings are also the font and canvas source for the field display.
    public RaidRules rules;
    public TMP_Text panel,hud,reticle;
    public Button primary,buy;
    public enum Phase { Board, Play, Result, Shop, Ending }
    public Phase Mode {get;private set;}
    public int Selected {get;private set;}
    public RaidInventory Inventory {get;private set;}
    public RaidTask Objective {get;private set;}
    public CharacterController Player {get;private set;}
    public RaidStation Station {get;private set;}
    public RaidPlan Plan {get;private set;}
    public RaidContract Contract=>contract;
    public int Remaining {get;private set;}
    public IReadOnlyList<RaidBody> Guards=>guards;
    // IRaidHost: lab modules stage their effects through these.
    public Camera Eye=>eye;
    public Transform World=>arena?arena.transform:transform;
    public RectTransform Overlay=>(RectTransform)panel.transform.parent;
    public TMP_FontAsset Font=>panel.font;
    /// The last day of a Day campaign, or the Severe contract in the base game.
    public bool FinalStage{get{var c=Campaign;return c!=null?c.IsFinal(Selected):Selected==2;}}
    static IRaidCampaign Campaign=>RaidModule.Get<IRaidCampaign>();
    readonly List<RaidBody> guards=new();
    RaidInterface display;
    GameObject arena,viewModel;
    Camera eye;
    RaidEffects effects;
    RaidBody commander;
    RaidContract contract;
    AudioSource audioBus;
    AudioClip[] sounds;
    int slot;
    float hp,pitch,fallSpeed,ready,holdStart,orbitCenter,orbitRadius,stride,fov=60;
    bool charging,parts,dirty;
    Vector3 viewRest;
    float throwRelease=-10;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        // Lab sandboxes stage their own world; every other scene gets the game.
        if(!FindAnyObjectByType<RaidGame>() && !FindAnyObjectByType<RaidSandbox>())Instantiate(Resources.Load<RaidGame>("PhysicsRaid"));
    }
    public static GameObject Shape(string label,PrimitiveType primitive,Transform parent,Vector3 position,Vector3 scale,Color color)
    {
        var obj=GameObject.CreatePrimitive(primitive);obj.name=label;obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;obj.transform.localScale=scale;
        var renderer=obj.GetComponent<Renderer>();renderer.sharedMaterial=RaidArt.Surface;RaidArt.Tint(renderer,color);
        return obj;
    }

    void Start()
    {
        Inventory=RaidProfile.Load();
        foreach(var item in new Component[]{panel,hud,buy,primary,reticle})item.gameObject.SetActive(false);
        display=new RaidInterface(panel.transform.parent,panel.font);
        audioBus=gameObject.AddComponent<AudioSource>();audioBus.playOnAwake=false;audioBus.volume=.54f;
        string[] names={"Sidearm","Carbine","Throw","Launcher","Blast","Complete","Denied","Supply"};
        sounds=new AudioClip[names.Length];
        for(int i=0;i<names.Length;i++)sounds[i]=Resources.Load<AudioClip>("RaidAudio/"+names[i]);
        if(Camera.main)Camera.main.gameObject.SetActive(false);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.012f;RenderSettings.fogColor=new Color(.60f,.70f,.72f);
        var campaign=Campaign;if(campaign!=null)Selected=campaign.Current;
        BuildSector(false);ShowBoard();
    }
    void Sound(int id,float volume=1){if(sounds[id])audioBus.PlayOneShot(sounds[id],volume);}
    void ReleaseCursor(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    int BoardCount{get{var c=Campaign;return c!=null?c.Count:3;}}
    RaidContract ContractAt(int i){var c=Campaign;return c!=null?c.Contract(i,rules):RaidContract.Get(i,rules);}
    bool Open(int i){var c=Campaign;return c==null || c.Unlocked(i);}
    public void SelectContract(int selection)
    {
        if(Mode!=Phase.Board || (uint)selection>=BoardCount || !Open(selection))return;
        Selected=selection;
        if(Campaign!=null)BuildSector(false); // preview the chosen day's layout behind the board
        ShowBoard();
    }
    void ShowBoard()
    {
        Mode=Phase.Board;ReleaseCursor();
        eye.transform.SetParent(arena.transform,true);
        if(viewModel)viewModel.SetActive(false);
        Orbit();
        var campaign=Campaign;int count=BoardCount;
        if(campaign!=null && ((uint)Selected>=count || !Open(Selected)))Selected=campaign.Current;
        var contracts=new RaidContract[count];var open=new bool[count];
        for(int i=0;i<count;i++){contracts[i]=ContractAt(i);open[i]=Open(i);}
        display.Board(campaign!=null?campaign.Site:"TIDELINE STATION",contracts,open,campaign!=null,Selected,Inventory.credits,SelectContract,Deploy);
    }
    void ReturnToBoard(){if(Campaign!=null)BuildSector(false);ShowBoard();}
    void Orbit()
    {
        var focus=new Vector3(1.7f,2.4f,orbitCenter);
        float angle=.40f+.19f*Mathf.Sin(Time.unscaledTime*.12f);
        eye.transform.position=focus+new Vector3(Mathf.Sin(angle)*orbitRadius,orbitRadius*.30f,-Mathf.Cos(angle)*orbitRadius);
        var screenRight=Vector3.Cross(Vector3.up,(focus-eye.transform.position).normalized).normalized;
        eye.transform.LookAt(focus-screenRight*orbitRadius*.21f);eye.fieldOfView=54;
    }
    void BuildSector(bool occupied)
    {
        if(arena){arena.SetActive(false);Destroy(arena);}
        arena=new GameObject("Tideline Station");arena.transform.SetParent(transform,false);
        guards.Clear();commander=null;viewModel=null;
        var campaign=Campaign;
        // A restarted or shortened campaign can leave Selected on a locked day: fix it before building.
        if(campaign!=null && ((uint)Selected>=campaign.Count || !campaign.Unlocked(Selected)))Selected=campaign.Current;
        contract=ContractAt(Selected);
        Plan=campaign!=null?campaign.Plan(Selected,rules):RaidPlan.Standard(contract,rules);
        Station=new RaidStation(arena.transform,Mathf.Max(2,Plan.rooms),panel.font,Plan.consoles);
        campaign?.Furnish(Selected,arena.transform);
        orbitCenter=(Plan.rooms+1)/2*5-5;orbitRadius=27+orbitCenter*.6f;
        Player=new GameObject("Field operator").AddComponent<CharacterController>();
        Player.enabled=false;Player.transform.SetParent(arena.transform,false);
        Player.height=1.8f;Player.radius=.30f;Player.center=Vector3.up*.9f;Player.stepOffset=.32f;
        Player.transform.position=RaidStation.Insertion;Player.gameObject.layer=2;Player.enabled=occupied;
        eye=new GameObject("Field camera").AddComponent<Camera>();
        eye.transform.SetParent(Player.transform,false);eye.transform.localPosition=Vector3.up*1.61f;
        eye.nearClipPlane=.035f;eye.farClipPlane=160;eye.tag="MainCamera";eye.gameObject.AddComponent<AudioListener>();
        var cameraData=eye.GetUniversalAdditionalCameraData();
        cameraData.renderPostProcessing=true;cameraData.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
        if(!occupied)return;
        foreach(var g in Plan.guards)
        {
            var body=new GameObject(g.commander?"Operator":"Warden").AddComponent<RaidBody>();body.transform.SetParent(arena.transform,false);
            body.transform.SetPositionAndRotation(g.spawn,Quaternion.Euler(0,g.yaw,0));
            body.commander=g.commander;
            if(g.commander)commander=body;
            body.Build(g.elite || g.commander,rules);
            body.brain=new RaidBrain(body,g.cover,g.flank);body.nextAttack=Time.time+g.delay;guards.Add(body);
        }
        Transform target=null;
        if(contract.objective==RaidObjective.Rescue)
        {
            target=new GameObject("Captive").transform;target.SetParent(arena.transform,false);
            target.position=Plan.objective;target.rotation=Quaternion.Euler(0,Plan.objectiveYaw,0);
            target.gameObject.AddComponent<RaidActor>().Build("Evacuee");
        }
        else if(contract.objective==RaidObjective.Defuse)
        {
            target=new GameObject("Relay device").transform;target.SetParent(arena.transform,false);
            target.position=Plan.objective;target.rotation=Quaternion.Euler(0,Plan.objectiveYaw,0);
            Prop("Transit case",target,new Vector3(0,.39f,0),new Vector3(.84f,.78f,.52f),new Color(.17f,.25f,.26f));
            Prop("Amber lid",target,new Vector3(0,.80f,0),new Vector3(.87f,.08f,.55f),new Color(.89f,.49f,.2f));
            Prop("Status screen",target,new Vector3(0,.62f,-.27f),new Vector3(.58f,.19f,.025f),new Color(.21f,.89f,.76f));
            for(int i=0;i<4;i++)Prop("Status bar",target,new Vector3(-.22f+i*.12f,.62f,-.29f),new Vector3(.058f,.10f,.01f),new Color(.14f,.32f,.34f));
        }
        Objective=new RaidTask(contract.objective,Plan.objective,target,Plan.timeLimit);
        effects=arena.AddComponent<RaidEffects>();effects.Prepare();
    }
    static void Prop(string name,Transform parent,Vector3 pos,Vector3 size,Color color)
    {
        var item=Shape(name,PrimitiveType.Cube,parent,pos,size,color);
        item.GetComponent<Collider>().enabled=false;
    }
    public void Deploy()
    {
        if(Mode!=Phase.Board)return;
        BuildSector(true);Inventory.IssueSidearm();slot=0;Equip();
        hp=100;Remaining=guards.Count;pitch=fallSpeed=ready=stride=0;fov=60;
        Mode=Phase.Play;display.Deploy();reticle.gameObject.SetActive(true);
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        RaidModule.Send(m=>m.OnDeploy(this));
        Objective.Tick(Player.transform.position,eye.transform.position,false,Remaining,0);
        display.Status(contract,Objective,hp,Remaining,rules.weapons[slot],slot,Inventory.ammo[slot],-1);
    }
    void Equip()
    {
        if(viewModel){viewModel.SetActive(false);Destroy(viewModel);}
        charging=false;throwRelease=-10;RaidModule.Get<IRaidForecast>()?.Hide();
        viewModel=RaidArt.Weapon(slot,eye.transform,Inventory);
        viewRest=slot switch {0=>new Vector3(.145f,-.142f,.40f),1=>new Vector3(.17f,-.16f,.51f),2=>new Vector3(.155f,-.145f,.37f),_=>new Vector3(.194f,-.148f,.48f)};
        viewModel.transform.localPosition=viewRest;
    }
    void Update()
    {
        if(Mode==Phase.Board){Orbit();return;}
        if(Mode!=Phase.Play)return;
        var keys=Keyboard.current;var mouse=Mouse.current;
        if(keys==null || mouse==null)return;
        if(keys.escapeKey.wasPressedThisFrame){Finish(false,"The operator withdrew from the station.");return;}
#if UNITY_EDITOR
        // Editor-only tutorial shortcut: complete the current mission at once to check Day progress and the ending.
        if(keys.f9Key.wasPressedThisFrame){Finish(true,"Mission completed with the editor shortcut (F9).");return;}
#endif
        var feel=RaidModule.Feel(Time.deltaTime);
        Vector2 look=mouse.delta.ReadValue()*.12f*(eye.fieldOfView/60f);
        Player.transform.Rotate(0,look.x,0);pitch=Mathf.Clamp(pitch-look.y,-82,82);
        eye.transform.localRotation=Quaternion.Euler(pitch-feel.kick+feel.shake.x,feel.shake.y,feel.shake.z);
        Vector3 move=new((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),0,(keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
        fallSpeed=Player.isGrounded?-2:fallSpeed-20*Time.deltaTime;
        Player.Move((Player.transform.TransformDirection(move.normalized)*5+Vector3.up*fallSpeed)*Time.deltaTime);
        int selected=keys.digit1Key.wasPressedThisFrame?0:keys.digit2Key.wasPressedThisFrame?1:keys.digit3Key.wasPressedThisFrame?2:keys.digit4Key.wasPressedThisFrame?3:slot;
        if(selected!=slot){slot=selected;Equip();}
        bool ads=slot<2 && mouse.rightButton.isPressed;
        fov=Mathf.MoveTowards(fov,ads?(Inventory.Has(slot,RaidPart.Optic)?32:52):60,Time.deltaTime*140);
        eye.fieldOfView=fov+feel.fov;
        if(move.sqrMagnitude>0)stride+=Time.deltaTime*10;
        Vector3 sway=move.sqrMagnitude>0?new Vector3(Mathf.Sin(stride)*.008f,Mathf.Cos(stride*2)*.004f,0):Vector3.zero;
        Vector3 pose=ads?new Vector3(0,Inventory.Has(slot,RaidPart.Optic)?-.078f:-.055f,viewRest.z):viewRest+sway;
        float windup=charging?RaidFlight.Charge(Time.time-holdStart):0;
        float release=Mathf.Clamp01(1-(Time.time-throwRelease)/.32f);
        pose+=new Vector3(windup*.028f,windup*.043f+release*.064f,-windup*.055f+release*.12f);
        viewModel.transform.localRotation=Quaternion.Euler(-feel.kick*2-windup*19+release*28+feel.viewEuler.x,(ads?0:-4)+feel.viewEuler.y,(ads?0:-3-windup*12)+feel.viewEuler.z);
        viewModel.transform.localPosition=Vector3.Lerp(viewModel.transform.localPosition,pose+feel.viewOffset,1-Mathf.Exp(-Time.deltaTime*19));
        var w=rules.weapons[slot];
        bool trigger=false;
        float charge=-1;
        if(w.delivery==RaidRules.Delivery.Lob)
        {
            if(mouse.leftButton.wasPressedThisFrame && Time.time>=ready && Inventory.ammo[slot]>0){holdStart=Time.time;charging=true;}
            if(charging)
            {
                charge=RaidFlight.Charge(Time.time-holdStart);
                if(mouse.leftButton.wasReleasedThisFrame){trigger=true;charging=false;throwRelease=Time.time;}
            }
        }
        else trigger=Time.time>=ready && (w.delivery==RaidRules.Delivery.Automatic?mouse.leftButton.isPressed:mouse.leftButton.wasPressedThisFrame);
        var forecast=RaidModule.Get<IRaidForecast>();
        if(forecast!=null)
        {
            if(charging || slot==3)forecast.Show(this,Flight(slot==2,Mathf.Max(0,charge)),w.radius);
            else forecast.Hide();
        }
        if(trigger)Fire(w,Mathf.Max(0,charge));
        reticle.gameObject.SetActive(slot!=3 || forecast==null);reticle.rectTransform.localScale=Vector3.one*(1+feel.bloom);
        TickGuards();
        Objective.Tick(Player.transform.position,eye.transform.position,keys.eKey.isPressed,Remaining,Time.deltaTime);
        display.Status(contract,Objective,hp,Remaining,w,slot,Inventory.ammo[slot],charge);
        if(hp<=0 || Player.transform.position.y<-5)Finish(false,"The field operator was lost.");
        else if(Objective.Expired)Finish(false,"The device timer expired.");
        else if(Objective.Complete)Finish(true,contract.objective switch {
            RaidObjective.Rescue=>"The captive reached the extraction zone.",RaidObjective.Defuse=>"The station device was disarmed.",_=>"Both floors have been secured."});
    }
    void TickGuards()
    {
        foreach(var guard in guards)if(guard.health>0)guard.brain.Observe(eye.transform.position,Player,rules);
        RaidBrain report=null;
        if(commander && commander.health>0)
            foreach(var guard in guards)if(guard.health>0 && guard.brain.Visible){report=guard.brain;break;}
        foreach(var guard in guards)
        {
            if(guard.health<=0)continue;
            if(guard.brain.Visible)guard.Face(eye.transform.position);
            if(!guard.brain.Tick(rules,Player,report))continue;
            Vector3 source=guard.chest.position+Vector3.up*.2f;
            effects.Trace(source,eye.transform.position,new Color(1,.48f,.25f));
            float damage=guard.elite?15:8;
            Sound(1,.25f);hp-=damage;
            RaidModule.Send(m=>m.OnHurt(this,damage,source));
        }
    }
    RaidFlight Flight(bool lob,float charge)=>RaidFlight.Launch(eye.transform.position,eye.transform.forward,lob,charge);
    void Fire(RaidRules.Weapon w,float charge)
    {
        ready=Time.time+w.interval;
        if(!Inventory.Use(slot)){Sound(6,.24f);return;}
        dirty=true;Sound(slot);
        Vector3 dir=eye.transform.forward,start=eye.transform.position,muzzle=viewModel.transform.position+dir*.18f;
        float power=w.damage*(1+.15f*Inventory.power);
        var shot=new RaidFire(slot,w,muzzle,dir,Inventory.Has(slot,RaidPart.Brake));
        RaidModule.Send(m=>m.OnFire(this,shot));
        if(w.radius<=0)
        {
            Vector3 end=start+dir*70;
            if(Physics.Raycast(start,dir,out var hit,70,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                end=hit.point;
                var body=hit.collider.GetComponentInParent<RaidBody>();
                bool killed=Hurt(body,power,end,dir*w.impulse);
                if(hit.rigidbody && !hit.rigidbody.isKinematic)hit.rigidbody.AddForceAtPosition(dir*w.impulse,end,ForceMode.Impulse);
                var impact=new RaidImpact(slot,end,hit.normal,dir,hit.collider,body,killed);
                RaidModule.Send(m=>m.OnImpact(this,impact));
            }
            effects.Trace(muzzle,end,w.tint);return;
        }
        bool lob=w.delivery==RaidRules.Delivery.Lob;
        GameObject projectile;
        if(lob)projectile=RaidArt.Model("Canister",arena.transform);
        else
        {
            projectile=Shape("Rocket",PrimitiveType.Capsule,arena.transform,start,new Vector3(.09f,.16f,.09f),new Color(.81f,.62f,.36f));
            projectile.GetComponent<Collider>().enabled=false;projectile.transform.up=dir;
        }
        projectile.AddComponent<RaidShot>().Launch(Flight(lob,charge),point=>Blast(point,w,power));
    }
    bool Hurt(RaidBody guard,float power,Vector3 point,Vector3 push)
    {
        if(!guard || guard.health<=0)return false;
        guard.health-=power;
        if(guard.health>0)return false;
        Remaining--;guard.Fall(point,push);
        RaidModule.Send(m=>m.OnKill(this,guard,point));
        return true;
    }
    public void Blast(Vector3 center,RaidRules.Weapon w,float power)
    {
        if(Mode!=Phase.Play)return;
        Sound(4);
        effects.Blast(center,w.radius);
        RaidModule.Send(m=>m.OnBlast(this,center,w.radius));
        foreach(var guard in guards)
        {
            Vector3 delta=guard.chest.position-center;
            if(delta.magnitude<w.radius)Hurt(guard,power*(1-.5f*delta.magnitude/w.radius),guard.chest.position,(delta.normalized+Vector3.up*.35f)*w.impulse);
        }
        foreach(var c in Physics.OverlapSphere(center,w.radius))
            if(c.attachedRigidbody && !c.attachedRigidbody.isKinematic)c.attachedRigidbody.AddExplosionForce(w.impulse,center,w.radius,.8f,ForceMode.Impulse);
    }
    void Finish(bool won,string reason)
    {
        if(Mode!=Phase.Play)return;
        Mode=Phase.Result;charging=false;RaidModule.Get<IRaidForecast>()?.Hide();viewModel.SetActive(false);reticle.gameObject.SetActive(false);
        ReleaseCursor();
        bool final=won && FinalStage;
        if(won)Inventory.credits+=contract.reward;
        Save();Sound(won?5:6);
        var outcome=new RaidOutcome(won,final,won?contract.reward:0,reason);
        RaidModule.Send(m=>m.OnFinish(this,outcome));
        var campaign=Campaign;
        if(won && campaign!=null){campaign.Complete(Selected);Selected=campaign.Current;}
        var ending=final?RaidModule.Get<IRaidEnding>():null;
        if(ending!=null)
        {
            Mode=Phase.Ending;display.HideHud();
            ending.Play(this,outcome,()=>{
                if(Mode!=Phase.Ending)return;
                Mode=Phase.Result;display.Result(true,reason,outcome.reward,Inventory.credits,OpenShop);});
            return;
        }
        display.Result(won,reason,outcome.reward,Inventory.credits,OpenShop);
    }
    void OpenShop(){Mode=Phase.Shop;parts=false;DrawShop();}
    void DrawShop()
    {
        display.Shop(Inventory,rules,parts,()=>{parts=!parts;DrawShop();},
            i=>Purchase(Inventory.BuyAmmo(i)),(s,p)=>Purchase(Inventory.Fit(s,p)),
            ()=>Purchase(Inventory.Upgrade(rules.upgradePrice)),ReturnToBoard);
    }
    void Purchase(bool success){if(success){Save();Sound(7,.6f);}DrawShop();}
    void Save(){RaidProfile.Save(Inventory);dirty=false;}
    void OnApplicationFocus(bool focus)
    {
        if(!focus){charging=false;if(dirty)Save();}
    }
    void OnApplicationQuit(){if(dirty)Save();}
    void OnDestroy(){if(Mode==Phase.Play || Mode==Phase.Ending)ReleaseCursor();}
}
