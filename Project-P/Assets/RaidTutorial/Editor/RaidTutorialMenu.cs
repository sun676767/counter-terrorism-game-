using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 튜토리얼 바로가기: 씬 열기 · 랩 씬을 현재 씬에 "추가" · 저장 데이터 초기화
public static class RaidTutorialMenu
{
    const string Root = "Tools/Physics Raid/Tutorial/";
    const string Scenes = "Assets/RaidTutorial/Scenes/";

    static void Open(string scene)
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(Scenes + scene + ".unity", OpenSceneMode.Single);
    }

    // 현재 열린 씬(보통 00_Base)에 랩 씬을 겹쳐 연다 → ▶ Play 하면 랩 모듈이 게임에 붙는다.
    static void Add(string scene)
    {
        var opened = EditorSceneManager.OpenScene(Scenes + scene + ".unity", OpenSceneMode.Additive);
        Debug.Log($"[Tutorial] {opened.name} added. Press Play to test it inside the game, or drag its [MODULE] object into the base scene to keep it.");
    }

    [MenuItem(Root + "Open/00 Base (start here)", priority = 0)] static void O0() => Open("00_Base");
    [MenuItem(Root + "Open/01 Lab Ragdoll + Ballistics", priority = 1)] static void O1() => Open("01_Lab_RagdollBallistics");
    [MenuItem(Root + "Open/02 Lab Weapon Juice", priority = 2)] static void O2() => Open("02_Lab_WeaponJuice");
    [MenuItem(Root + "Open/03 Lab Day Designer", priority = 3)] static void O3() => Open("03_Lab_DayDesigner");
    [MenuItem(Root + "Open/04 Lab Ending", priority = 4)] static void O4() => Open("04_Lab_Ending");
    [MenuItem(Root + "Open/99 Complete (answer key)", priority = 20)] static void O9() => Open("99_Complete");

    [MenuItem(Root + "Add to open scene/Lab 1 Ragdoll + Ballistics", priority = 40)] static void A1() => Add("01_Lab_RagdollBallistics");
    [MenuItem(Root + "Add to open scene/Lab 2 Weapon Juice", priority = 41)] static void A2() => Add("02_Lab_WeaponJuice");
    [MenuItem(Root + "Add to open scene/Lab 3 Day Designer", priority = 42)] static void A3() => Add("03_Lab_DayDesigner");
    [MenuItem(Root + "Add to open scene/Lab 4 Ending", priority = 43)] static void A4() => Add("04_Lab_Ending");

    // 마지막 단계: 완성한 씬을 빌드 목록 맨 앞에 둔다 (기존 항목은 끈 채로 남긴다)
    [MenuItem(Root + "Use the open scene as the build's first scene", priority = 50)]
    static void UseAsBuildScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path)) { Debug.LogWarning("[Tutorial] Save the scene first."); return; }
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new(scene.path, true) };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != scene.path) list.Add(new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log($"[Tutorial] Build scene 0 is now {scene.path}.");
    }

    [MenuItem(Root + "Save data/Reset Day progress", priority = 60)]
    static void ResetDays() { PlayerPrefs.DeleteKey(RaidDayModule.ProgressKey); PlayerPrefs.Save(); Debug.Log("[Tutorial] Day progress reset to Day 1."); }

    [MenuItem(Root + "Save data/Jump to final day", priority = 61)]
    static void FinalDay()
    {
        var campaign = Resources.Load<RaidDayCampaign>("RaidDays");
        int last = campaign ? Mathf.Max(0, campaign.days.Length - 1) : 4;
        PlayerPrefs.SetString(RaidDayModule.ProgressKey, "{\"unlocked\":" + last + ",\"finished\":false}");
        PlayerPrefs.Save();
        Debug.Log($"[Tutorial] Every day up to Day {last + 1} is unlocked.");
    }

    [MenuItem(Root + "Save data/Reset combat record (ending stats)", priority = 62)]
    static void ResetRecord() { PlayerPrefs.DeleteKey(RaidRecord.Key); PlayerPrefs.Save(); Debug.Log("[Tutorial] Combat record cleared."); }

    [MenuItem(Root + "Save data/Reset inventory (credits, ammo, parts)", priority = 63)]
    static void ResetInventory() { PlayerPrefs.DeleteKey("PhysicsRaid.Quartermaster.v1"); PlayerPrefs.Save(); Debug.Log("[Tutorial] Inventory reset."); }
}
