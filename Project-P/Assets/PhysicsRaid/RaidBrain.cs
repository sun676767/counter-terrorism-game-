using UnityEngine;

// The small action graph is acyclic: move (optional), aim (optional), fire.
// Enumerating complete applicable paths gives the least total cost.
public sealed class RaidBrain
{
    enum Action { Wait, Move, Aim, Fire }
    readonly RaidBody body;
    readonly Vector3[] posts;
    readonly RaycastHit[] hits=new RaycastHit[32];
    Vector3 contact, destination;
    float lastSeen=float.NegativeInfinity, aimProgress, nextDecision;
    Action action;
    public bool Visible {get; private set;}

    public RaidBrain(RaidBody guard,Vector3 cover,Vector3 window)
    {
        body=guard;
        posts=new[]{cover,window};
    }

    bool Clear(Vector3 origin,Vector3 target,CharacterController player)
    {
        Vector3 delta=target-origin;
        int count=Physics.RaycastNonAlloc(origin,delta.normalized,hits,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(count==hits.Length)return false;
        for(int i=0;i<count;i++)
        {
            var c=hits[i].collider;
            if(c!=player && !c.transform.IsChildOf(body.transform))return false;
        }
        return true;
    }

    public void Observe(Vector3 playerEye,CharacterController player,RaidRules rules)
    {
        Vector3 head=body.chest.position+Vector3.up*.24f;
        Visible=(playerEye-head).sqrMagnitude<=18*18 && Clear(head,playerEye,player);
        if(Visible){contact=playerEye;lastSeen=Time.time;}
    }

    public bool Tick(RaidRules rules,CharacterController player,RaidBrain report)
    {
        if(body.elite)
        {
            if(Time.time-lastSeen>rules.sightMemory){aimProgress=0;action=Action.Wait;return false;}
            if(Time.time>=nextDecision)
            {
                Plan(rules,player);
                nextDecision=Time.time+.12f;
            }
            if(action==Action.Move){aimProgress=0;Walk(rules);return false;}
            if(!Visible){aimProgress=0;return false;}
            if(action==Action.Aim){aimProgress+=Time.deltaTime;return false;}
            if(action!=Action.Fire)return false;
        }
        else
        {
            if(report!=null)
            {
                // Orders select distinct authored stations in each guard's own room.
                bool sideContact=Mathf.Abs(report.contact.x)>5;
                destination=posts[sideContact?1:0];
                Walk(rules);
            }
            if(!Visible)return false;
        }
        if(Time.time<body.nextAttack)return false;
        body.nextAttack=Time.time+rules.attackInterval;
        aimProgress=0;
        nextDecision=0;
        return true;
    }

    void Plan(RaidRules rules,CharacterController player)
    {
        float best=float.PositiveInfinity;
        action=Action.Wait;
        Vector3 here=body.transform.position;
        for(int i=-1;i<posts.Length;i++)
        {
            Vector3 point=i<0?here:posts[i];
            float travel=Vector3.Distance(here,point);
            bool move=travel>.08f;
            Vector3 origin=point+(body.chest.position-here)+Vector3.up*.24f;
            if((contact-origin).sqrMagnitude>18*18)continue;
            if(move){
                if(!Clear(here+Vector3.up*.65f,point+Vector3.up*.65f,player) || !Clear(origin,contact,player))continue;
            }else if(!Visible)continue;
            float travelCost=travel/Mathf.Max(.1f,rules.guardSpeed);
            float aimLeft=Mathf.Max(0,rules.aimTime-(move?0:aimProgress));
            bool aim=aimLeft+rules.aimedShotCost<rules.snapshotCost;
            float cost=travelCost+(aim?aimLeft+rules.aimedShotCost:rules.snapshotCost);
            if(cost>=best)continue;
            best=cost;
            destination=point;
            action=move?Action.Move:aim && aimLeft>0?Action.Aim:Action.Fire;
        }
    }

    void Walk(RaidRules rules)
    {
        body.transform.position=Vector3.MoveTowards(body.transform.position,destination,rules.guardSpeed*Time.deltaTime);
    }
}
