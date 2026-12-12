using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 2 테스트 벤치 — 사격장. RaidGame 의 무기 처리(Fire · Hurt · Blast)를 축약해 옮겨왔고,
// 같은 순간에 같은 훅(OnFire · OnImpact · OnKill · OnBlast · OnHurt)을 보낸다.
// 그래서 여기서 손맛을 다듬은 RaidJuiceModule 을 그대로 게임에 붙이면 똑같이 동작한다.
//   J  주스 모듈 켜기/끄기 (A/B 비교)     T  슬로 모션     B  제동기(Brake) 장착
//   H  피격 시뮬레이션                    R  사격장 초기화  Tab  커서 풀기 (패널 조작)
// ─────────────────────────────────────────────────────────────────────────────
public sealed class Lab2Sandbox : RaidSandbox
{
    [TextArea(3, 6)]
    public string notes = "Lab 2 range. Tune RaidJuice (Inspector) while playing; values apply live. " +
                          "Add this scene to 00_Base (or drag the [MODULE] object into it) to apply the juice to the game.";
    public Vector3[] targetSpots = { new(-3, 0, 8), new(0, 0, 13), new(3, 0, 18), new(-2, 0, 24), new(2.5f, 0, 30) };

    LabRig rig;
    RaidRules rules;
    RaidEffects effects;
    RaidJuiceModule juice;
    readonly RaidInventory kit = new() { ammo = new[] { 999, 999, 99, 99 } };
    readonly List<RaidBody> targets = new();
    readonly List<float> downSince = new();
    Transform props;
    RectTransform reticle;
    GameObject view;
    Vector3 viewRest;
    int slot = -1, shots, hits, kills;
    float ready, holdStart, throwRelease = -10;
    bool charging, brake, slow;

    protected override void Build()
    {
        rules = Resources.Load<RaidRules>("Campaign");
        juice = FindAnyObjectByType<RaidJuiceModule>(FindObjectsInactive.Include);
        rig = LabRig.Create(transform, new Vector3(0, 1.61f, -3), 0);
        rig.lockedLook = true; rig.allowFly = false;

        var world = rig.transform;
        LabKit.Floor(world, 70, new Vector3(0, 0, 14));
        LabKit.Block("Left wall", world, new Vector3(-7, 0, 14), new Vector3(.4f, 3, 40), LabKit.Concrete);
        LabKit.Block("Right wall", world, new Vector3(7, 0, 14), new Vector3(.4f, 3, 40), LabKit.Concrete);
        LabKit.Block("Back berm", world, new Vector3(0, 0, 34), new Vector3(14, 4.5f, 1.2f), LabKit.Dark);
        LabKit.Block("Booth rail", world, new Vector3(0, 0, -1.4f), new Vector3(5, 1.05f, .2f), LabKit.Blue);
        LabKit.Block("Steel plate", world, new Vector3(-5, 0, 16), new Vector3(1.4f, 2.2f, .12f), LabKit.Iron);
        LabKit.Ruler(world, rig.Font, new Vector3(0, 0, -3), 6);
        LabKit.Sign(world, rig.Font, "LAB 2  /  WEAPON JUICE", new Vector3(0, 3.6f, 33.3f), Quaternion.identity, .6f, LabKit.Cream);

        effects = world.gameObject.AddComponent<RaidEffects>();
        effects.Prepare();
        reticle = Crosshair(rig.Overlay);
        Equip(0);
    }

    // Start 는 씬의 모든 OnEnable(= 모듈 등록) 다음에 불린다 → OnDeploy 가 주스 모듈에 확실히 도착한다
    void Start()
    {
        ResetRange();
        RaidModule.Send(m => m.OnDeploy(rig));
    }

