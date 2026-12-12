using System;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 3 · Day 캠페인 모듈 (IRaidCampaign)
// 이 모듈이 있으면 미션 보드가 "계약 3개"에서 "Day 1 … Day N"으로 바뀐다.
//   STEP 1  Contract()  — Day 데이터를 보드 · HUD 용 RaidContract 로 변환
//   STEP 2  Plan()      — 건물 칸 수 · 경비병 · 목표 위치를 RaidPlan 으로 넘긴다 (RaidDay.ToPlan)
//   STEP 3  Furnish()   — 엄폐물을 짓고 하늘 분위기를 바꾼다
//   STEP 4  Complete()  — 승리하면 다음 날을 열고 PlayerPrefs 에 저장한다
// 마지막 Day(IsFinal)를 이기면 코어가 Lab 4 의 엔딩을 부른다.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class RaidDayModule : RaidModule, IRaidCampaign
{
    public const string ProgressKey = "PhysicsRaid.Days.v1";

    public RaidDayCampaign campaign;
    [Tooltip("모든 Day 를 열어 둔다 (디자이너 · 강사용)")]
    public bool unlockAll;

    [Serializable]
    sealed class Progress { public int unlocked; public bool finished; }
    Progress progress;
    RaidDay[] fallback;

    RaidDay[] Days
    {
        get
        {
            if (!campaign) campaign = Resources.Load<RaidDayCampaign>("RaidDays");
            if (campaign && campaign.days != null && campaign.days.Length > 0 && Array.TrueForAll(campaign.days, d => d)) return campaign.days;
            if (fallback == null)
            {
                Debug.LogWarning("RaidDayModule: no valid Day campaign assigned, using a single default day.", this);
                fallback = new[] { ScriptableObject.CreateInstance<RaidDay>() };
            }
            return fallback;
        }
    }

    Progress State
    {
        get
        {
            if (progress != null) return progress;
            progress = new Progress();
            if (PlayerPrefs.HasKey(ProgressKey))
            {
                try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(ProgressKey), progress); }
                catch (ArgumentException) { progress = new Progress(); }
            }
            progress.unlocked = Mathf.Clamp(progress.unlocked, 0, Days.Length - 1);
            return progress;
        }
    }

    void Save()
    {
        PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(State));
        PlayerPrefs.Save();
    }

    public RaidDay Day(int index) => Days[Mathf.Clamp(index, 0, Days.Length - 1)];
    public bool Finished => State.finished;

    // ── IRaidCampaign ────────────────────────────────────────────────────────
    public int Count => Days.Length;
    public int Current => Mathf.Clamp(State.unlocked, 0, Count - 1);
    public string Site => State.finished ? "CAMPAIGN   /   COMPLETE" : $"CAMPAIGN   /   DAY {Current + 1} OF {Count}";
    public bool Unlocked(int index) => unlockAll || index <= State.unlocked;
    public bool IsFinal(int index) => index == Count - 1;

    // STEP 1
    public RaidContract Contract(int index, RaidRules rules)
    {
        var day = Day(index);
        return new RaidContract($"Day {index + 1}: {day.title}", day.difficulty, day.briefing, index, day.reward, day.objective);
    }

    // STEP 2
    public RaidPlan Plan(int index, RaidRules rules) => Day(index).ToPlan();

    // STEP 3
    public void Furnish(int index, Transform arena)
    {
        var day = Day(index);
        var parent = new GameObject("Day cover").transform;
        parent.SetParent(arena, false);
        foreach (var cover in day.covers) RaidCoverBuilder.Build(parent, cover);
        RaidAtmosphere.Of(day).Apply();
    }

    // STEP 4
    public void Complete(int index)
    {
        if (index >= State.unlocked) State.unlocked = Mathf.Min(index + 1, Count - 1);
        if (IsFinal(index)) State.finished = true;
        Save();
    }

    public void Restart()
    {
        progress = new Progress();
        Save();
    }
}
