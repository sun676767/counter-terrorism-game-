using System.Collections.Generic;
using UnityEngine;

// RaidRagdollModule.Rig() 가 경비병에게 붙이는 기록용 컴포넌트: 만든 강체와 캡슐 목록.
public sealed class RaidRagdollRig : MonoBehaviour
{
    public readonly List<Rigidbody> parts = new();
    public readonly List<CapsuleCollider> volumes = new();
    public Rigidbody chest;
}