    static RectTransform Crosshair(RectTransform overlay)
    {
        var center = new GameObject("Lab reticle", typeof(RectTransform)).GetComponent<RectTransform>();
        center.SetParent(overlay, false);
        center.anchorMin = center.anchorMax = Vector2.one * .5f;
        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        for (int i = 0; i < 4; i++)
        {
            var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bar.rectTransform.SetParent(center, false);
            bar.rectTransform.anchoredPosition = dirs[i] * 8;
            bar.rectTransform.sizeDelta = i < 2 ? new Vector2(2, 7) : new Vector2(7, 2);
            bar.raycastTarget = false;
        }
        return center;
    }

    void ResetRange()
    {
        foreach (var t in targets) if (t) Destroy(t.gameObject);
        targets.Clear(); downSince.Clear();
        foreach (var spot in targetSpots) { targets.Add(Target(spot)); downSince.Add(-1); }
        if (props) Destroy(props.gameObject);
        props = new GameObject("Range props").transform;
        props.SetParent(rig.transform, false);
        for (int i = 0; i < 9; i++)
        {
            var crate = LabKit.Block("Crate", props, new Vector3(-4.6f + (i % 3) * .64f, (i / 3) * .62f, 11), Vector3.one * .6f, LabKit.Orange);
            crate.AddComponent<Rigidbody>().mass = 5;
        }
        for (int i = 0; i < 3; i++)
        {
            var drum = new GameObject("Drum");
            drum.transform.SetParent(props, false);
            drum.transform.localPosition = new Vector3(4.2f + i * 1.0f, 0, 12 + (i % 2) * .8f);
            RaidArt.Model("ServiceDrum", drum.transform);
            var c = drum.AddComponent<CapsuleCollider>();
            c.center = Vector3.up * .56f; c.height = 1.1f; c.radius = .45f;
            drum.AddComponent<Rigidbody>().mass = 20;
        }
    }

    RaidBody Target(Vector3 spot)
    {
        var body = new GameObject("Range target").AddComponent<RaidBody>();
        body.transform.SetParent(rig.transform, false);
        body.transform.SetPositionAndRotation(spot, Quaternion.Euler(0, 180, 0));
        body.Build(false, rules);
        return body;
    }

    void Equip(int next)
    {
        if (view) Destroy(view);
        slot = next; charging = false; throwRelease = -10;
        RaidModule.Get<IRaidForecast>()?.Hide();
        view = RaidArt.Weapon(slot, rig.Eye.transform, kit);
        viewRest = slot switch { 0 => new Vector3(.145f, -.142f, .40f), 1 => new Vector3(.17f, -.16f, .51f), 2 => new Vector3(.155f, -.145f, .37f), _ => new Vector3(.194f, -.148f, .48f) };
        view.transform.localPosition = viewRest;
    }

