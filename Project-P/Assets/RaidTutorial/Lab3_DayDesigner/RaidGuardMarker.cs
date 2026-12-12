using UnityEngine;

// LAB 3 · 경비병 표식. 파란 화살표(Z축)가 바라보는 방향, 자식 "Flank" 가 두 번째 거점이다.
// 선택하면 시야 반경 18 m(RaidBrain.Observe 와 같은 값)가 원으로 보인다.
public sealed class RaidGuardMarker : MonoBehaviour
{
    public const float SightRange = 18;
    public RaidRank rank = RaidRank.Guard;
    [Tooltip("첫 공격까지 기다리는 시간 (s)")] public float delay = 2;

    public Transform Flank => transform.Find("Flank");

    public RaidGuardSpec ToSpec()
    {
        var flank = Flank;
        return new RaidGuardSpec
        {
            rank = rank, position = transform.position, yaw = transform.eulerAngles.y, delay = delay,
            hasFlank = flank, flank = flank ? flank.position : transform.position
        };
    }

    public void From(RaidGuardSpec spec)
    {
        rank = spec.rank; delay = spec.delay;
        transform.SetPositionAndRotation(spec.position, Quaternion.Euler(0, spec.yaw, 0));
        var flank = Flank;
        if (spec.hasFlank)
        {
            if (!flank) { flank = new GameObject("Flank").transform; flank.SetParent(transform, false); }
            flank.position = spec.flank;
        }
        else if (flank) DestroyImmediate(flank.gameObject);
    }

    public static Color Tint(RaidRank rank) => rank switch
    {
        RaidRank.Commander => new Color(1, .42f, .2f),
        RaidRank.Elite => new Color(1, .86f, .2f),
        _ => new Color(.99f, .65f, .34f)
    };

    void OnDrawGizmos()
    {
        Vector3 feet = transform.position, up = Vector3.up;
        Gizmos.color = Tint(rank);
        Gizmos.DrawWireSphere(feet + up * .3f, .3f);
        Gizmos.DrawWireSphere(feet + up * 1.5f, .3f);
        foreach (var side in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            Gizmos.DrawLine(feet + up * .3f + side * .3f, feet + up * 1.5f + side * .3f);
        Vector3 forward = Quaternion.Euler(0, transform.eulerAngles.y, 0) * Vector3.forward;
        Vector3 head = feet + up * 1.45f;
        Gizmos.color = new Color(.3f, .6f, 1f);
        Gizmos.DrawLine(head, head + forward * 1.4f);
        Gizmos.DrawLine(head + forward * 1.4f, head + forward * 1.1f + Quaternion.Euler(0, 90, 0) * forward * .2f);
        Gizmos.DrawLine(head + forward * 1.4f, head + forward * 1.1f - Quaternion.Euler(0, 90, 0) * forward * .2f);
        var flank = Flank;
        if (flank)
        {
            Gizmos.color = new Color(1, 1, 1, .6f);
            Gizmos.DrawLine(feet + up * .05f, flank.position + up * .05f);
            Gizmos.DrawWireCube(flank.position + up * .05f, new Vector3(.5f, .1f, .5f));
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1, .4f, .3f, .5f);
        Vector3 head = transform.position + Vector3.up * 1.45f, last = head + Vector3.forward * SightRange;
        for (int i = 1; i <= 64; i++)
        {
            float a = i * Mathf.PI * 2 / 64;
            Vector3 next = head + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * SightRange;
            Gizmos.DrawLine(last, next); last = next;
        }
    }
}
