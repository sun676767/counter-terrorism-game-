using System;
using TMPro;
using UnityEngine;

// Seams between the core game and the tutorial lab modules.
// The core never names a lab type: it asks RaidModule.Get<T>() for a service,
// broadcasts moments with RaidModule.Send(...), and keeps its plain base
// behaviour whenever nothing answers.

/// Anything that can stage the game's moments: the real RaidGame or a lab sandbox.
public interface IRaidHost
{
    Camera Eye { get; }
    Transform World { get; }
    RectTransform Overlay { get; }
    TMP_FontAsset Font { get; }
}

/// Offsets that modules add on top of the core camera and view-model pose every frame.
public struct RaidFeel
{
    public float kick;          // upward camera pitch in degrees (recoil)
    public Vector3 shake;       // camera euler offset in degrees
    public Vector3 viewOffset;  // view-model local offset in metres
    public Vector3 viewEuler;   // view-model local euler offset in degrees
    public float fov;           // field-of-view offset in degrees
    public float bloom;         // reticle scale offset
}

public readonly struct RaidFire
{
    public readonly int slot;
    public readonly RaidRules.Weapon weapon;
    public readonly Vector3 muzzle, direction;
    public readonly bool brake;
    public RaidFire(int slot, RaidRules.Weapon weapon, Vector3 muzzle, Vector3 direction, bool brake)
    { this.slot = slot; this.weapon = weapon; this.muzzle = muzzle; this.direction = direction; this.brake = brake; }
}

/// A hitscan round meeting a surface. body is null when the round hit the station.
public readonly struct RaidImpact
{
    public readonly int slot;
    public readonly Vector3 point, normal, direction;
    public readonly Collider collider;
    public readonly RaidBody body;
    public readonly bool killed;
    public RaidImpact(int slot, Vector3 point, Vector3 normal, Vector3 direction, Collider collider, RaidBody body, bool killed)
    { this.slot = slot; this.point = point; this.normal = normal; this.direction = direction; this.collider = collider; this.body = body; this.killed = killed; }
}

public readonly struct RaidOutcome
{
    public readonly bool won, final;
    public readonly int reward;
    public readonly string reason;
    public RaidOutcome(bool won, bool final, int reward, string reason)
    { this.won = won; this.final = final; this.reward = reward; this.reason = reason; }
}

/// Lab 1. Without it a fallen guard topples as one rigid plank.
public interface IRaidRagdoll
{
    void Rig(RaidBody body);
    bool Fall(RaidBody body, Vector3 point, Vector3 impulse);
}

/// Lab 1. Without it the grenade and launcher fire blind.
public interface IRaidForecast
{
    void Show(IRaidHost host, RaidFlight launch, float blastRadius);
    void Hide();
}

/// Lab 3. Without it the board offers the three fixed contracts built from RaidRules.stages.
public interface IRaidCampaign
{
    int Count { get; }
    int Current { get; }
    string Site { get; }
    bool Unlocked(int index);
    bool IsFinal(int index);
    RaidContract Contract(int index, RaidRules rules);
    RaidPlan Plan(int index, RaidRules rules);
    void Furnish(int index, Transform arena);
    void Complete(int index);
    void Restart();
}

/// Lab 4. Without it clearing the final stage shows the ordinary after-action sheet.
public interface IRaidEnding
{
    bool Playing { get; }
    void Play(IRaidHost host, RaidOutcome outcome, Action done);
}