    void Update()
    {
        var keys = Keyboard.current; var mouse = Mouse.current;
        if (keys == null || mouse == null) return;
        if (keys.tKey.wasPressedThisFrame) slow = !slow;
        // 히트스톱이 끝나면 주스 모듈이 이전 배율로 되돌리므로, 멈춰 있지 않을 때만 원하는 배율을 다시 건다
        float wanted = slow ? .25f : 1;
        if (!(juice && juice.Stopping) && !Mathf.Approximately(Time.timeScale, wanted)) Time.timeScale = wanted;
        if (keys.jKey.wasPressedThisFrame && juice) juice.enabled = !juice.enabled;
        if (keys.bKey.wasPressedThisFrame) brake = !brake;
        if (keys.rKey.wasPressedThisFrame) ResetRange();
        if (keys.hKey.wasPressedThisFrame) RaidModule.Send(m => m.OnHurt(rig, 10, rig.Eye.transform.position + rig.Eye.transform.forward * 6));
        int next = keys.digit1Key.wasPressedThisFrame ? 0 : keys.digit2Key.wasPressedThisFrame ? 1 : keys.digit3Key.wasPressedThisFrame ? 2 : keys.digit4Key.wasPressedThisFrame ? 3 : slot;
        if (next != slot) Equip(next);

        // RaidGame.Update() 와 같은 합성: 코어 자세 + 모듈들이 더한 RaidFeel
        var feel = RaidModule.Feel(Time.deltaTime);
        rig.feel = feel;
        float windup = charging ? RaidFlight.Charge(Time.time - holdStart) : 0;
        float release = Mathf.Clamp01(1 - (Time.time - throwRelease) / .32f);
        Vector3 pose = viewRest + new Vector3(windup * .028f, windup * .043f + release * .064f, -windup * .055f + release * .12f);
        view.transform.localRotation = Quaternion.Euler(-feel.kick * 2 - windup * 19 + release * 28 + feel.viewEuler.x, -4 + feel.viewEuler.y, -3 - windup * 12 + feel.viewEuler.z);
        view.transform.localPosition = Vector3.Lerp(view.transform.localPosition, pose + feel.viewOffset, 1 - Mathf.Exp(-Time.deltaTime * 19));
        reticle.localScale = Vector3.one * (1 + feel.bloom);

        var w = rules.weapons[slot];
        bool trigger = false;
        float charge = -1;
        if (rig.lockedLook)
        {
            if (w.delivery == RaidRules.Delivery.Lob)
            {
                if (mouse.leftButton.wasPressedThisFrame && Time.time >= ready) { holdStart = Time.time; charging = true; }
                if (charging)
                {
                    charge = RaidFlight.Charge(Time.time - holdStart);
                    if (mouse.leftButton.wasReleasedThisFrame) { trigger = true; charging = false; throwRelease = Time.time; }
                }
            }
            else trigger = Time.time >= ready && (w.delivery == RaidRules.Delivery.Automatic ? mouse.leftButton.isPressed : mouse.leftButton.wasPressedThisFrame);
        }
        var forecast = RaidModule.Get<IRaidForecast>(); // Lab 1 모듈이 같이 있으면 궤적도 보인다
        if (forecast != null)
        {
            if (charging || slot == 3) forecast.Show(rig, RaidFlight.Launch(rig.Eye.transform.position, rig.Eye.transform.forward, slot == 2, Mathf.Max(0, charge)), w.radius);
            else forecast.Hide();
        }
        if (trigger) Fire(w, Mathf.Max(0, charge));

        for (int i = 0; i < targets.Count; i++)
            if (downSince[i] >= 0 && Time.time - downSince[i] > 2.5f)
            {
                Destroy(targets[i].gameObject);
                targets[i] = Target(targetSpots[i]); downSince[i] = -1;
            }
    }

