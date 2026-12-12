using System;
using System.Collections.Generic;
using UnityEngine;

// Base class for every tutorial lab module. An enabled module registers itself, so dropping
// its GameObject into a scene (or loading its lab scene additively) is all it takes to plug in.
public abstract class RaidModule : MonoBehaviour
{
    static readonly List<RaidModule> live = new();
    public static IReadOnlyList<RaidModule> Live => live;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearRegistry() => live.Clear();

    /// The most recently enabled module that offers service T, or null.
    public static T Get<T>() where T : class
    {
        for (int i = live.Count - 1; i >= 0; i--)
            if (live[i] is T found) return found;
        return null;
    }

    /// Calls one notification hook on every live module.
    public static void Send(Action<RaidModule> hook)
    {
        for (int i = live.Count - 1; i >= 0; i--)
            if (i < live.Count) hook(live[i]);
    }

    /// Sums every module's camera and view-model contribution for this frame.
    public static RaidFeel Feel(float dt)
    {
        var feel = new RaidFeel();
        for (int i = 0; i < live.Count; i++) live[i].AddFeel(ref feel, dt);
        return feel;
    }

    protected virtual void OnEnable() { if (!live.Contains(this)) live.Add(this); }
    protected virtual void OnDisable() { live.Remove(this); }

    public virtual void OnDeploy(IRaidHost host) { }
    public virtual void OnFire(IRaidHost host, RaidFire shot) { }
    public virtual void OnImpact(IRaidHost host, RaidImpact hit) { }
    public virtual void OnKill(IRaidHost host, RaidBody body, Vector3 point) { }
    public virtual void OnBlast(IRaidHost host, Vector3 center, float radius) { }
    public virtual void OnHurt(IRaidHost host, float damage, Vector3 source) { }
    public virtual void OnFinish(IRaidHost host, RaidOutcome outcome) { }
    public virtual void AddFeel(ref RaidFeel feel, float dt) { }
}
