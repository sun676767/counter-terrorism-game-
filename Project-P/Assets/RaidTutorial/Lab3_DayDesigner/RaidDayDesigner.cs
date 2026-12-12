using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 3 · Day 디자이너 (테스트 벤치)
//  편집 모드  Day 를 표식(Marker)으로 불러와 Scene 뷰에서 W/E/R 로 배치하고 Save 로 에셋에 기록한다.
//             건물 벽은 RaidStation.Blueprint() 가 돌려준 충돌 상자를 기즈모로 그린다 (오브젝트 생성 없음).
//  플레이 모드 실제 건물 · 엄폐물 · 경비병을 지어 놓고 날아다니며 확인한다. 표식을 옮기면 미리보기가 따라온다.
//             빨간 선 = 지금 카메라를 볼 수 있는 경비병 (RaidBrain 과 같은 18 m 거리 + 가림 판정).
// 이 오브젝트는 게임에 옮기지 않는다. 게임에 붙이는 것은 [MODULE] Day Campaign 쪽이다.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class RaidDayDesigner : RaidSandbox
{
    public RaidDayCampaign campaign;
    public RaidDay day;
    [Range(1, 4)] public int bays = 1;
    public bool stationConsoles = true;
    [Header("Gizmos")]
    public bool showBlueprint = true;
    public bool showKeepClear = true;

    const float S = RaidStation.Storey;

    // ── 표식 ────────────────────────────────────────────────────────────────
    public Transform FindMarkerRoot() => transform.Find("Markers");
    public Transform EnsureMarkerRoot()
    {
        var root = FindMarkerRoot();
        if (root) return root;
        root = new GameObject("Markers").transform;
        root.SetParent(transform, false);
        return root;
    }
    public RaidCoverMarker[] CoverMarkers => GetComponentsInChildren<RaidCoverMarker>();
    public RaidGuardMarker[] GuardMarkers => GetComponentsInChildren<RaidGuardMarker>();
    public RaidObjectiveMarker ObjectiveMarker => GetComponentInChildren<RaidObjectiveMarker>();

    public static Vector3 DefaultSize(RaidCoverKind kind) => kind switch
    {
        RaidCoverKind.Crate => new Vector3(1.2f, 1.1f, 1.2f),
        RaidCoverKind.Barrier => new Vector3(2.4f, 1, .45f),
        RaidCoverKind.Wall => new Vector3(3, 2.8f, .3f),
        RaidCoverKind.Console => new Vector3(1.65f, 1, 1.12f),
        _ => new Vector3(.9f, 1.1f, .9f)
    };

    static RaidCoverMarker NewCover(Transform root, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        return go.AddComponent<RaidCoverMarker>();
    }

    static RaidGuardMarker NewGuard(Transform root, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        return go.AddComponent<RaidGuardMarker>();
    }

    public RaidCoverMarker AddCover(RaidCoverKind kind, Vector3 at)
    {
        var marker = NewCover(EnsureMarkerRoot(), $"Cover {CoverMarkers.Length + 1} ({kind})");
        marker.From(new RaidCoverSpec { kind = kind, position = RaidSite.Snap(at, bays), size = DefaultSize(kind) });
        return marker;
    }

    public RaidGuardMarker AddGuard(RaidRank rank, Vector3 at)
    {
        var marker = NewGuard(EnsureMarkerRoot(), $"Guard {GuardMarkers.Length + 1} ({rank})");
        var p = RaidSite.Snap(at, bays);
        marker.From(new RaidGuardSpec { rank = rank, position = p, yaw = 180, hasFlank = true, flank = p + Vector3.right * 1.5f });
        return marker;
    }

    // ── Day ↔ 표식 ──────────────────────────────────────────────────────────
    public void LoadDay(Action<GameObject> created = null, Action<GameObject> destroy = null)
    {
        if (!day) return;
        destroy ??= go =>
        {
            if (Application.isPlaying) { go.SetActive(false); Destroy(go); }
            else DestroyImmediate(go);
        };
        var root = EnsureMarkerRoot();
        for (int i = root.childCount - 1; i >= 0; i--) destroy(root.GetChild(i).gameObject);
        bays = day.bays; stationConsoles = day.stationConsoles;
        for (int i = 0; i < day.covers.Count; i++)
        {
            var marker = NewCover(root, $"Cover {i + 1} ({day.covers[i].kind})");
            marker.From(day.covers[i]);
            created?.Invoke(marker.gameObject);
        }
        for (int i = 0; i < day.guards.Count; i++)
        {
            var marker = NewGuard(root, $"Guard {i + 1} ({day.guards[i].rank})");
            marker.From(day.guards[i]);
            created?.Invoke(marker.gameObject);
        }
        var objective = new GameObject("Objective").AddComponent<RaidObjectiveMarker>();
        objective.transform.SetParent(root, false);
        objective.transform.SetPositionAndRotation(day.objectivePoint, Quaternion.Euler(0, day.objectiveYaw, 0));
        created?.Invoke(objective.gameObject);
    }

    public void SaveDay()
    {
        if (!day) return;
        day.bays = bays;
        day.stationConsoles = stationConsoles;
        day.covers = CoverMarkers.Select(m => m.ToSpec()).ToList();
        day.guards = GuardMarkers.Select(m => m.ToSpec()).ToList();
        var objective = ObjectiveMarker;
        if (objective)
        {
            day.objectivePoint = objective.transform.position;
            day.objectiveYaw = objective.transform.eulerAngles.y;
        }
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(day);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(day);
#endif
    }

    /// 모든 표식을 가장 가까운 바닥 높이에 붙인다.
    public void SnapAll()
    {
        foreach (var m in CoverMarkers) m.transform.position = RaidSite.Snap(m.transform.position, bays);
        foreach (var m in GuardMarkers)
        {
            m.transform.position = RaidSite.Snap(m.transform.position, bays);
            var flank = m.Flank;
            if (flank) flank.position = RaidSite.Snap(flank.position, bays);
        }
        var objective = ObjectiveMarker;
        if (objective) objective.transform.position = RaidSite.Snap(objective.transform.position, bays);
    }

    /// 아직 저장하지 않은 현재 표식 배치를 검사한다.
    public List<string> Validate()
    {
        var objective = ObjectiveMarker;
        var kind = day ? day.objective : RaidObjective.Sweep;
        var point = objective ? objective.transform.position : day ? day.objectivePoint : Vector3.zero;
        return RaidSite.Validate(kind, bays, stationConsoles, point,
            CoverMarkers.Select(m => m.ToSpec()).ToList(), GuardMarkers.Select(m => m.ToSpec()).ToList());
    }

    // ── 편집 모드 기즈모: 건물 청사진 ────────────────────────────────────────
    List<RaidStation.Solid> blueprint;
    int blueprintKey = -1;

    void OnDrawGizmos()
    {
        int key = bays * 2 + (stationConsoles ? 100 : 0);
        if (showBlueprint)
        {
            if (blueprint == null || key != blueprintKey)
            {
                blueprint = RaidStation.Blueprint(bays * 2, stationConsoles);
                blueprintKey = key;
            }
            foreach (var s in blueprint)
            {
                if (s.size.x > 40 || s.center.y > 7) continue; // 마당 바닥과 지붕은 생략
                bool slab = s.size.y < .3f;
                Gizmos.matrix = Matrix4x4.TRS(s.center, s.rotation, Vector3.one);
                Gizmos.color = slab ? new Color(.45f, .58f, .58f, .16f) : new Color(.76f, .86f, .83f, .6f);
                if (slab) Gizmos.DrawCube(Vector3.zero, s.size);
                else Gizmos.DrawWireCube(Vector3.zero, s.size);
            }
            Gizmos.matrix = Matrix4x4.identity;
        }
        if (showKeepClear)
            foreach (var (_, zone) in RaidSite.KeepClear(bays))
            {
                Gizmos.color = new Color(1, .55f, .2f, .1f); Gizmos.DrawCube(zone.center, zone.size);
                Gizmos.color = new Color(1, .55f, .2f, .45f); Gizmos.DrawWireCube(zone.center, zone.size);
            }
        Gizmos.color = new Color(.4f, .95f, .8f);
        Gizmos.DrawWireSphere(RaidStation.Insertion + Vector3.up * .9f, .45f);
        Vector3 last = RaidStation.Extraction + Vector3.forward * 2.4f;
        for (int i = 1; i <= 48; i++)
        {
            float a = i * Mathf.PI * 2 / 48;
            Vector3 next = RaidStation.Extraction + new Vector3(Mathf.Sin(a), .02f, Mathf.Cos(a)) * 2.4f;
            Gizmos.DrawLine(last, next); last = next;
        }
#if UNITY_EDITOR
        var style = new GUIStyle { normal = { textColor = new Color(.85f, .95f, .9f) }, fontStyle = FontStyle.Bold };
        for (int floor = 0; floor < 2; floor++)
            for (int bay = 0; bay < bays; bay++)
                UnityEditor.Handles.Label(new Vector3(-4.3f, floor * S + 2.7f, bay * 10), $"L{floor + 1} · BAY {bay + 1}", style);
        UnityEditor.Handles.Label(RaidStation.Insertion + Vector3.up * 1.6f, "INSERTION", style);
        UnityEditor.Handles.Label(RaidStation.Extraction + Vector3.up * .4f, "EXTRACTION", style);
#endif
    }

    // ── 플레이 모드 미리보기 ─────────────────────────────────────────────────
    LabRig rig;
    RaidRules rules;
    Transform stage;
    int stageKey = -1;
    readonly Dictionary<RaidCoverMarker, (GameObject view, RaidCoverSpec spec)> coverViews = new();
    readonly Dictionary<RaidGuardMarker, (RaidBody view, RaidRank rank)> guardViews = new();
    Transform[] sightLines;
    int exposed;
    List<string> issues = new();
    float nextCheck;
    string status = "";

    protected override void Build()
    {
        rules = Resources.Load<RaidRules>("Campaign");
        rig = LabRig.Create(transform, new Vector3(10, 7.5f, -16), -28, 15);
        if (day) RaidAtmosphere.Of(day).Apply();
        sightLines = new Transform[16];
        for (int i = 0; i < sightLines.Length; i++)
        {
            var line = LabKit.Decal("Sight line", PrimitiveType.Cube, rig.transform, Vector3.zero, Vector3.one, new Color(1, .25f, .2f));
            line.layer = 2;
            line.SetActive(false);
            sightLines[i] = line.transform;
        }
    }

    void RebuildStage()
    {
        if (stage) Destroy(stage.gameObject);
        coverViews.Clear(); guardViews.Clear();
        stage = new GameObject("Preview station").transform;
        stage.SetParent(transform, false);
        new RaidStation(stage, bays * 2, rig.Font, stationConsoles);
        stageKey = bays * 2 + (stationConsoles ? 100 : 0);
    }

    void LateUpdate()
    {
        if (stageKey != bays * 2 + (stationConsoles ? 100 : 0)) RebuildStage();
        SyncCovers();
        SyncGuards();
        Physics.SyncTransforms(); // 방금 옮긴 엄폐물 · 경비병을 이번 프레임 시야 판정에 반영
        Exposure();
        if (Time.unscaledTime >= nextCheck) { issues = Validate(); nextCheck = Time.unscaledTime + .5f; }
    }

    void SyncCovers()
    {
        var alive = new HashSet<RaidCoverMarker>(CoverMarkers);
        foreach (var dead in coverViews.Keys.Where(k => !k || !alive.Contains(k)).ToList())
        {
            if (coverViews[dead].view) Destroy(coverViews[dead].view);
            coverViews.Remove(dead);
        }
        foreach (var marker in alive)
        {
            var spec = marker.ToSpec();
            if (!coverViews.TryGetValue(marker, out var entry) || !entry.view || entry.spec.kind != spec.kind || (entry.spec.size - spec.size).sqrMagnitude > 1e-6f)
            {
                if (entry.view) Destroy(entry.view);
                entry = (RaidCoverBuilder.Build(stage, spec), spec);
                coverViews[marker] = entry;
            }
            // 표식은 월드 좌표이므로 미리보기도 월드 좌표로 맞춘다 (경비병과 같은 방식)
            entry.view.transform.SetPositionAndRotation(spec.position, Quaternion.Euler(0, spec.yaw, 0));
        }
    }

    void SyncGuards()
    {
        var alive = new HashSet<RaidGuardMarker>(GuardMarkers);
        foreach (var dead in guardViews.Keys.Where(k => !k || !alive.Contains(k)).ToList())
        {
            if (guardViews[dead].view) Destroy(guardViews[dead].view.gameObject);
            guardViews.Remove(dead);
        }
        foreach (var marker in alive)
        {
            if (!guardViews.TryGetValue(marker, out var entry) || !entry.view || entry.rank != marker.rank)
            {
                if (entry.view) Destroy(entry.view.gameObject);
                var body = new GameObject("Preview guard").AddComponent<RaidBody>();
                body.transform.SetParent(stage, false);
                body.transform.SetPositionAndRotation(marker.transform.position, Quaternion.Euler(0, marker.transform.eulerAngles.y, 0));
                body.commander = marker.rank == RaidRank.Commander;
                body.Build(marker.rank != RaidRank.Guard, rules);
                guardViews[marker] = (body, marker.rank);
            }
            else entry.view.transform.SetPositionAndRotation(marker.transform.position, Quaternion.Euler(0, marker.transform.eulerAngles.y, 0));
        }
    }

    // RaidBrain.Observe 와 같은 판정: 머리(가슴 + 0.24 m)에서 눈까지 18 m 이내이고 가로막는 것이 없다
    void Exposure()
    {
        exposed = 0;
        Vector3 eye = rig.Eye.transform.position;
        foreach (var (body, _) in guardViews.Values)
        {
            if (!body) continue;
            Vector3 head = body.chest.position + Vector3.up * .24f;
            Vector3 delta = eye - head;
            if (delta.sqrMagnitude > RaidGuardMarker.SightRange * RaidGuardMarker.SightRange || Blocked(head, eye, body.transform)) continue;
            if (exposed < sightLines.Length)
            {
                Vector3 end = eye - delta.normalized * .9f;
                var line = sightLines[exposed];
                line.gameObject.SetActive(true);
                line.SetPositionAndRotation((head + end) * .5f, Quaternion.LookRotation(end - head));
                line.localScale = new Vector3(.025f, .025f, (end - head).magnitude);
            }
            exposed++;
        }
        for (int i = exposed; i < sightLines.Length; i++) sightLines[i].gameObject.SetActive(false);
    }

    static bool Blocked(Vector3 from, Vector3 to, Transform self)
    {
        Vector3 delta = to - from;
        foreach (var hit in Physics.RaycastAll(from, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(self)) return true;
        return false;
    }

    void OnGUI()
    {
        LabGui.Begin(new Rect(12, 12, 380, 520), "LAB 3  ·  DAY DESIGNER   (preview)");
        if (day) LabGui.Text($"<b>{day.name}</b>  “{day.title}”   {day.objective} / {day.difficulty}");
        else LabGui.Text("No Day asset selected on the designer.");
        LabGui.Text($"Bays {bays}    covers {coverViews.Count}    guards {guardViews.Count}");
        LabGui.Text(exposed > 0 ? $"<color=#ff8a70><b>Seen by {exposed} guard(s)</b></color>  (red lines)" : "<color=#7fe3c8>Hidden from every guard</color>");
        LabGui.Space();
        if (issues.Count == 0) LabGui.Text("<color=#7fe3c8>No layout problems.</color>");
        else foreach (var issue in issues.Take(7)) LabGui.Text("• " + issue);
        if (issues.Count > 7) LabGui.Hint($"… {issues.Count - 7} more");
        LabGui.Space();
        if (day && LabGui.Button("Save markers  →  Day asset")) { SaveDay(); status = $"Saved {day.name} at {DateTime.Now:HH:mm:ss}"; }
        if (day && LabGui.Button("Reload Day  →  markers")) { LoadDay(); status = "Reloaded markers from the asset."; }
        if (status.Length > 0) LabGui.Hint(status);
        LabGui.Space();
        LabGui.Hint("Move markers in the Scene view: the preview follows.\nMarker edits made in Play mode are lost when you stop — Save first.");
        LabGui.Hint("RMB look · WASD/QE fly · Shift fast");
        LabGui.End();
    }
}
