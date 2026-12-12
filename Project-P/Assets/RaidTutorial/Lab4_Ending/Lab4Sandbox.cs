using UnityEngine;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 4 테스트 벤치 — 엔딩 리허설.
// Day 5(4칸 건물, 밤)의 마지막 방에서 폭탄을 막 해체한 상황을 만들어 놓고 엔딩만 반복 재생한다.
// [MODULE] Ending 의 자식 Path 0..n 을 Scene 뷰에서 옮기면 다음 재생에 바로 반영된다.
// (팁: Scene 카메라를 원하는 구도로 맞춘 뒤 Path 를 선택하고 Ctrl+Shift+F = Align With View)
// ─────────────────────────────────────────────────────────────────────────────
public sealed class Lab4Sandbox : RaidSandbox
{
    [TextArea(3, 6)]
    public string notes = "Lab 4 rehearsal. Press P to play the ending with the fake record below. " +
                          "Add this scene to 00_Base (or drag the [MODULE] object into it) to play it after the final day.";
    [Range(1, 4)] public int bays = 4;
    public RaidRecord fakeRecord = new()
    {
        deployments = 9, failures = 3, rounds = 412, hits = 157, kills = 31, grenades = 7, rockets = 3, seconds = 1453, credits = 870
    };

    LabRig rig;
    RaidEndingModule ending;
    Transform debris;
    Vector3 startPosition, device;
    float startYaw, startPitch;
    string status = "Press P (or the button) to play the ending.";

    protected override void Build()
    {
        ending = FindAnyObjectByType<RaidEndingModule>(FindObjectsInactive.Include);
        device = RaidStation.DefaultObjective(bays * 2);
        startPosition = device + new Vector3(2.4f, 1.61f, -1.6f);
        startYaw = -60; startPitch = 18;
        rig = LabRig.Create(transform, startPosition, startYaw, startPitch);
        var station = new GameObject("Rehearsal station").transform;
        station.SetParent(transform, false);
        new RaidStation(station, bays * 2, rig.Font);
        // 해체된 폭탄 (RaidGame 의 Relay device 와 같은 모양)
        var relay = new GameObject("Relay device (disarmed)").transform;
        relay.SetParent(station, false); relay.position = device;
        LabKit.Decal("Transit case", PrimitiveType.Cube, relay, new Vector3(0, .39f, 0), new Vector3(.84f, .78f, .52f), new Color(.17f, .25f, .26f));
        LabKit.Decal("Amber lid", PrimitiveType.Cube, relay, new Vector3(0, .80f, 0), new Vector3(.87f, .08f, .55f), new Color(.89f, .49f, .2f));
        LabKit.Decal("Status screen", PrimitiveType.Cube, relay, new Vector3(0, .62f, -.27f), new Vector3(.58f, .19f, .025f), new Color(.21f, .89f, .76f));
        // Day 5 의 밤하늘에서 출발해야 새벽으로 바뀌는 대비가 보인다
        new RaidAtmosphere
        {
            fog = new Color(.14f, .18f, .26f), density = .02f, sun = new Color(.55f, .65f, .95f), intensity = .45f,
            sunRotation = Quaternion.Euler(40, 150, 0)
        }.Apply();
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys != null && keys.pKey.wasPressedThisFrame) Play();
        rig.controlCamera = !(ending && ending.Playing);
    }

    void Play()
    {
        if (!ending) { status = "The [MODULE] Ending object is missing from this scene."; return; }
        if (!ending.isActiveAndEnabled || ending.Playing) return;
        status = "Playing…  Esc / Space skips to the end card.";
        DropDebris();
        rig.controlCamera = false;
        ending.Rehearse(rig, fakeRecord, () =>
        {
            status = $"Finished with “{ending.LastChoice}”. Press P to play again.";
            var eye = rig.Eye.transform;
            eye.SetParent(rig.transform, true);
            eye.position = startPosition;
            rig.Eye.fieldOfView = rig.baseFov;
            rig.yaw = startYaw; rig.pitch = startPitch;
            rig.controlCamera = true;
        });
    }

    // 슬로 모션(STEP 2)이 눈에 보이도록 폭탄 위로 잔해 상자를 떨어뜨린다
    void DropDebris()
    {
        if (debris) Destroy(debris.gameObject);
        debris = new GameObject("Debris").transform;
        debris.SetParent(transform, false);
        for (int i = 0; i < 8; i++)
        {
            var offset = new Vector3(Random.Range(-.5f, .5f), 1.6f + i * .32f, Random.Range(-.5f, .5f));
            var crate = LabKit.Block("Debris crate", debris, device + offset, Vector3.one * .26f, LabKit.Orange, Random.Range(0, 90f));
            var body = crate.AddComponent<Rigidbody>();
            body.mass = 2; body.angularVelocity = Random.insideUnitSphere * 6;
        }
    }

    void OnGUI()
    {
        if (ending && ending.Playing) return;
        LabGui.Begin(new Rect(12, 12, 360, 300), "LAB 4  ·  ENDING REHEARSAL");
        if (ending) ending.enabled = LabGui.Toggle("Ending module  (IRaidEnding)", ending.enabled);
        if (LabGui.Button("▶  Play ending   (P)")) Play();
        LabGui.Text(status);
        LabGui.Space();
        if (ending)
        {
            LabGui.Text($"Path points: {ending.transform.childCount}   flight {ending.flightSeconds:0} s   slow ×{ending.slowScale:0.00}");
            LabGui.Text($"Saved record: {ending.Record.kills} kills, {ending.Record.deployments} deployments");
        }
        LabGui.Space();
        LabGui.Hint("Move [MODULE] Ending ▸ Path children in the Scene view to reshape the flight.\nRMB look · WASD/QE fly · Shift fast");
        LabGui.End();
    }
}
