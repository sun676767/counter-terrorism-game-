using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public static class RaidArt
{
    static Material surface;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    public static Material Surface => surface ? surface : surface = Resources.Load<Material>("RaidSurface");
    public static void Tint(Renderer renderer, Color color)
    {
        var block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        block.SetColor(BaseColor,color); renderer.SetPropertyBlock(block);
    }

    public static GameObject Model(string name, Transform parent)
    {
        var model = Object.Instantiate(Resources.Load<GameObject>("RaidModels/"+name),parent,false);
        model.name=name;
        return model;
    }

    public static GameObject Weapon(int slot, Transform parent, RaidInventory inventory)
    {
        string[] names={"Sidearm","Carbine","Canister","Launcher"};
        var holder=new GameObject(names[slot]+" assembly");
        holder.transform.SetParent(parent,false);
        Model(names[slot], holder.transform);
        var glove=Model("FieldGlove",holder.transform);
        glove.transform.localPosition=slot switch {
            0=>new Vector3(0,-.080f,-.012f),1=>new Vector3(0,-.078f,-.055f),
            2=>new Vector3(.008f,-.016f,-.032f),_=>new Vector3(0,-.104f,0)};
        if (inventory.Has(slot,RaidPart.Optic))
            Model("Optic",holder.transform).transform.localPosition=new Vector3(0,slot==0?.026f:.049f,slot==0?.047f:-.04f);
        if (inventory.Has(slot,RaidPart.Brake))
            Model("Brake",holder.transform).transform.localPosition=new Vector3(0,.007f,slot==0?.18f:.405f);
        return holder;
    }
}

public sealed class RaidActor : MonoBehaviour
{
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    Vector3 previous;
    float gait;
    public Transform Skeleton { get; private set; }
    public void Build(string modelName)
    {
        var model=RaidArt.Model(modelName,transform);
        Skeleton=model.transform;
        var animator=model.GetComponent<Animator>();
        if(!animator) animator=model.AddComponent<Animator>();
        animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var clips=Resources.LoadAll<AnimationClip>("RaidModels/"+modelName);
        AnimationClip idle=System.Array.Find(clips,c=>c.name=="Idle");
        AnimationClip walk=System.Array.Find(clips,c=>c.name=="Walk");
        if(!idle || !walk) throw new System.InvalidOperationException("Missing locomotion clips on "+modelName);
        graph=PlayableGraph.Create(modelName+" locomotion");
        mixer=AnimationMixerPlayable.Create(graph,2);
        var idlePlayer=AnimationClipPlayable.Create(graph,idle);
        idlePlayer.SetTime(Mathf.Repeat(transform.position.x*.31f,1)*idle.length);
        graph.Connect(idlePlayer,0,mixer,0);
        graph.Connect(AnimationClipPlayable.Create(graph,walk),0,mixer,1);
        mixer.SetInputWeight(0,1);
        AnimationPlayableOutput.Create(graph,"Pose",animator).SetSourcePlayable(mixer);
        graph.Play();graph.Evaluate(0);
        previous=transform.position;
    }
    void Update()
    {
        if(!graph.IsValid())return;
        float speed=(transform.position-previous).magnitude/Mathf.Max(.001f,Time.deltaTime);
        previous=transform.position;
        gait=Mathf.MoveTowards(gait,Mathf.Clamp01(speed/1.6f),Time.deltaTime*5);
        mixer.SetInputWeight(0,1-gait);mixer.SetInputWeight(1,gait);
    }
    public void StopPose()
    {
        if(graph.IsValid())graph.Destroy();
        if(Skeleton && Skeleton.TryGetComponent<Animator>(out var animator))animator.enabled=false;
    }
    void OnDestroy(){if(graph.IsValid())graph.Destroy();}
}
