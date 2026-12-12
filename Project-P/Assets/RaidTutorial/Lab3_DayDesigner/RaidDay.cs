using System;
using System.Collections.Generic;
using UnityEngine;

public enum RaidCoverKind { Crate, Barrier, Wall, Console, Drum }
public enum RaidRank { Guard, Elite, Commander }

/// 엄폐물 하나. position 은 "바닥 중앙"(밑면 중심), size 는 가로 · 높이 · 세로 (m).
[Serializable]
public class RaidCoverSpec
{
    public RaidCoverKind kind = RaidCoverKind.Crate;
    public Vector3 position;
    public float yaw;
    public Vector3 size = new(1.2f, 1.1f, 1.2f);
}

/// 경비병 하나. flank 는 지휘관의 보고를 받거나(일반) 계획할 때(정예) 쓰는 두 번째 거점.
[Serializable]
public class RaidGuardSpec
{
    public RaidRank rank = RaidRank.Guard;
    public Vector3 position;
    public float yaw = 180;
    public bool hasFlank;
    public Vector3 flank;
    public float delay = 2;
}

// ─────────────────────────────────────────────────────────────────────────────
// LAB 3 · Day 데이터
// 기존 게임에는 "Day" 개념이 없었다: 계약 3개가 RaidRules.stages 의 방 개수 · 인원수 공식으로만
// 만들어졌다. RaidDay 는 하루치 임무를 직접 설계한 데이터다.
//   건물(칸 수 · 기본 콘솔) + 엄폐물 목록 + 경비병 목록 + 목표 위치 + 분위기(안개 · 태양)
// ToPlan() 이 이것을 코어가 이해하는 RaidPlan 으로 바꾼다.
// ─────────────────────────────────────────────────────────────────────────────
[CreateAssetMenu(menuName = "Physics Raid/Day")]
public sealed class RaidDay : ScriptableObject
{
    [Header("Briefing")]
    public string title = "First light";
    public RaidObjective objective = RaidObjective.Rescue;
    public string difficulty = "Standard";
    [TextArea(2, 4)] public string briefing = "Free the captive upstairs. Escort them back to the marked entry zone.";
    [Min(0)] public int reward = 60;
    [Min(20)] public float timeLimit = 150;

    [Header("Building")]
    [Range(1, 4)] public int bays = 1;
    public bool stationConsoles = true;
    public Vector3 objectivePoint = new(-2.8f, RaidStation.Storey, 2.65f);
    public float objectiveYaw = 145;

    [Header("Atmosphere")]
    public Color fogColor = new(.60f, .70f, .72f);
    [Range(0, .05f)] public float fogDensity = .012f;
    public Color sunColor = Color.white;
    [Range(0, 3)] public float sunIntensity = 2;
    [Tooltip("x = 고도(pitch), y = 방위(yaw)")] public Vector2 sunAngles = new(50, -30);

    [Header("Layout (edit in the 03_Lab_DayDesigner scene)")]
    public List<RaidCoverSpec> covers = new();
    public List<RaidGuardSpec> guards = new();

    public int Rooms => bays * 2;

    public RaidPlan ToPlan()
    {
        var plan = new RaidPlan
        {
            rooms = Rooms, consoles = stationConsoles, objective = objectivePoint,
            objectiveYaw = objectiveYaw, timeLimit = timeLimit
        };
        foreach (var g in guards)
            plan.guards.Add(new RaidPlan.Guard
            {
                spawn = g.position, cover = g.position, flank = g.hasFlank ? g.flank : g.position,
                yaw = g.yaw, delay = g.delay,
                elite = g.rank != RaidRank.Guard, commander = g.rank == RaidRank.Commander
            });
        return plan;
    }

    public List<string> Validate() => RaidSite.Validate(objective, bays, stationConsoles, objectivePoint, covers, guards);
}

