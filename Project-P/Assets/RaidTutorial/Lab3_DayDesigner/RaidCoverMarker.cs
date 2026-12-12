using UnityEngine;

// LAB 3 · 디자이너 씬에 놓는 엄폐물 표식.
// 이동 = 위치(바닥 중앙), Y 회전 = yaw, 스케일 = 크기(m). Unity 기본 도구(W/E/R)로 그대로 편집한다.
public sealed class RaidCoverMarker : MonoBehaviour
{
    public RaidCoverKind kind = RaidCoverKind.Crate;

    public RaidCoverSpec ToSpec() => new()
    {
        kind = kind, position = transform.position, yaw = transform.eulerAngles.y,
        size = new Vector3(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y), Mathf.Abs(transform.lossyScale.z))
    };

    public void From(RaidCoverSpec spec)
    {
        kind = spec.kind;
        transform.SetPositionAndRotation(spec.position, Quaternion.Euler(0, spec.yaw, 0));
        transform.localScale = spec.size;
    }

    public static Color Tint(RaidCoverKind kind) => kind switch
    {
        RaidCoverKind.Crate => new Color(.86f, .58f, .31f),
        RaidCoverKind.Barrier => new Color(.80f, .86f, .82f),
        RaidCoverKind.Wall => new Color(.62f, .70f, .66f),
        RaidCoverKind.Console => new Color(.30f, .60f, .62f),
        _ => new Color(.55f, .62f, .64f)
    };

    void OnDrawGizmos()
    {
        var s = ToSpec();
        var color = Tint(kind);
        Gizmos.matrix = Matrix4x4.TRS(s.position + Vector3.up * s.size.y * .5f, Quaternion.Euler(0, s.yaw, 0), Vector3.one);
        Gizmos.color = new Color(color.r, color.g, color.b, .45f);
        if (kind == RaidCoverKind.Drum) Gizmos.DrawSphere(Vector3.zero, Mathf.Min(s.size.x, s.size.z) * .5f);
        else Gizmos.DrawCube(Vector3.zero, s.size);
        Gizmos.color = color;
        Gizmos.DrawWireCube(Vector3.zero, s.size);
        Gizmos.matrix = Matrix4x4.identity;
    }
}
