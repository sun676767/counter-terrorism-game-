using System;
using UnityEngine;

// The live projectile and any forecast advance the same swept sphere in game-space units.
public struct RaidFlight
{
    public const float Step = 1f/60f;
    public const float Radius = .105f;
    public Vector3 position,velocity,normal;
    public float age;
    public bool lob,done,contact;
    public static float Charge(float seconds) => Mathf.Clamp01(seconds / 1.25f);
    public static RaidFlight Launch(Vector3 origin,Vector3 direction,bool lob,float charge)
    {
        return new RaidFlight {position=origin,lob=lob,
            velocity=direction.normalized*(lob?Mathf.Lerp(6,19,Mathf.Clamp01(charge)):29)
                +(lob?Vector3.up*3:Vector3.zero)};
    }
    public void Tick()
    {
        if(done)return;
        if(lob)velocity+=Physics.gravity*Step;
        Advance(Step);
    }
    public void PredictRocket()
    {
        // A straight flight needs just one sweep against the current scene.
        if(!lob && !done)Advance(3f-age);
    }
    void Advance(float seconds)
    {
        Vector3 delta=velocity*seconds;
        float distance=delta.magnitude;
        if(distance>.00001f && Physics.SphereCast(position,Radius,delta/distance,out var hit,distance,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            position+=delta.normalized*hit.distance+hit.normal*.002f;
            contact=true;normal=hit.normal;
            if(lob)velocity=Vector3.Reflect(velocity,hit.normal)*.41f;
            else done=true;
        }
        else position+=delta;
        age+=seconds;
        if(age+1e-5f>=(lob?1.45f:3f))done=true;
    }
}

public class RaidShot : MonoBehaviour
{
    RaidFlight flight;
    Action<Vector3> detonate;
    float accumulator;
    public void Launch(RaidFlight initial,Action<Vector3> onDetonate)
    {
        flight=initial;detonate=onDetonate;
        transform.position=flight.position;
    }
    void Update()
    {
        accumulator+=Time.deltaTime;
        while(accumulator>=RaidFlight.Step && !flight.done)
        {
            flight.Tick();accumulator-=RaidFlight.Step;
        }
        transform.position=flight.position;
        if(flight.done)
        {
            detonate?.Invoke(flight.position);
            Destroy(gameObject);
        }
    }
}