    // RaidGame.Fire() 축약판 — 훅을 보내는 위치까지 동일하다
    void Fire(RaidRules.Weapon w, float charge)
    {
        ready = Time.time + w.interval;
        shots++;
        Vector3 dir = rig.Eye.transform.forward, start = rig.Eye.transform.position, muzzle = view.transform.position + dir * .18f;
        var shot = new RaidFire(slot, w, muzzle, dir, brake);
        RaidModule.Send(m => m.OnFire(rig, shot));
        if (w.radius <= 0)
        {
            Vector3 end = start + dir * 70;
            if (Physics.Raycast(start, dir, out var hit, 70, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var body = hit.collider.GetComponentInParent<RaidBody>();
                if (body && !body.Down) hits++;
                bool killed = Hurt(body, w.damage, end, dir * w.impulse);
                if (hit.rigidbody && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(dir * w.impulse, end, ForceMode.Impulse);
                var impact = new RaidImpact(slot, end, hit.normal, dir, hit.collider, body, killed);
                RaidModule.Send(m => m.OnImpact(rig, impact));
            }
            effects.Trace(muzzle, end, w.tint);
            return;
        }
        bool lob = w.delivery == RaidRules.Delivery.Lob;
        GameObject projectile;
        if (lob) projectile = RaidArt.Model("Canister", rig.transform);
        else
        {
            projectile = RaidGame.Shape("Rocket", PrimitiveType.Capsule, rig.transform, start, new Vector3(.09f, .16f, .09f), LabKit.Orange);
            projectile.GetComponent<Collider>().enabled = false; projectile.transform.up = dir;
        }
        projectile.AddComponent<RaidShot>().Launch(RaidFlight.Launch(start, dir, lob, charge), point => Blast(point, w));
    }

    bool Hurt(RaidBody body, float power, Vector3 point, Vector3 push)
    {
        if (!body || body.health <= 0) return false;
        body.health -= power;
        if (body.health > 0) return false;
        body.Fall(point, push);
        kills++;
        int i = targets.IndexOf(body);
        if (i >= 0) downSince[i] = Time.time;
        RaidModule.Send(m => m.OnKill(rig, body, point));
        return true;
    }

    void Blast(Vector3 center, RaidRules.Weapon w)
    {
        effects.Blast(center, w.radius);
        RaidModule.Send(m => m.OnBlast(rig, center, w.radius));
        foreach (var body in targets.ToArray())
        {
            if (!body) continue;
            Vector3 delta = body.chest.position - center;
            if (delta.magnitude < w.radius) Hurt(body, w.damage * (1 - .5f * delta.magnitude / w.radius), body.chest.position, (delta.normalized + Vector3.up * .35f) * w.impulse);
        }
        foreach (var c in Physics.OverlapSphere(center, w.radius))
            if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic) c.attachedRigidbody.AddExplosionForce(w.impulse, center, w.radius, .8f, ForceMode.Impulse);
    }

    void OnGUI()
    {
        LabGui.Begin(new Rect(12, 12, 340, 590), "LAB 2  ·  WEAPON JUICE");
        if (!juice) LabGui.Hint("The [MODULE] Weapon Juice object is missing from this scene.");
        else
        {
            juice.enabled = LabGui.Toggle("<b>Juice module</b>   (J)", juice.enabled);
            GUI.enabled = juice.enabled;
            juice.recoil = LabGui.Toggle("STEP 1  Recoil kick", juice.recoil);
            juice.shake = LabGui.Toggle("STEP 2  Trauma shake", juice.shake);
            juice.muzzleFlash = LabGui.Toggle("STEP 3  Muzzle flash", juice.muzzleFlash);
            juice.hitMarker = LabGui.Toggle("STEP 4a Hit marker", juice.hitMarker);
            juice.hitStop = LabGui.Toggle("STEP 4b Hit stop on kill", juice.hitStop);
            juice.sparks = LabGui.Toggle("STEP 4c Impact sparks", juice.sparks);
            juice.shells = LabGui.Toggle("STEP 5  Shell casings", juice.shells);
            juice.blastPunch = LabGui.Toggle("STEP 6  Blast punch", juice.blastPunch);
            juice.hurtFlash = LabGui.Toggle("STEP 7  Hurt flash   (H)", juice.hurtFlash);
            GUI.enabled = true;
            LabGui.Space();
            LabGui.Meter("Trauma", juice.Trauma, LabKit.Amber);
            LabGui.Meter("Kick / 6°", juice.Kick / 6, LabKit.Teal);
            var w = juice.Profile.For(slot);
            LabGui.Text($"<b>{w.label}</b>   kick {w.kick:0.00}°   trauma {w.trauma:0.00}   stop {w.killStop * 1000:0} ms");
        }
        LabGui.Text($"Brake fitted (B): {(brake ? "yes  ×" + (juice ? juice.Profile.For(slot).brakeFactor.ToString("0.00") : "") : "no")}");
        slow = LabGui.Toggle("Slow motion ×0.25   (T)", slow);
        LabGui.Text($"Shots {shots}    hits {hits}    kills {kills}");
        LabGui.Space();
        LabGui.Hint("Select Lab2_WeaponJuice/Resources/RaidJuice in the Project window and edit it while playing.");
        LabGui.Hint("Tab cursor · 1–4 weapon · LMB fire (hold to throw) · WASD move\nJ juice on/off · H take a hit · B brake · T slow motion · R reset");
        LabGui.End();
    }

    void OnDestroy()
    {
        Time.timeScale = 1;
    }
}
