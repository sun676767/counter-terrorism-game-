using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
// 튜토리얼 씬 생성기
// RaidTutorialMenu 의 Open / "Add to open scene" 이 여는 씬들을 Assets/RaidTutorial/Scenes 에 만든다.
//   00_Base                     카메라 · 태양 + PhysicsRaid 프리팹 (모듈 없음 = 기본 게임)
//   01_Lab_RagdollBallistics    [MODULE] Ragdoll + Ballistics  +  [BENCH] Lab 1
//   02_Lab_WeaponJuice          [MODULE] Weapon Juice          +  [BENCH] Lab 2
//   03_Lab_DayDesigner          [MODULE] Day Campaign          +  [BENCH] Day Designer
//   04_Lab_Ending               [MODULE] Ending (Path 0..5)    +  [BENCH] Lab 4
//   99_Complete                 00_Base + 모든 [MODULE] (정답지)
// 랩 씬에는 카메라 · 조명을 넣지 않는다: 단독 재생 시 LabRig 가 만들고,
// 00_Base 에 Additive 로 얹으면 RaidSandbox 가 스스로 꺼져 [MODULE] 만 남기 때문이다.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class RaidTutorialSceneBuilder : EditorWindow
{
    const string MenuRoot = "Tools/Physics Raid/Tutorial/";
    const string SceneFolder = "Assets/RaidTutorial/Scenes";
    const string ResourceFolder = "Assets/RaidTutorial/Resources";
    const string DayFolder = "Assets/RaidTutorial/Days";
    const string GamePrefab = "Assets/PhysicsRaid/Resources/PhysicsRaid.prefab";

    public const string Base = "00_Base", Lab1 = "01_Lab_RagdollBallistics", Lab2 = "02_Lab_WeaponJuice",
        Lab3 = "03_Lab_DayDesigner", Lab4 = "04_Lab_Ending", Complete = "99_Complete";

    static readonly string[] All = { Base, Lab1, Lab2, Lab3, Lab4, Complete };
    static readonly string[] Labels =
    {
        "00 Base (game only)", "01 Lab Ragdoll + Ballistics", "02 Lab Weapon Juice",
        "03 Lab Day Designer", "04 Lab Ending", "99 Complete (answer key)"
    };

    // 엔딩 모듈의 기본 궤도(RaidEndingModule.Path)와 같은 점 → Scene 뷰에서 바로 옮겨 볼 수 있게 자식으로 깐다
    static readonly Vector3[] EndingOrbit =
        { new(2.5f, 2, -15), new(11, 4.5f, -9), new(18, 9.5f, 9), new(12, 16, 28), new(-12, 15, 34), new(9, 7, 40.5f) };

    bool[] pick = { true, true, true, true, true, true };
    bool overwrite;
    bool openBaseAfter = true;

    // ── 메뉴 ────────────────────────────────────────────────────────────────
    [MenuItem(MenuRoot + "Scene Builder...", priority = 100)]
    static void ShowWindow() => GetWindow<RaidTutorialSceneBuilder>(true, "Raid Scene Builder").minSize = new Vector2(340, 280);

    [MenuItem(MenuRoot + "Build scenes/All (Base + Lab 1-4 + Complete)", priority = 101)]
    static void BuildAllMenu() => BuildFromMenu(All);

    [MenuItem(MenuRoot + "Build scenes/Base + Lab 1-4 only", priority = 102)]
    static void BuildBaseAndLabsMenu() => BuildFromMenu(new[] { Base, Lab1, Lab2, Lab3, Lab4 });

    static void BuildFromMenu(string[] scenes)
    {
        var existing = new List<string>();
        foreach (var s in scenes) if (File.Exists(PathOf(s))) existing.Add(s);
        bool replace = false;
        if (existing.Count > 0)
        {
            int answer = EditorUtility.DisplayDialogComplex("Physics Raid scenes",
                "These scenes already exist:\n  " + string.Join("\n  ", existing) + "\n\nOverwrite them?",
                "Overwrite", "Cancel", "Skip existing");
            if (answer == 1) return;
            replace = answer == 0;
        }
        Build(scenes, replace, true);
    }

    // ── 창 ──────────────────────────────────────────────────────────────────
    void OnGUI()
    {
        EditorGUILayout.HelpBox("Creates the tutorial scenes in " + SceneFolder + ".\n" +
                                "Open 00_Base, then use 'Add to open scene' to stack a lab on top of it.", MessageType.Info);
        EditorGUILayout.Space();
        for (int i = 0; i < All.Length; i++)
        {
            EditorGUILayout.BeginHorizontal();
            pick[i] = EditorGUILayout.ToggleLeft(Labels[i], pick[i]);
            GUILayout.FlexibleSpace();
            bool exists = File.Exists(PathOf(All[i]));
            var old = GUI.color;
            GUI.color = exists ? new Color(.55f, 1, .75f) : new Color(1, .8f, .5f);
            GUILayout.Label(exists ? "exists" : "missing", EditorStyles.miniLabel);
            GUI.color = old;
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("All", EditorStyles.miniButtonLeft)) for (int i = 0; i < pick.Length; i++) pick[i] = true;
        if (GUILayout.Button("None", EditorStyles.miniButtonRight)) for (int i = 0; i < pick.Length; i++) pick[i] = false;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        overwrite = EditorGUILayout.ToggleLeft("Overwrite existing scenes", overwrite);
        openBaseAfter = EditorGUILayout.ToggleLeft("Open 00_Base when done", openBaseAfter);
        EditorGUILayout.Space();

        var chosen = new List<string>();
        for (int i = 0; i < All.Length; i++) if (pick[i]) chosen.Add(All[i]);
        using (new EditorGUI.DisabledScope(chosen.Count == 0))
            if (GUILayout.Button("Build selected scenes", GUILayout.Height(30)))
                Build(chosen.ToArray(), overwrite, openBaseAfter);
    }

    // ── 생성 ────────────────────────────────────────────────────────────────
    static string PathOf(string scene) => SceneFolder + "/" + scene + ".unity";

    public static void Build(IReadOnlyList<string> scenes, bool replace, bool openBase)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Tutorial] Leave Play mode before building scenes."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GamePrefab);
        if (!prefab)
        {
            EditorUtility.DisplayDialog("Physics Raid scenes",
                "Missing " + GamePrefab + ".\nRun Tools/Physics Raid/Generate UI Prefab first.", "OK");
            return;
        }

        EnsureFolder(SceneFolder);
        var juice = EnsureJuiceProfile();
        var days = EnsureDayCampaign();

        var built = new List<string>();
        try
        {
            for (int i = 0; i < scenes.Count; i++)
            {
                string name = scenes[i], path = PathOf(name);
                EditorUtility.DisplayProgressBar("Physics Raid scenes", name, (float)i / scenes.Count);
                if (File.Exists(path) && !replace) { Debug.Log($"[Tutorial] {path} exists, skipped."); continue; }

                bool game = name == Base || name == Complete;
                var scene = EditorSceneManager.NewScene(game ? NewSceneSetup.DefaultGameObjects : NewSceneSetup.EmptyScene, NewSceneMode.Single);
                switch (name)
                {
                    case Base: AddGame(prefab, scene); break;
                    case Lab1: AddLab1Module(); AddBench<Lab1Sandbox>("[BENCH] Lab 1 Ragdoll + Ballistics"); break;
                    case Lab2: AddLab2Module(juice); AddBench<Lab2Sandbox>("[BENCH] Lab 2 Weapon Juice"); break;
                    case Lab3: AddLab3Module(days); AddDesigner(days); break;
                    case Lab4: AddLab4Module(); AddBench<Lab4Sandbox>("[BENCH] Lab 4 Ending"); break;
                    case Complete:
                        AddGame(prefab, scene);
                        AddLab1Module(); AddLab2Module(juice); AddLab3Module(days); AddLab4Module();
                        break;
                }
                if (!EditorSceneManager.SaveScene(scene, path)) { Debug.LogError($"[Tutorial] Could not save {path}."); continue; }
                built.Add(name);
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (openBase && File.Exists(PathOf(Base))) EditorSceneManager.OpenScene(PathOf(Base), OpenSceneMode.Single);
        Debug.Log(built.Count > 0 ? $"[Tutorial] Built {built.Count} scene(s): {string.Join(", ", built)}" : "[Tutorial] No scenes were built.");
    }

    // 00_Base · 99_Complete: 기본 카메라는 RaidGame.Start 가 꺼 버리고, 태양(Directional Light)은 그대로 쓴다.
    static void AddGame(GameObject prefab, Scene scene)
    {
        var game = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        game.transform.SetSiblingIndex(0);
    }

    static GameObject Holder(string name)
    {
        var go = new GameObject(name);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return go;
    }

    static void AddBench<T>(string name) where T : RaidSandbox => Holder(name).AddComponent<T>();

    static void AddLab1Module()
    {
        var go = Holder("[MODULE] Ragdoll + Ballistics");
        go.AddComponent<RaidRagdollModule>();
        go.AddComponent<RaidBallisticsModule>();
    }

    static void AddLab2Module(RaidJuiceProfile profile)
    {
        Holder("[MODULE] Weapon Juice").AddComponent<RaidJuiceModule>().profile = profile;
    }

    static void AddLab3Module(RaidDayCampaign campaign)
    {
        Holder("[MODULE] Day Campaign").AddComponent<RaidDayModule>().campaign = campaign;
    }

    static void AddDesigner(RaidDayCampaign campaign)
    {
        // 디자이너는 원점에 있어야 한다 (표식 좌표 = 기지 좌표)
        var designer = Holder("[BENCH] Day Designer").AddComponent<RaidDayDesigner>();
        designer.campaign = campaign;
        designer.day = campaign && campaign.days != null && campaign.days.Length > 0 ? campaign.days[0] : null;
        if (designer.day) { designer.bays = designer.day.bays; designer.stationConsoles = designer.day.stationConsoles; }
    }

    static void AddLab4Module()
    {
        var ending = Holder("[MODULE] Ending").AddComponent<RaidEndingModule>();
        for (int i = 0; i < EndingOrbit.Length; i++)
        {
            var point = new GameObject("Path " + i).transform;
            point.SetParent(ending.transform, false);
            point.SetPositionAndRotation(EndingOrbit[i], Quaternion.LookRotation(ending.focus - EndingOrbit[i]));
        }
    }

    // ── 공용 에셋: 없을 때만 만든다 (있으면 그대로 연결) ──────────────────────
    static RaidJuiceProfile EnsureJuiceProfile()
    {
        var found = Find<RaidJuiceProfile>();
        if (found) return found;
        EnsureFolder(ResourceFolder);
        var profile = CreateInstance<RaidJuiceProfile>();
        AssetDatabase.CreateAsset(profile, ResourceFolder + "/RaidJuice.asset");
        Debug.Log("[Tutorial] Created " + ResourceFolder + "/RaidJuice.asset");
        return profile;
    }

    static RaidDayCampaign EnsureDayCampaign()
    {
        var found = Find<RaidDayCampaign>();
        if (found) return found;
        // 캠페인이 없으면 기본 Day 5개(Day01–Day05)와 Resources/RaidDays.asset 을 만든다
        return RaidTutorialDays.Create();
    }

    static T Find<T>() where T : Object
    {
        foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset) return asset;
        }
        return null;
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
