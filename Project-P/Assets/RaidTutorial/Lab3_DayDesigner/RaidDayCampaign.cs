using UnityEngine;

// LAB 3 · 하루하루를 순서대로 묶은 캠페인. 마지막 Day 가 "Final Stage" 다 (Lab 4 엔딩의 조건).
[CreateAssetMenu(menuName = "Physics Raid/Day Campaign")]
public sealed class RaidDayCampaign : ScriptableObject
{
    public RaidDay[] days = new RaidDay[0];
}
