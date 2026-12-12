using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// LAB 3 · Day 디자이너 인스펙터: Day 고르기 · 불러오기 · 저장 · 표식 추가 · 실시간 검사
[CustomEditor(typeof(RaidDayDesigner))]
public sealed class RaidDayDesignerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var designer = (RaidDayDesigner)target;
        EditorGUILayout.HelpBox(
            "1) Day 를 고르고 [Load] — 표식(Marker)이 생깁니다.\n" +
            "2) Scene 뷰에서 W(이동) · E(회전) · R(크기)로 배치합니다. Ctrl+D 로 복제.\n" +
            "3) [Save] — Day 에셋에 기록됩니다. ▶ Play 로 걸어 다니며 확인하세요.\n" +
            "게임에 붙이는 것은 이 오브젝트가 아니라 [MODULE] Day Campaign 입니다.", MessageType.Info);

        if (designer.transform.position != Vector3.zero || designer.transform.rotation != Quaternion.identity || designer.transform.lossyScale != Vector3.one)
        {
            EditorGUILayout.HelpBox("디자이너 오브젝트는 원점(위치 0 · 회전 0 · 크기 1)에 있어야 합니다. 표식 좌표가 곧 기지 좌표입니다.", MessageType.Error);
            if (GUILayout.Button("Reset designer transform"))
            {
                Undo.RecordObject(designer.transform, "Reset designer");
                designer.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                designer.transform.localScale = Vector3.one;
            }
        }
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("campaign"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("day"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("bays"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("stationConsoles"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("showBlueprint"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("showKeepClear"));
        serializedObject.ApplyModifiedProperties();

        if (designer.campaign && designer.campaign.days != null && designer.campaign.days.Length > 0)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Campaign days", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < designer.campaign.days.Length; i++)
            {
                var day = designer.campaign.days[i];
                if (!day) continue;
                var old = GUI.backgroundColor;
                if (day == designer.day) GUI.backgroundColor = new Color(.5f, 1, .85f);
                if (GUILayout.Button($"Day {i + 1}"))
                {
                    Undo.RecordObject(designer, "Pick day");
                    designer.day = day;
                    Load(designer);
                }
                GUI.backgroundColor = old;
            }
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(!designer.day))
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Load  Day → markers", GUILayout.Height(28))) Load(designer);
            if (GUILayout.Button("Save  markers → Day", GUILayout.Height(28))) Save(designer);
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Add at the Scene view pivot", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        foreach (RaidCoverKind kind in System.Enum.GetValues(typeof(RaidCoverKind)))
            if (GUILayout.Button("+ " + kind)) Select(designer.AddCover(kind, Pivot()).gameObject, "Add cover");
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        foreach (RaidRank rank in System.Enum.GetValues(typeof(RaidRank)))
            if (GUILayout.Button("+ " + rank)) Select(designer.AddGuard(rank, Pivot()).gameObject, "Add guard");
        if (GUILayout.Button("+ Objective") && !designer.ObjectiveMarker)
        {
            var objective = new GameObject("Objective").AddComponent<RaidObjectiveMarker>();
            objective.transform.SetParent(designer.EnsureMarkerRoot(), false);
            objective.transform.position = RaidSite.Snap(Pivot(), designer.bays);
            Select(objective.gameObject, "Add objective");
        }
        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("Snap every marker to the nearest floor"))
        {
            Undo.RecordObjects(designer.GetComponentsInChildren<Transform>(), "Snap markers");
            designer.SnapAll();
        }

        EditorGUILayout.Space();
        var issues = designer.Validate();
        EditorGUILayout.LabelField($"Layout check  ·  covers {designer.CoverMarkers.Length}  ·  guards {designer.GuardMarkers.Length}", EditorStyles.boldLabel);
        if (issues.Count == 0) EditorGUILayout.HelpBox("문제 없음 — 통로가 열려 있고 모든 경비병이 바닥 위에 서 있습니다.", MessageType.None);
        foreach (var issue in issues) EditorGUILayout.HelpBox(issue, MessageType.Warning);
        if (Application.isPlaying)
            EditorGUILayout.HelpBox("플레이 모드에서 옮긴 표식은 정지하면 되돌아갑니다. 정지하기 전에 Save 하세요.", MessageType.Error);
    }

    void OnSceneGUI() => Repaint(); // 표식을 끄는 동안 검사 결과를 갱신

    static Vector3 Pivot() => SceneView.lastActiveSceneView ? SceneView.lastActiveSceneView.pivot : Vector3.zero;

    static void Select(GameObject created, string label)
    {
        Undo.RegisterCreatedObjectUndo(created, label);
        Selection.activeGameObject = created;
    }

    static void Load(RaidDayDesigner designer)
    {
        if (Application.isPlaying) { designer.LoadDay(); return; }
        int group = Undo.GetCurrentGroup();
        Undo.RegisterCompleteObjectUndo(designer, "Load day");
        designer.LoadDay(go => Undo.RegisterCreatedObjectUndo(go, "Load day"), Undo.DestroyObjectImmediate);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(designer.gameObject.scene);
    }

    static void Save(RaidDayDesigner designer)
    {
        Undo.RecordObject(designer.day, "Save day");
        designer.SaveDay();
        Debug.Log($"[Lab 3] Saved {designer.day.name}: {designer.day.covers.Count} covers, {designer.day.guards.Count} guards.", designer.day);
    }
}

// Day 에셋 인스펙터: 기본 필드 + 요약 + 검사 결과
[CustomEditor(typeof(RaidDay))]
public sealed class RaidDayEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var day = (RaidDay)target;
        EditorGUILayout.HelpBox($"{day.bays} bay(s)  ·  {day.covers.Count} covers  ·  {day.guards.Count} guards " +
                                $"({day.guards.Count(g => g.rank == RaidRank.Elite)} elite, {day.guards.Count(g => g.rank == RaidRank.Commander)} commander)\n" +
                                "배치는 03_Lab_DayDesigner 씬에서 편집하세요.", MessageType.Info);
        DrawDefaultInspector();
        var issues = day.Validate();
        EditorGUILayout.Space();
        if (issues.Count == 0) EditorGUILayout.HelpBox("Layout check: 문제 없음", MessageType.None);
        foreach (var issue in issues) EditorGUILayout.HelpBox(issue, MessageType.Warning);
    }
}
