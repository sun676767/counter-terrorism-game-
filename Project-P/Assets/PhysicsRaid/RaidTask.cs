using System.Collections.Generic;
using UnityEngine;

// The escort follows the path actually traversed by the player, including both stair landings.
public sealed class RaidTask
{
    public const float DisarmSeconds=3f, TimeLimit=150f;
    readonly RaidObjective kind;
    readonly Transform actor;
    readonly Vector3 target;
    readonly Queue<Vector3> trail=new();
    Vector3 lastPoint;
    public bool Freed {get;private set;}
    public bool Complete {get;private set;}
    public float Progress {get;private set;}
    public float Seconds {get;private set;}=TimeLimit;
    public bool Expired=>kind==RaidObjective.Defuse && Seconds<=0;
    public string Hint {get;private set;}
    public RaidTask(RaidObjective kind,Vector3 target,Transform actor,float timeLimit=TimeLimit)
    {
        this.kind=kind;this.target=target;this.actor=actor;Seconds=timeLimit;
    }

    public void Tick(Vector3 feet,Vector3 eye,bool interact,int hostiles,float dt)
    {
        if(Complete || Expired)return;
        if(kind==RaidObjective.Sweep){Complete=hostiles==0; Hint="Clear both floors";return;}
        if(kind==RaidObjective.Defuse)
        {
            Seconds=Mathf.Max(0,Seconds-dt);
            if(Expired)return;
        }
        if(Freed)
        {
            if(Vector3.Distance(lastPoint,feet)>.32f)
            {
                trail.Enqueue(feet);lastPoint=feet;
            }
            float budget=dt*5.5f;
            while(trail.Count>0 && budget>0)
            {
                var next=trail.Peek();var to=next-actor.position;
                if(trail.Count==1 && to.magnitude<.55f)break;
                Vector3 flat=Vector3.ProjectOnPlane(to,Vector3.up);
                if(flat.sqrMagnitude>.001f)actor.rotation=Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(flat),dt*360);
                float step=Mathf.Min(to.magnitude,budget);
                actor.position=Vector3.MoveTowards(actor.position,next,step);budget-=step;
                if((actor.position-next).sqrMagnitude<.0001f)trail.Dequeue();
            }
            Complete=Vector3.Distance(RaidStation.Extraction,actor.position)<2.4f && Vector3.Distance(RaidStation.Extraction,feet)<2.8f;
            Hint="Escort to the striped entry zone";return;
        }

        Vector3 contact=target+Vector3.up*.97f;
        bool close=Vector3.Distance(eye,contact)<2.35f &&
            !Physics.Linecast(eye,contact,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(kind==RaidObjective.Rescue)
        {
            Hint=close?"[E]  Free captive":"Find the captive  /  Level 02";
            if(close && interact){Freed=true;lastPoint=feet;trail.Enqueue(feet);}
        }
        else
        {
            Progress=close && interact?Mathf.Min(DisarmSeconds,Progress+dt):0;
            Hint=close?(Progress>0?$"Disarming   {Progress/DisarmSeconds:0%}":"Hold [E]  Disarm"):"Reach the device  /  Level 02";
            Complete=Progress>=DisarmSeconds;
        }
    }
}
