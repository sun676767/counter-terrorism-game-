using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 3 · 기본 Day 5개
// 아침 → 한낮 → 해질녘 → 밤 → 깊은 밤으로 어두워지며, 건물은 1 → 4칸으로 커진다.
// Day 5(4칸 · 밤 · 해체)는 Lab 4 엔딩 리허설(Lab4Sandbox)이 가정하는 무대와 같다.
// 모든 배치는 RaidSite.Validate 규칙(벽 · 콘솔 · 출입 통로 · 천장)을 통과하도록 잡았다.
//   좌표 메모: 칸 b 의 중심 z = 10b, 실내 |x| < 4.86, 1층 y = 0, 2층 y = 3.8
//              기본 콘솔 = (b 짝수 ? -2.4 : 2.4, 층, 10b),  칸 사이 문 = z 10b − 5 (|x| < 2.2)
// ─────────────────────────────────────────────────────────────────────────────
public static class RaidTutorialDays
{
    public const string DayFolder = "Assets/RaidTutorial/Days";
    public const string CampaignPath = "Assets/RaidTutorial/Resources/RaidDays.asset";
    const float S = RaidStation.Storey;

    [MenuItem("Tools/Physics Raid/Tutorial/Build scenes/Create default Lab 3 days (5)", priority = 110)]
    static void CreateMenu()
    {
        var campaign = AssetDatabase.LoadAssetAtPath<RaidDayCampaign>(CampaignPath);
        bool hasDays = campaign && campaign.days != null && campaign.days.Length > 0;
        bool hasFiles = false;
        for (int i = 1; i <= 5; i++) if (AssetDatabase.LoadAssetAtPath<RaidDay>(DayPath(i))) hasFiles = true;
        if ((hasDays || hasFiles) && !EditorUtility.DisplayDialog("Lab 3 default days",
                $"Day01–Day05 in {DayFolder} will be reset to the default layout,\nand {CampaignPath} will list exactly those 5 days.\n\nContinue?",
                "Reset days", "Cancel"))
            return;
        var result = Create();
        Selection.activeObject = result;
        EditorGUIUtility.PingObject(result);
    }

    static string DayPath(int number) => $"{DayFolder}/Day{number:00}.asset";

