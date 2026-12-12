using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 1 테스트 벤치 — 게임 없이 랩돌과 탄도 예측만 따로 시험한다.
//  · 더미를 클릭하면 게임의 Fire() → Hurt() → Fall() 과 같은 순서로 쓰러뜨린다.
//  · G 를 누르고 있으면 수류탄 충전, 떼면 투척. H 는 로켓 조준/발사.
//  · 패널에서 모듈을 끄고 켜며 "기본 게임"과 "모듈 적용" 차이를 비교한다.
//  · 해석해(포물선 공식)와 수치해(RaidFlight 적분)를 나란히 그려 오차를 잰다.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class Lab1Sandbox : RaidSandbox
{
    [TextArea(3, 6)]
    public string notes = "Lab 1 bench. Play this scene alone to test the ragdoll and forecast modules. " +
                          "Add this scene to 00_Base (or drag the [MODULE] object into it) to apply them to the game.";
    public float shotImpulse = 9;
    // 정면 투척선(x = 0)은 비워 둔다: 실험 1-4 의 해석해 비교가 더미에 가로막히지 않도록
    public Vector3[] dummySpots = { new(-2.5f, 0, 2), new(1.4f, 0, 5), new(2.8f, 0, 9), new(-5.5f, 1.2f, 12) };
    public bool showHitVolumes = true;

    LabRig rig;
    RaidRules rules;
    RaidEffects effects;
    readonly List<RaidBody> dummies = new();
    Transform props;
    Transform[] analytic;
    RaidRagdollModule ragdoll;
    RaidBallisticsModule ballistics;
    Vector3 defaultGravity;
    float gravityScale = 1, chargeOverride, holdStart;
    bool charging, analyticOverlay = true;
    string shotReport = "Click a dummy to shoot it.", throwReport = "Hold G and release to throw.";
    // 해석해 vs 수치해 비교 결과
    float v0, angle, analyticRange, analyticTime, simRange, simTime;
    bool simHitObstacle, aiming;
    Vector3 predictedBlast;

    protected override void Build()
    {
        rules = Resources.Load<RaidRules>("Campaign");
        defaultGravity = Physics.gravity;
        rig = LabRig.Create(transform, new Vector3(0, 1.61f, -6), 0, 6);
        ragdoll = FindAnyObjectByType<RaidRagdollModule>(FindObjectsInactive.Include);
        ballistics = FindAnyObjectByType<RaidBallisticsModule>(FindObjectsInactive.Include);

        var world = rig.transform;
        LabKit.Floor(world, 80, new Vector3(0, 0, 10));
        LabKit.Ruler(world, rig.Font, new Vector3(0, 0, -6), 6);
        LabKit.Block("Bounce wall", world, new Vector3(0, 0, 21), new Vector3(14, 3.2f, .4f), LabKit.Concrete);
        LabKit.Block("Low wall", world, new Vector3(6, 0, 10), new Vector3(4, 1, .35f), LabKit.Blue);
        LabKit.Block("Ledge", world, new Vector3(-5.5f, 0, 12), new Vector3(3, 1.2f, 2.4f), LabKit.Dark);
        var ramp = LabKit.Block("Ramp", world, new Vector3(6, -.4f, 16), new Vector3(3, .4f, 5), LabKit.Iron);
        ramp.transform.localRotation = Quaternion.Euler(-14, 0, 0);
        LabKit.Sign(world, rig.Font, "LAB 1  /  RAGDOLL + BALLISTICS", new Vector3(0, 3.7f, 20.7f), Quaternion.identity, .55f, LabKit.Cream);

        effects = world.gameObject.AddComponent<RaidEffects>();
        effects.Prepare();
        analytic = new Transform[40];
        for (int i = 0; i < analytic.Length; i++)
        {
            analytic[i] = LabKit.Decal("Analytic dot", PrimitiveType.Sphere, world, Vector3.zero, Vector3.one * .045f, LabKit.Amber).transform;
            analytic[i].gameObject.SetActive(false);
        }
    }

    // Start 는 씬의 모든 OnEnable(= 모듈 등록) 다음에 불린다 → 더미가 랩돌 모듈을 확실히 찾는다
    void Start() => Respawn();

    void Respawn()
    {
        foreach (var d in dummies) if (d) Destroy(d.gameObject);
        dummies.Clear();
        if (props) Destroy(props.gameObject);
        props = new GameObject("Physics props").transform;
        props.SetParent(rig.transform, false);
        foreach (var spot in dummySpots)
        {
            var body = new GameObject("Test dummy").AddComponent<RaidBody>();
            body.transform.SetParent(rig.transform, false);
            body.transform.SetPositionAndRotation(spot, Quaternion.Euler(0, 180, 0));
            body.Build(false, rules); // 랩돌 모듈이 켜져 있으면 여기서 Rig() 가 불린다
            dummies.Add(body);
        }
        for (int i = 0; i < 6; i++) // 폭발 확인용 상자 더미
        {
            var crate = LabKit.Block("Crate", props, new Vector3(3.2f + (i % 3) * .62f, (i / 3) * .6f, 4), Vector3.one * .58f, LabKit.Orange);
            crate.AddComponent<Rigidbody>().mass = 6;
        }
    }

    void Update()
    {
        var keys = Keyboard.current; var mouse = Mouse.current;
        if (keys == null || mouse == null) return;
        Physics.gravity = defaultGravity * gravityScale;
        if (keys.rKey.wasPressedThisFrame) Respawn();

        // ① 클릭 사격 — RaidGame.Fire() 의 히트스캔 부분과 같은 순서
        Vector2 pointer = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame && !LabGui.Contains(pointer))
        {
            Ray ray = rig.Eye.ScreenPointToRay(pointer);
            if (Physics.Raycast(ray, out var hit, 150, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Vector3 push = ray.direction * shotImpulse;
                var body = hit.collider.GetComponentInParent<RaidBody>();
                if (body) body.Fall(hit.point, push);
                if (hit.rigidbody && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(push, hit.point, ForceMode.Impulse);
                effects.Trace(ray.origin + ray.direction * .4f, hit.point, Color.yellow);
                shotReport = $"Hit <b>{hit.collider.name}</b> at {hit.distance:0.0} m" +
                             (body ? (RaidModule.Get<IRaidRagdoll>() != null ? "  → ragdoll" : "  → rigid topple") : "");
            }
        }

        // ② 수류탄 — RaidGame.Update() 의 Lob 분기와 같은 충전 공식
        if (keys.gKey.wasPressedThisFrame) { charging = true; holdStart = Time.time; }
        float charge = charging ? RaidFlight.Charge(Time.time - holdStart) : chargeOverride > 0 ? chargeOverride : -1;
        aiming = charge >= 0;
        var launch = RaidFlight.Launch(rig.Eye.transform.position, rig.Eye.transform.forward, true, Mathf.Max(0, charge));
        var forecast = RaidModule.Get<IRaidForecast>();
        if (aiming) { forecast?.Show(rig, launch, rules.weapons[2].radius); Analyze(launch); }
        else if (!keys.hKey.isPressed) forecast?.Hide();
        for (int i = 0; i < analytic.Length; i++) analytic[i].gameObject.SetActive(aiming && analyticOverlay);
        if (charging && keys.gKey.wasReleasedThisFrame)
        {
            charging = false;
            predictedBlast = Predict(launch);
            var canister = RaidArt.Model("Canister", rig.transform);
            canister.AddComponent<RaidShot>().Launch(launch, point => Detonate(point, rules.weapons[2]));
        }

        // ③ 로켓 — H 를 누르는 동안 조준 표시, 떼면 발사
        var rocket = RaidFlight.Launch(rig.Eye.transform.position, rig.Eye.transform.forward, false, 0);
        if (keys.hKey.isPressed && !aiming) forecast?.Show(rig, rocket, rules.weapons[3].radius);
        if (keys.hKey.wasReleasedThisFrame)
        {
            predictedBlast = Predict(rocket);
            var shell = RaidGame.Shape("Rocket", PrimitiveType.Capsule, rig.transform, rocket.position, new Vector3(.09f, .16f, .09f), LabKit.Orange);
            shell.GetComponent<Collider>().enabled = false; shell.transform.up = rocket.velocity;
            shell.AddComponent<RaidShot>().Launch(rocket, point => Detonate(point, rules.weapons[3]));
        }
    }

    // 실제 비행과 같은 적분기로 끝까지 돌린 지점 (모듈 유무와 상관없이 오차 검증용)
    static Vector3 Predict(RaidFlight flight)
    {
        if (flight.lob) while (!flight.done) flight.Tick();
        else flight.PredictRocket();
        return flight.position;
    }

    // RaidGame.Blast() 와 같은 감쇠 공식:  피해 = power·(1 − 0.5·d/r),  밀기 방향 = (d̂ + 0.35·up)
    void Detonate(Vector3 center, RaidRules.Weapon w)
    {
        effects.Blast(center, w.radius);
        int downed = 0;
        foreach (var body in dummies)
        {
            if (!body) continue;
            Vector3 delta = body.chest.position - center;
            if (delta.magnitude >= w.radius) continue;
            if (!body.Down) downed++;
            body.Fall(body.chest.position, (delta.normalized + Vector3.up * .35f) * w.impulse);
        }
        foreach (var c in Physics.OverlapSphere(center, w.radius))
            if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic)
                c.attachedRigidbody.AddExplosionForce(w.impulse, center, w.radius, .8f, ForceMode.Impulse);
        throwReport = $"{w.label} burst {Vector3.Distance(center, predictedBlast) * 100:0.0} cm from the forecast, {downed} dummies down";
    }

    // 평평한 바닥(y=0) 기준 해석해:  y(t) = h + v_y t − ½ g t² = 0  →  t = (v_y + √(v_y² + 2gh)) / g
    void Analyze(RaidFlight launch)
    {
        Vector3 v = launch.velocity;
        float g = -Physics.gravity.y;
        float h = launch.position.y - RaidFlight.Radius; // 공(반지름 r)의 중심이 r 높이에 닿는 순간이 착지
        Vector3 flat = new(v.x, 0, v.z);
        v0 = v.magnitude;
        angle = Mathf.Atan2(v.y, flat.magnitude) * Mathf.Rad2Deg;
        analyticTime = (v.y + Mathf.Sqrt(v.y * v.y + 2 * g * h)) / g;
        analyticRange = flat.magnitude * analyticTime;
        for (int i = 0; i < analytic.Length; i++)
        {
            float t = analyticTime * (i + 1) / analytic.Length;
            analytic[i].position = launch.position + v * t + .5f * Physics.gravity * t * t;
        }
        // 수치해: 첫 번째 접촉까지 RaidFlight 를 돌린다 (반암시적 오일러, dt = 1/60 s)
        var f = launch;
        while (!f.done && !f.contact) f.Tick();
        simRange = Vector3.ProjectOnPlane(f.position - launch.position, Vector3.up).magnitude;
        simTime = f.age;
        simHitObstacle = !f.contact || f.normal.y < .9f || f.position.y > RaidFlight.Radius + .05f;
    }

    void OnGUI()
    {
        LabGui.Begin(new Rect(12, 12, 360, 560), "LAB 1  ·  RAGDOLL & BALLISTICS");
        if (ragdoll) ragdoll.enabled = LabGui.Toggle("Ragdoll module  (IRaidRagdoll)", ragdoll.enabled);
        if (ballistics) ballistics.enabled = LabGui.Toggle("Ballistics module  (IRaidForecast)", ballistics.enabled);
        if (!ragdoll || !ballistics) LabGui.Hint("The [MODULE] object is missing from this scene.");
        LabGui.Space();
        shotImpulse = LabGui.Slider("Shot impulse", shotImpulse, 0, 40, "0.0");
        if (ragdoll)
        {
            ragdoll.twist = LabGui.Slider("Joint twist", ragdoll.twist, 0, 90, "0");
            ragdoll.swing1 = LabGui.Slider("Joint swing 1", ragdoll.swing1, 0, 90, "0");
            ragdoll.swing2 = LabGui.Slider("Joint swing 2", ragdoll.swing2, 0, 90, "0");
            LabGui.Hint("Joint limits apply to newly rigged dummies: press R.");
        }
        gravityScale = LabGui.Slider("Gravity × ", gravityScale, .2f, 2f);
        chargeOverride = LabGui.Slider("Charge (0 = hold G)", chargeOverride, 0, 1);
        analyticOverlay = LabGui.Toggle("Analytic parabola overlay (amber)", analyticOverlay);
        LabGui.Space();
        if (aiming)
        {
            LabGui.Text($"v₀ = {v0:0.00} m/s     θ = {angle:0.0}°");
            LabGui.Text($"Analytic   R = {analyticRange:0.00} m   t = {analyticTime:0.000} s");
            LabGui.Text(simHitObstacle
                ? "Simulated  first contact is an obstacle"
                : $"Simulated  R = {simRange:0.00} m   t = {simTime:0.000} s");
            if (!simHitObstacle) LabGui.Text($"Error  {(simRange - analyticRange) * 100:+0.0;-0.0} cm  (semi-implicit Euler, dt = 1/60)");
        }
        else LabGui.Hint("Hold G (or raise Charge) to compare the analytic and simulated arcs.");
        LabGui.Space();
        LabGui.Text(shotReport);
        LabGui.Text(throwReport);
        LabGui.Space();
        LabGui.Hint("LMB shoot · RMB look · WASD/QE fly · Shift fast\nHold G throw grenade · hold H aim rocket · R reset");
        LabGui.End();
    }

    void OnDestroy()
    {
        if (defaultGravity != Vector3.zero) Physics.gravity = defaultGravity;
    }

    void OnDrawGizmos()
    {
        if (!showHitVolumes) return;
        Gizmos.color = new Color(.4f, .95f, .8f, .8f);
        foreach (var body in dummies)
        {
            if (!body) continue;
            foreach (var c in body.GetComponentsInChildren<CapsuleCollider>())
            {
                if (!c.enabled) continue;
                Vector3 axis = c.transform.TransformDirection(c.direction == 0 ? Vector3.right : c.direction == 1 ? Vector3.up : Vector3.forward);
                Vector3 center = c.transform.TransformPoint(c.center);
                float half = Mathf.Max(0, c.height * .5f - c.radius);
                Gizmos.DrawWireSphere(center + axis * half, c.radius);
                Gizmos.DrawWireSphere(center - axis * half, c.radius);
                Gizmos.DrawLine(center + axis * half, center - axis * half);
            }
        }
    }
}