// ─────────────────────────────────────────────────────────────────────────────
// 기지(Tideline Station)의 기하 규칙. RaidStation 이 짓는 건물 치수와 맞춰져 있다.
//   칸(bay) b 의 중심 z = 10·b,  방 내부 |x| < 4.86,  층 높이 0 m / 3.8 m
//   각 칸의 앞벽(z = 10b − 5)에 폭 3.84 m 출입문 (2층 첫 칸은 막혀 있고 계단참으로 들어간다)
// ─────────────────────────────────────────────────────────────────────────────
public static class RaidSite
{
    public const float InnerX = 4.86f, BodyRadius = .3f;
    const float S = RaidStation.Storey;

    public static float BackWallZ(int bays) => (bays - 1) * 10 + 4.86f;
    public static bool InFootprint(Vector3 p, int bays) => Mathf.Abs(p.x) < InnerX && p.z > -4.86f && p.z < BackWallZ(bays);
    public static bool InStairwell(Vector3 p) => p.x > 4.9f && p.x < 8.6f && Mathf.Abs(p.z) < 5.7f;
    public static bool InYard(Vector3 p, int bays) => Mathf.Abs(p.x) < 25.5f && p.z > -29 && p.z < 33 + RaidStation.YardDepth(bays);

    /// 가장 가까운 바닥 높이로 붙인다 (건물 안이면 0 또는 3.8, 밖이면 0)
    public static Vector3 Snap(Vector3 p, int bays)
    {
        bool indoor = InFootprint(p, bays) || InStairwell(p);
        p.y = indoor && p.y > S * .5f ? S : 0;
        return p;
    }

    /// 회전(yaw)된 상자의 축 정렬 경계(AABB):  반폭' = |cos θ|·hx + |sin θ|·hz
    public static Bounds CoverBounds(RaidCoverSpec c)
    {
        float r = c.yaw * Mathf.Deg2Rad, cos = Mathf.Abs(Mathf.Cos(r)), sin = Mathf.Abs(Mathf.Sin(r));
        float hx = c.size.x * .5f, hz = c.size.z * .5f;
        var extents = new Vector3(cos * hx + sin * hz, c.size.y * .5f, sin * hx + cos * hz);
        return new Bounds(c.position + Vector3.up * c.size.y * .5f, extents * 2);
    }

    /// RaidStation 이 기본으로 놓는 콘솔 (stationConsoles = true 일 때)
    public static IEnumerable<Bounds> Consoles(int bays)
    {
        for (int floor = 0; floor < 2; floor++)
            for (int bay = 0; bay < bays; bay++)
                yield return new Bounds(new Vector3(bay % 2 == 0 ? -2.4f : 2.4f, floor * S + .5f, bay * 10), new Vector3(1.65f, 1, 1.12f));
    }

    /// 플레이어가 반드시 지나가야 하는 통로. 엄폐물이 여기를 막으면 안 된다.
    public static IEnumerable<(string name, Bounds zone)> KeepClear(int bays)
    {
        for (int floor = 0; floor < 2; floor++)
            for (int bay = 0; bay < bays; bay++)
            {
                if (floor == 1 && bay == 0) continue;
                yield return ($"{floor + 1}층 {bay + 1}번 칸 출입문", new Bounds(new Vector3(0, floor * S + 1.2f, bay * 10 - 5), new Vector3(4.4f, 2.4f, 1.8f)));
            }
        yield return ("1층 입구 → 계단 통로", new Bounds(new Vector3(1.5f, 1, -3.5f), new Vector3(7, 2, 3)));
        yield return ("2층 계단참 → 실내 통로", new Bounds(new Vector3(1.5f, S + 1, 3.5f), new Vector3(7, 2, 3)));
        yield return ("계단실", new Bounds(new Vector3(6.7f, S, 0), new Vector3(3.6f, S * 2, 11.4f)));
    }

    static Bounds BodyBounds(Vector3 feet) => new(feet + Vector3.up * .9f, new Vector3(BodyRadius * 2, 1.8f, BodyRadius * 2));