    /// Day01..Day05 에셋을 기본값으로 만들거나 덮어쓰고, 캠페인에 순서대로 넣는다.
    public static RaidDayCampaign Create()
    {
        EnsureFolder(DayFolder);
        EnsureFolder(CampaignPath.Substring(0, CampaignPath.LastIndexOf('/')));

        var builders = new System.Action<RaidDay>[] { Day1, Day2, Day3, Day4, Day5 };
        var days = new RaidDay[builders.Length];
        for (int i = 0; i < builders.Length; i++)
        {
            string path = DayPath(i + 1);
            var day = AssetDatabase.LoadAssetAtPath<RaidDay>(path);
            if (!day) { day = ScriptableObject.CreateInstance<RaidDay>(); AssetDatabase.CreateAsset(day, path); }
            Reset(day);
            builders[i](day);
            EditorUtility.SetDirty(day);
            days[i] = day;

            var issues = day.Validate();
            if (issues.Count == 0) Debug.Log($"[Tutorial] Day {i + 1} '{day.title}' OK ({day.guards.Count} guards, {day.covers.Count} covers).", day);
            else Debug.LogWarning($"[Tutorial] Day {i + 1} '{day.title}' has layout issues:\n  " + string.Join("\n  ", issues), day);
        }

        var campaign = AssetDatabase.LoadAssetAtPath<RaidDayCampaign>(CampaignPath);
        if (!campaign) { campaign = ScriptableObject.CreateInstance<RaidDayCampaign>(); AssetDatabase.CreateAsset(campaign, CampaignPath); }
        campaign.days = days;
        EditorUtility.SetDirty(campaign);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Tutorial] {CampaignPath} now holds {days.Length} days. Reset Day progress to start from Day 1.", campaign);
        return campaign;
    }

    static void Reset(RaidDay day)
    {
        var fresh = ScriptableObject.CreateInstance<RaidDay>();
        EditorUtility.CopySerialized(fresh, day);
        Object.DestroyImmediate(fresh);
        day.covers = new List<RaidCoverSpec>();
        day.guards = new List<RaidGuardSpec>();
    }

    // ── 하루치 데이터 ───────────────────────────────────────────────────────

    // Day 1 · 1칸 · 아침 · 구출. 경비병 2명으로 조작과 건물 구조를 익힌다.
    static void Day1(RaidDay d)
    {
        d.name = "Day01";
        d.title = "First light";
        d.objective = RaidObjective.Rescue;
        d.difficulty = "Standard";
        d.briefing = "A technician is held upstairs. Two sentries, light resistance.\nFree the captive and escort them back to the entry zone.";
        d.reward = 60; d.timeLimit = 150;
        d.bays = 1; d.stationConsoles = true;
        d.objectivePoint = new Vector3(-2.8f, S, 2.65f); d.objectiveYaw = 145;
        Sky(d, new Color(.66f, .74f, .76f), .010f, new Color(1, .95f, .86f), 1.9f, new Vector2(35, -40));

        Cover(d, RaidCoverKind.Crate, new Vector3(-3.4f, 0, -3), 20);
        Cover(d, RaidCoverKind.Barrier, new Vector3(2, 0, 2.5f));
        Cover(d, RaidCoverKind.Drum, new Vector3(3.9f, S, -3.9f));

        Guard(d, RaidRank.Guard, new Vector3(3, 0, 3.6f), 200, 2.5f);
        Guard(d, RaidRank.Guard, new Vector3(2.4f, S, -2), 20, 3);
    }

    // Day 2 · 2칸 · 한낮 · 소탕. 측면 거점(flank)과 정예 경비병이 처음 나온다.
    static void Day2(RaidDay d)
    {
        d.name = "Day02";
        d.title = "Crossfire";
        d.objective = RaidObjective.Sweep;
        d.difficulty = "Standard";
        d.briefing = "Clear both bays on both floors.\nThe guards will try to flank through the inner door.";
        d.reward = 80; d.timeLimit = 170;
        d.bays = 2; d.stationConsoles = true;
        d.objectivePoint = RaidStation.DefaultObjective(4); d.objectiveYaw = 145;
        Sky(d, new Color(.62f, .72f, .76f), .008f, Color.white, 2.2f, new Vector2(62, -20));

        Cover(d, RaidCoverKind.Crate, new Vector3(3.3f, 0, 1.6f));
        Cover(d, RaidCoverKind.Barrier, new Vector3(0, 0, 8.2f));
        Cover(d, RaidCoverKind.Drum, new Vector3(-3.8f, 0, 8));
        Cover(d, RaidCoverKind.Crate, new Vector3(-1.2f, S, 12), 35);

        Guard(d, RaidRank.Guard, new Vector3(-3.4f, 0, 2.6f), 180, 2, new Vector3(-3.6f, 0, -3.4f));
        Guard(d, RaidRank.Elite, new Vector3(3, 0, 12.5f), 190, 2);
        Guard(d, RaidRank.Guard, new Vector3(-3, 0, 12.8f), 170, 3);
        Guard(d, RaidRank.Guard, new Vector3(2.6f, S, -2.2f), 15, 2.5f);
        Guard(d, RaidRank.Elite, new Vector3(2.8f, S, 13), 200, 2, new Vector3(-3.2f, S, 8.5f));
    }

    // Day 3 · 2칸 · 해질녘 · 해체. 지휘관이 처음 나오고 제한 시간이 빠듯하다.
    static void Day3(RaidDay d)
    {
        d.name = "Day03";
        d.title = "Dead man's switch";
        d.objective = RaidObjective.Defuse;
        d.difficulty = "Hard";
        d.briefing = "A relay device is armed in the upper back bay.\nA commander coordinates the floor. Reach the device before the timer runs out.";
        d.reward = 110; d.timeLimit = 140;
        d.bays = 2; d.stationConsoles = true;
        d.objectivePoint = new Vector3(-2.8f, S, 12.65f); d.objectiveYaw = 145;
        Sky(d, new Color(.78f, .62f, .52f), .014f, new Color(1, .70f, .45f), 1.5f, new Vector2(14, 70));

        Cover(d, RaidCoverKind.Barrier, new Vector3(1, 0, -1));
        Cover(d, RaidCoverKind.Wall, new Vector3(-2.5f, 0, 7));
        Cover(d, RaidCoverKind.Console, new Vector3(2.8f, S, 7.2f));
        Cover(d, RaidCoverKind.Crate, new Vector3(-3.6f, S, 8.4f));

        Guard(d, RaidRank.Guard, new Vector3(2.8f, 0, 3), 180, 2, new Vector3(3.6f, 0, -3.4f));
        Guard(d, RaidRank.Elite, new Vector3(-3.2f, 0, 11), 175, 2);
        Guard(d, RaidRank.Guard, new Vector3(2.6f, S, -2.4f), 10, 3);
        Guard(d, RaidRank.Elite, new Vector3(0, S, 8.8f), 180, 1.5f, new Vector3(-1, S, 13.5f));
        Guard(d, RaidRank.Commander, new Vector3(3, S, 13.4f), 215, 1.5f);
    }

    // Day 4 · 3칸 · 밤 · 구출. 시야가 좁고, 위층 깊숙한 곳에 인질이 있다.
    static void Day4(RaidDay d)
    {
        d.name = "Day04";
        d.title = "Night shift";
        d.objective = RaidObjective.Rescue;
        d.difficulty = "Hard";
        d.briefing = "The night crew moved the captive to the far upper bay.\nLow visibility. Expect elites holding the inner doors.";
        d.reward = 140; d.timeLimit = 180;
        d.bays = 3; d.stationConsoles = true;
        d.objectivePoint = new Vector3(-2.8f, S, 22.65f); d.objectiveYaw = 145;
        Sky(d, new Color(.22f, .27f, .35f), .017f, new Color(.62f, .70f, .95f), .7f, new Vector2(48, 135));

        Cover(d, RaidCoverKind.Barrier, new Vector3(0, 0, 8.4f));
        Cover(d, RaidCoverKind.Crate, new Vector3(-3.3f, 0, 17.2f), 15);
        Cover(d, RaidCoverKind.Wall, new Vector3(2.5f, 0, 17.4f));
        Cover(d, RaidCoverKind.Drum, new Vector3(3.8f, S, 12.4f));
        Cover(d, RaidCoverKind.Crate, new Vector3(-1, S, 18.4f));

        Guard(d, RaidRank.Guard, new Vector3(3, 0, 2.6f), 185, 2.5f);
        Guard(d, RaidRank.Elite, new Vector3(-3, 0, 12.6f), 175, 2, new Vector3(-3.4f, 0, 7.6f));
        Guard(d, RaidRank.Guard, new Vector3(3.2f, 0, 13.2f), 195, 2.5f);
        Guard(d, RaidRank.Elite, new Vector3(-3, 0, 22.4f), 170, 2);
        Guard(d, RaidRank.Guard, new Vector3(2.5f, S, -2.4f), 10, 3);
        Guard(d, RaidRank.Elite, new Vector3(-3, S, 12.4f), 180, 2, new Vector3(-3.4f, S, 17.4f));
        Guard(d, RaidRank.Commander, new Vector3(2.6f, S, 22.4f), 200, 1.5f);
    }

    // Day 5 · 4칸 · 깊은 밤 · 해체 · Final Stage. 이기면 Lab 4 엔딩이 재생된다.
    // 하늘값은 Lab4Sandbox 의 리허설 하늘과 같다 → 엔딩의 새벽 전환이 똑같이 보인다.
    static void Day5(RaidDay d)
    {
        d.name = "Day05";
        d.title = "Tideline";
        d.objective = RaidObjective.Defuse;
        d.difficulty = "Severe";
        d.briefing = "Final stage. The main relay is armed at the far end of the upper floor.\nFull garrison, commander on site. Disarm it and the station is ours.";
        d.reward = 200; d.timeLimit = 230;
        d.bays = 4; d.stationConsoles = true;
        d.objectivePoint = new Vector3(-2.8f, S, 32.65f); d.objectiveYaw = 145;
        Sky(d, new Color(.14f, .18f, .26f), .020f, new Color(.55f, .65f, .95f), .45f, new Vector2(40, 150));

        Cover(d, RaidCoverKind.Barrier, new Vector3(0, 0, 8.4f));
        Cover(d, RaidCoverKind.Wall, new Vector3(-2.5f, 0, 17.4f));
        Cover(d, RaidCoverKind.Crate, new Vector3(3.3f, 0, 27.2f), 25);
        Cover(d, RaidCoverKind.Drum, new Vector3(-3.8f, 0, 28));
        Cover(d, RaidCoverKind.Wall, new Vector3(1.5f, S, 8.2f));
        Cover(d, RaidCoverKind.Console, new Vector3(0, S, 18.2f));
        Cover(d, RaidCoverKind.Drum, new Vector3(3.8f, S, 27.4f));
        Cover(d, RaidCoverKind.Barrier, new Vector3(0, S, 28.2f));

        Guard(d, RaidRank.Guard, new Vector3(3, 0, 2.6f), 185, 2.5f);
        Guard(d, RaidRank.Elite, new Vector3(-3, 0, 12.6f), 175, 2, new Vector3(-3.4f, 0, 7.6f));
        Guard(d, RaidRank.Guard, new Vector3(3, 0, 22.4f), 190, 2.5f);
        Guard(d, RaidRank.Elite, new Vector3(-3, 0, 32.4f), 170, 2, new Vector3(-3.4f, 0, 26.8f));
        Guard(d, RaidRank.Guard, new Vector3(2.5f, S, -2.4f), 10, 3);
        Guard(d, RaidRank.Elite, new Vector3(-3, S, 12.4f), 180, 2);
        Guard(d, RaidRank.Elite, new Vector3(3, S, 22.4f), 185, 2, new Vector3(2.6f, S, 17.6f));
        Guard(d, RaidRank.Commander, new Vector3(2.8f, S, 32.6f), 205, 1.5f);
    }

    // ── 도우미 ──────────────────────────────────────────────────────────────
    static void Sky(RaidDay d, Color fog, float density, Color sun, float intensity, Vector2 angles)
    {
        d.fogColor = fog; d.fogDensity = density; d.sunColor = sun; d.sunIntensity = intensity; d.sunAngles = angles;
    }

    static void Cover(RaidDay d, RaidCoverKind kind, Vector3 floorCenter, float yaw = 0)
    {
        d.covers.Add(new RaidCoverSpec { kind = kind, position = floorCenter, yaw = yaw, size = RaidDayDesigner.DefaultSize(kind) });
    }

    static void Guard(RaidDay d, RaidRank rank, Vector3 feet, float yaw, float delay, Vector3? flank = null)
    {
        d.guards.Add(new RaidGuardSpec
        {
            rank = rank, position = feet, yaw = yaw, delay = delay,
            hasFlank = flank.HasValue, flank = flank ?? feet
        });
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int cut = path.LastIndexOf('/');
        string parent = path.Substring(0, cut);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(cut + 1));
    }
}
