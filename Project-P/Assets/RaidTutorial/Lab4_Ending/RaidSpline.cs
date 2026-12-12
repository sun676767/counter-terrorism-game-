using System.Collections.Generic;
using UnityEngine;

// LAB 4 · 카메라 경로 수학
// Catmull-Rom 스플라인: 네 점 P0..P3 가 주어지면 P1 → P2 구간을 지나는 부드러운 곡선.
//   P(t) = ½ [ 2P1 + (−P0 + P2)t + (2P0 − 5P1 + 4P2 − P3)t² + (−P0 + 3P1 − 3P2 + P3)t³ ],  t ∈ [0, 1]
// 특징: 제어점을 "정확히 통과"한다 (베지어와 다른 점) → 카메라가 지정한 샷을 반드시 지나간다.
public static class RaidSpline
{
    public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return .5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
    }

    /// 전체 경로를 u ∈ [0, 1] 로 따라간다. 양 끝은 끝점을 한 번 더 써서(복제) 곡선이 끝점까지 닿게 한다.
    public static Vector3 Evaluate(IList<Vector3> points, float u)
    {
        if (points.Count == 1) return points[0];
        int segments = points.Count - 1;
        float x = Mathf.Clamp01(u) * segments;
        int i = Mathf.Min((int)x, segments - 1);
        float t = x - i;
        Vector3 p0 = points[Mathf.Max(i - 1, 0)], p1 = points[i], p2 = points[i + 1], p3 = points[Mathf.Min(i + 2, points.Count - 1)];
        return CatmullRom(p0, p1, p2, p3, t);
    }

    /// 회전은 구간마다 구면 선형 보간(Slerp). 구간 안에서 smoothstep 으로 가감속한다.
    public static Quaternion Rotation(IList<Quaternion> keys, float u)
    {
        if (keys.Count == 1) return keys[0];
        int segments = keys.Count - 1;
        float x = Mathf.Clamp01(u) * segments;
        int i = Mathf.Min((int)x, segments - 1);
        return Quaternion.Slerp(keys[i], keys[i + 1], Smooth(x - i));
    }

    /// smoothstep:  3t² − 2t³   (t = 0, 1 에서 기울기 0 → 출발과 정지가 부드럽다)
    public static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3 - 2 * t);
    }
}
