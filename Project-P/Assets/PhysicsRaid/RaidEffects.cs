using UnityEngine;

// Prewarm the short-lived visuals once per deployment. Shots can overlap independently.
public sealed class RaidEffects : MonoBehaviour
{
    struct Effect
    {
        public Transform model;
        public float until, duration, radius;
    }
    readonly Effect[] traces=new Effect[16], blasts=new Effect[6];
    int nextTrace,nextBlast;
    void Create(Effect[] pool,string label,PrimitiveType geometry,Color color)
    {
        for(int i=0;i<pool.Length;i++)
        {
            var item=RaidGame.Shape(label,geometry,transform,Vector3.zero,Vector3.one,color);
            item.GetComponent<Collider>().enabled=false;item.SetActive(false);pool[i].model=item.transform;
        }
    }
    public void Prepare()
    {
        Create(traces,"Tracer",PrimitiveType.Cube,Color.white);
        Create(blasts,"Blast",PrimitiveType.Sphere,new Color(1,.63f,.23f));
    }
    public void Trace(Vector3 start,Vector3 end,Color color)
    {
        Vector3 delta=end-start;if(delta.sqrMagnitude<.001f)return;
        ref var effect=ref traces[nextTrace];nextTrace=(nextTrace+1)%traces.Length;
        var t=effect.model;t.SetPositionAndRotation((start+end)*.5f,Quaternion.LookRotation(delta));
        t.localScale=new Vector3(.018f,.018f,delta.magnitude);
        RaidArt.Tint(t.GetComponent<Renderer>(),color);
        effect.until=Time.time+.052f;t.gameObject.SetActive(true);
    }
    public void Blast(Vector3 position,float radius)
    {
        ref var effect=ref blasts[nextBlast];nextBlast=(nextBlast+1)%blasts.Length;
        effect.duration=.16f;effect.until=Time.time+effect.duration;effect.radius=radius;
        var t=effect.model;t.position=position;t.localScale=Vector3.one*.14f;t.gameObject.SetActive(true);
    }
    void LateUpdate()
    {
        for(int i=0;i<traces.Length;i++)
            if(traces[i].model.gameObject.activeSelf && Time.time>=traces[i].until)traces[i].model.gameObject.SetActive(false);
        for(int i=0;i<blasts.Length;i++)
        {
            var effect=blasts[i];var t=effect.model;
            if(!t.gameObject.activeSelf)continue;
            float life=(effect.until-Time.time)/effect.duration;
            if(life<=0){t.gameObject.SetActive(false);continue;}
            t.localScale=Vector3.one*(.14f+Mathf.Sin(Mathf.PI*life)*effect.radius*.45f);
        }
    }
}
