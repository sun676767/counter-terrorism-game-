using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 1-A · 랩돌 (Ragdoll)
// 애니메이션이 움직이던 뼈대를 "관절로 이어진 강체 묶음"으로 바꾼다.
//   STEP 1  뼈와 자식 뼈 사이에 캡슐 콜라이더를 세운다  (중점 · 방향 · 길이)
//   STEP 2  뼈마다 Rigidbody 를 달고 질량을 나눈다      (가슴 8 / 골반 6 / 팔다리 2 kg)
//   STEP 3  CharacterJoint 로 부모 뼈에 잇고 회전 한계를 준다 (twist / swing)
//   STEP 4  쓰러질 때 isKinematic 을 끄고 맞은 지점에 충격량을 준다
// 이 모듈이 없으면 RaidBody 는 통짜 판자처럼 넘어진다 (RaidBody.Topple).
// ─────────────────────────────────────────────────────────────────────────────
public sealed class RaidRagdollModule : RaidModule, IRaidRagdoll
{
    [Header("STEP 2 · Mass (kg)")]
    public float chestMass = 8;
    public float pelvisMass = 6;
    public float limbMass = 2;

    [Header("STEP 3 · Joint limits (deg)")]
    [Range(0, 90)] public float twist = 27;
    [Range(0, 90)] public float swing1 = 40;
    [Range(0, 90)] public float swing2 = 30;
    public bool projection = true;

    [Header("STEP 4 · Impact")]
    [Tooltip("게임이 넘겨준 충격량(impulse)에 곱하는 배율")]
    public float impulseScale = 1;

    public void Rig(RaidBody body)
    {
        if (body.GetComponent<RaidRagdollRig>()) return;
        var rig = body.gameObject.AddComponent<RaidRagdollRig>();
        // 골반이 뿌리(root). 모든 관절은 결국 골반으로 이어진다.
        var hips = Segment(rig, body, "Pelvis", "Chest", .16f, null);
        var chest = Segment(rig, body, "Chest", "Head", .19f, hips);
        Segment(rig, body, "Head", null, .125f, chest, .28f);
        foreach (string side in new[] { "L", "R" })
        {
            var thigh = Segment(rig, body, "Thigh" + side, "Shin" + side, .092f, hips);
            Segment(rig, body, "Shin" + side, null, .079f, thigh, -.34f);
            var arm = Segment(rig, body, "Arm" + side, "Fore" + side, .075f, chest);
            Segment(rig, body, "Fore" + side, null, .07f, arm, .12f);
        }
        rig.chest = chest;
        body.Hull.enabled = false; // 기본 캡슐 1개 → 뼈마다 캡슐 (헤드샷 · 다리 사이로 빗나감 가능)
    }

    Rigidbody Segment(RaidRagdollRig rig, RaidBody body, string boneName, string endName, float radius, Rigidbody parent, float tip = 0)
    {
        Transform bone = body.Bone(boneName);

        // STEP 1 — 캡슐의 두 끝점. 끝 뼈가 없으면(머리·정강이·팔뚝) 몸의 위쪽 방향으로 tip 만큼 연장한다.
        Vector3 from = bone.position;
        Vector3 to = endName == null ? from + body.transform.up * tip : body.Bone(endName).position;
        var volume = new GameObject(boneName + " volume");
        // 위치 = 두 점의 중점,  회전 = 캡슐의 기본 축(Vector3.up)을 (to - from) 방향으로 돌리는 회전
        volume.transform.SetPositionAndRotation((from + to) * .5f, Quaternion.FromToRotation(Vector3.up, (to - from).normalized));
        volume.transform.SetParent(bone, true);
        var capsule = volume.AddComponent<CapsuleCollider>();
        capsule.radius = radius;
        // 길이 = 뼈 길이 + 반지름 여유 (캡슐의 height 는 양 끝 반구를 포함한 전체 길이)
        capsule.height = (to - from).magnitude + radius * .85f;

        // STEP 2 — 살아있는 동안에는 kinematic: 애니메이션이 강체를 끌고 다닌다.
        var rb = bone.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.mass = boneName == "Chest" ? chestMass : boneName == "Pelvis" ? pelvisMass : limbMass;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        rig.parts.Add(rb);
        rig.volumes.Add(capsule);

        // STEP 3 — 부모 뼈와 관절로 연결. twist = 뼈 축 회전, swing1/2 = 축이 꺾이는 두 방향.
        if (parent)
        {
            var joint = bone.gameObject.AddComponent<CharacterJoint>();
            joint.connectedBody = parent;
            joint.anchor = Vector3.zero;
            joint.enableProjection = projection; // 관절이 늘어나는 오차를 강제로 되돌린다
            joint.lowTwistLimit = new SoftJointLimit { limit = -twist };
            joint.highTwistLimit = new SoftJointLimit { limit = twist };
            joint.swing1Limit = new SoftJointLimit { limit = swing1 };
            joint.swing2Limit = new SoftJointLimit { limit = swing2 };
        }
        return rb;
    }

    public bool Fall(RaidBody body, Vector3 point, Vector3 impulse)
    {
        var rig = body.GetComponent<RaidRagdollRig>();
        if (!rig)
        {
            Rig(body); // 모듈이 나중에 켜진 경우: 쓰러지는 순간의 자세로 즉석에서 리깅
            rig = body.GetComponent<RaidRagdollRig>();
        }
        // STEP 4 — 물리에 넘긴다. AddForceAtPosition 은 선운동량과 회전(토크 = r × F)을 함께 준다.
        foreach (var rb in rig.parts) rb.isKinematic = false;
        rig.chest.AddForceAtPosition(impulse * impulseScale, point, ForceMode.Impulse);
        return true;
    }
}