    /// 사람이 설 수 있는 곳인가? 아니면 이유를 돌려준다.
    public static string Standing(Vector3 p, int bays)
    {
        if (InStairwell(p)) return "계단실 안에 있습니다";
        if (InFootprint(p, bays))
        {
            bool onFloor = Mathf.Abs(p.y) < .15f || Mathf.Abs(p.y - S) < .15f;
            if (!onFloor) return $"바닥 높이(0 m / {S} m)가 아닙니다 (y = {p.y:0.00})";
            if (Mathf.Abs(p.x) > InnerX - BodyRadius || p.z < -4.86f + BodyRadius || p.z > BackWallZ(bays) - BodyRadius)
                return "벽에 너무 붙어 있습니다";
            return null;
        }
        if (Mathf.Abs(p.x) < 5.3f && p.z > -5.3f && p.z < BackWallZ(bays) + .4f) return "벽 속에 있습니다";
        if (!InYard(p, bays)) return "울타리 밖입니다";
        if (Mathf.Abs(p.y) > .15f) return $"마당 바닥(0 m) 높이가 아닙니다 (y = {p.y:0.00})";
        return null;
    }

    public static List<string> Validate(RaidObjective objective, int bays, bool consoles, Vector3 objectivePoint,
        IList<RaidCoverSpec> covers, IList<RaidGuardSpec> guards)
    {
        var issues = new List<string>();
        if (objective == RaidObjective.Sweep && guards.Count == 0) issues.Add("소탕(Sweep) 임무에는 경비병이 1명 이상 필요합니다.");
        int commanders = 0;
        foreach (var g in guards) if (g.rank == RaidRank.Commander) commanders++;
        if (commanders > 1) issues.Add($"지휘관(Commander)은 1명만 의미가 있습니다 (현재 {commanders}명).");

        var blocks = new List<(string name, Bounds box)>();
        for (int i = 0; i < covers.Count; i++) blocks.Add(($"엄폐물 {i + 1}({covers[i].kind})", CoverBounds(covers[i])));
        if (consoles) foreach (var b in Consoles(bays)) blocks.Add(("기본 콘솔", b));

        void CheckBody(string who, Vector3 feet)
        {
            string why = Standing(feet, bays);
            if (why != null) { issues.Add($"{who}: {why}."); return; }
            var body = BodyBounds(feet);
            foreach (var (name, box) in blocks)
                if (box.Intersects(body)) { issues.Add($"{who}이(가) {name}과 겹칩니다."); break; }
        }
        for (int i = 0; i < guards.Count; i++)
        {
            CheckBody($"경비병 {i + 1}", guards[i].position);
            if (guards[i].hasFlank) CheckBody($"경비병 {i + 1}의 측면 거점", guards[i].flank);
        }
        if (objective != RaidObjective.Sweep)
        {
            if (!InFootprint(objectivePoint, bays)) issues.Add("목표 지점이 건물 밖에 있습니다.");
            CheckBody("목표 지점", objectivePoint);
        }
        for (int i = 0; i < covers.Count; i++)
        {
            var c = covers[i];
            var box = CoverBounds(c);
            foreach (var (name, zone) in KeepClear(bays))
                if (zone.Intersects(box)) issues.Add($"엄폐물 {i + 1}({c.kind})이(가) '{name}'을(를) 막습니다.");
            if (InFootprint(c.position, bays))
            {
                float floor = c.position.y > S * .5f ? S : 0;
                if (Mathf.Abs(c.position.y - floor) > .15f) issues.Add($"엄폐물 {i + 1}({c.kind})이(가) 바닥에 놓여 있지 않습니다.");
                if (c.position.y + c.size.y > floor + S - .3f) issues.Add($"엄폐물 {i + 1}({c.kind})이(가) 천장에 닿습니다.");
            }
            if (c.size.x <= 0 || c.size.y <= 0 || c.size.z <= 0) issues.Add($"엄폐물 {i + 1}의 크기가 0 이하입니다.");
        }
        return issues;
    }
}
