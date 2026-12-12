using System;
using UnityEngine;

// LAB 4 · 캠페인 전체의 전투 기록. 엔딩 크레딧에 쓰인다. 저장 키는 게임 인벤토리와 따로 둔다.
[Serializable]
public sealed class RaidRecord
{
    public const string Key = "PhysicsRaid.Record.v1";
    public int deployments, failures, rounds, hits, kills, grenades, rockets, credits;
    public float seconds;

    /// 명중률 = 경비병을 맞힌 총알 수 ÷ 쏜 총알 수 (권총 · 소총만)
    public float Accuracy => rounds > 0 ? (float)hits / rounds : 0;

    public static RaidRecord Load()
    {
        var record = new RaidRecord();
        if (!PlayerPrefs.HasKey(Key)) return record;
        try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key), record); }
        catch (ArgumentException) { record = new RaidRecord(); }
        return record;
    }

    public void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }
}
