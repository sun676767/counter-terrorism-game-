using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RaidBody : MonoBehaviour
{
    public float health, nextAttack;
    public bool elite, commander;
    public RaidBrain brain;
    public Transform chest;
    public bool Down {get;private set;}
    /// The base hit volume. Lab 1's ragdoll swaps it for one capsule per bone.
    public CapsuleCollider Hull {get;private set;}
    public Transform Skeleton=>actor.Skeleton;
    readonly Dictionary<string,Transform> bones=new();
    RaidActor actor;

    public void Build(bool veteran,RaidRules rules)
    {
        elite=veteran;health=veteran?rules.eliteHealth:rules.guardHealth;
        actor=gameObject.AddComponent<RaidActor>();actor.Build("Warden");
        foreach(var t in actor.Skeleton.GetComponentsInChildren<Transform>())bones[t.name]=t;
        chest=bones["Chest"];
        Hull=gameObject.AddComponent<CapsuleCollider>();
        Hull.center=Vector3.up*.9f;Hull.height=1.8f;Hull.radius=.3f;
        if(elite)
        {
            var badge=RaidGame.Shape("Rank tab",PrimitiveType.Cube,transform,new Vector3(.13f,1.34f,.17f),new Vector3(.081f,.06f,.018f),commander?new Color(.90f,.46f,.17f):Color.yellow);
            badge.GetComponent<Collider>().enabled=false;badge.transform.SetParent(chest,true);
        }
        RaidModule.Get<IRaidRagdoll>()?.Rig(this);
    }

    public Transform Bone(string name)=>bones.TryGetValue(name,out var bone)?bone:null;

    public void Face(Vector3 target)
    {
        var direction=Vector3.ProjectOnPlane(target-transform.position,Vector3.up);
        if(direction.sqrMagnitude>.02f)
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),Time.deltaTime*200);
    }

    public void Fall(Vector3 point,Vector3 push)
    {
        if(Down)return;
        Down=true;actor.StopPose();
        var ragdoll=RaidModule.Get<IRaidRagdoll>();
        if(ragdoll!=null && ragdoll.Fall(this,point,push))return;
        Hull.enabled=false;StartCoroutine(Topple(push));
    }

    // Base fallback: the frozen pose pivots on its feet like a uniform rod hinged at the floor,
    // whose angle obeys  theta'' = (3g / 2L) sin(theta).
    IEnumerator Topple(Vector3 push)
    {
        Vector3 away=Vector3.ProjectOnPlane(push,Vector3.up);
        if(away.sqrMagnitude<1e-4f)away=-transform.forward;
        Vector3 axis=Vector3.Cross(Vector3.up,away.normalized),pivot=transform.position;
        const float Rate=3*9.81f/(2*1.8f);
        float angle=0,speed=.4f;
        while(angle<Mathf.PI*.5f)
        {
            speed+=Rate*Mathf.Sin(angle+.06f)*Time.deltaTime;
            float step=Mathf.Min(speed*Time.deltaTime,Mathf.PI*.5f-angle);
            transform.RotateAround(pivot,axis,step*Mathf.Rad2Deg);angle+=step;
            yield return null;
        }
    }
}
