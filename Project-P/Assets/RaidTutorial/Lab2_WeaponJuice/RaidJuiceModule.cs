using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 2 · 무기별 게임 주스 (Game Juice)
// 기능은 그대로 두고 "손맛"만 더한다. 수치는 전부 RaidJuiceProfile 에 있다.
//   STEP 1  반동      쏠 때 kick 을 더하고 recovery 속도로 0 까지 되돌린다 → RaidFeel.kick
//   STEP 2  흔들림    trauma(0~1)를 쌓고 시간에 따라 줄인다. 흔들림 = trauma² × 펄린 노이즈
//   STEP 3  총구 화염 포인트 라이트 + 작은 섬광을 수십 ms 만 켠다
//   STEP 4  타격감    히트마커(UI) · 스파크(직접 적분하는 파티클) · 처치 시 히트스톱(Time.timeScale)
//   STEP 5  탄피      작은 Rigidbody 에 속도와 회전을 주는 "물리 주스"
//   STEP 6  폭발      거리 감쇠 trauma · FOV 펀치 · 섬광
//   STEP 7  피격      붉은 화면 플래시 + trauma
// 이 모듈이 없으면 RaidModule.Feel() 은 0 을 돌려주고, 무기는 소리와 궤적선만 남는다.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class RaidJuiceModule : RaidModule
{
    public RaidJuiceProfile profile;

    [Header("Ingredients (the Lab 2 bench flips these)")]
    public bool recoil = true;
    public bool shake = true;
    public bool muzzleFlash = true;
    public bool hitMarker = true;
    public bool hitStop = true;
    public bool sparks = true;
    public bool shells = true;
    public bool blastPunch = true;
    public bool hurtFlash = true;

    public RaidJuiceProfile Profile
    {
        get
        {
            if (!profile) profile = Resources.Load<RaidJuiceProfile>("RaidJuice");
            if (!profile) profile = ScriptableObject.CreateInstance<RaidJuiceProfile>();
            return profile;
        }
    }
    public float Trauma => trauma;
    public float Kick => kick;
    /// 히트스톱 중인가 (샌드박스가 자기 슬로 모션을 덮어쓰지 않도록 확인한다)
    public bool Stopping => stopping;

    struct Spark { public Transform t; public Vector3 velocity; public float until, life; }
    struct Shell { public Rigidbody body; public float until; }

    IRaidHost host;
    Transform pool;
    RectTransform marker;
    Image[] markerBars;
    Image flash;
    Light muzzleLight, blastLight;
    Transform muzzleMesh;
    readonly Spark[] sparkPool = new Spark[48];
    readonly Shell[] shellPool = new Shell[24];
    int nextSpark, nextShell;
    RaidJuiceProfile.Weapon lastWeapon;
    float trauma, kick, tilt, fovPunch, seed;
    float muzzleUntil, blastUntil, blastDuration, blastPeak, markerUntil, flashAlpha, stopUntil, restoreScale = 1;
    bool live, stopping;
    Color markerColor;
    float markerScale = 1;

    // ── 연결 ───────────────────────────────────────────────────────────────
    void Ensure(IRaidHost stage)
    {
        bool sameHost = ReferenceEquals(host, stage);
        if (!sameHost || !marker) BuildOverlay(stage);
        // 출동마다 게임이 경기장(World)을 새로 짓는다. Destroy 는 프레임 끝에 일어나므로
        // "아직 살아 있지만 옛 경기장에 붙은" 풀도 낡은 것으로 본다.
        if (!sameHost || !pool || pool.parent != stage.World) BuildPool(stage);
        host = stage;
    }

    // 장식용 도형의 충돌체는 즉시 끈다 (Destroy 만 하면 이번 프레임 레이캐스트에 걸릴 수 있다)
    static void NoCollider(GameObject shape)
    {
        var c = shape.GetComponent<Collider>();
        c.enabled = false;
        Destroy(c);
    }

    void BuildPool(IRaidHost stage)
    {
        pool = new GameObject("Juice pool").transform;
        pool.SetParent(stage.World, false);
        muzzleLight = NewLight("Muzzle light");
        blastLight = NewLight("Blast light");
        muzzleMesh = RaidGame.Shape("Muzzle flash", PrimitiveType.Cube, pool, Vector3.zero, Vector3.one, Color.white).transform;
        NoCollider(muzzleMesh.gameObject);
        muzzleMesh.gameObject.SetActive(false);
        for (int i = 0; i < sparkPool.Length; i++)
        {
            var s = RaidGame.Shape("Spark", PrimitiveType.Cube, pool, Vector3.zero, Vector3.one * .025f, new Color(1, .8f, .45f));
            NoCollider(s);
            s.SetActive(false);
            sparkPool[i].t = s.transform;
        }
        for (int i = 0; i < shellPool.Length; i++)
        {
            var s = RaidGame.Shape("Shell casing", PrimitiveType.Capsule, pool, Vector3.zero, Vector3.one * .01f, new Color(.86f, .66f, .28f));
            s.layer = 2; // Ignore Raycast: 탄피가 총알 · 시야 판정을 막지 않도록
            var rb = s.AddComponent<Rigidbody>();
            rb.mass = .012f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            s.SetActive(false);
            shellPool[i].body = rb;
        }
    }

    Light NewLight(string name)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(pool, false);
        l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false;
        return l;
    }

    void BuildOverlay(IRaidHost stage)
    {
        if (marker) Destroy(marker.gameObject);
        if (flash) Destroy(flash.gameObject);
        flash = new GameObject("Hurt flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        flash.rectTransform.SetParent(stage.Overlay, false);
        flash.rectTransform.anchorMin = Vector2.zero; flash.rectTransform.anchorMax = Vector2.one;
        flash.rectTransform.offsetMin = flash.rectTransform.offsetMax = Vector2.zero;
        flash.raycastTarget = false; flash.color = Color.clear;
        marker = new GameObject("Hit marker", typeof(RectTransform)).GetComponent<RectTransform>();
        marker.SetParent(stage.Overlay, false);
        marker.anchorMin = marker.anchorMax = Vector2.one * .5f;
        markerBars = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bar.rectTransform.SetParent(marker, false);
            float a = (45 + 90 * i) * Mathf.Deg2Rad;
            bar.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 11;
            bar.rectTransform.localRotation = Quaternion.Euler(0, 0, 45 + 90 * i);
            bar.rectTransform.sizeDelta = new Vector2(9, 2);
            bar.raycastTarget = false;
            markerBars[i] = bar;
        }
        marker.gameObject.SetActive(false);
    }

    // ── 게임이 보내는 순간들 ─────────────────────────────────────────────────
    public override void OnDeploy(IRaidHost stage)
    {
        Ensure(stage);
        trauma = kick = tilt = fovPunch = flashAlpha = 0;
        seed = Random.value * 100;
        live = true;
    }

    public override void OnFinish(IRaidHost stage, RaidOutcome outcome)
    {
        EndStop();
        live = false; // 엔딩(Lab 4)이 Time.timeScale 을 쓸 수 있도록 손을 뗀다
    }

    public override void OnFire(IRaidHost stage, RaidFire shot)
    {
        Ensure(stage);
        var w = Profile.For(shot.slot);
        lastWeapon = w;
        if (recoil) // STEP 1
        {
            kick = Mathf.Min(w.maxKick, kick + w.kick * (shot.brake ? w.brakeFactor : 1));
            tilt = Random.Range(-1f, 1f) * w.tilt;
        }
        if (shake) AddTrauma(w.trauma); // STEP 2
        if (muzzleFlash && w.flashIntensity > 0) Muzzle(shot, w); // STEP 3
        if (shells && w.shell) Eject(shot, w); // STEP 5
        if (blastPunch && w.fovPunch > 0) fovPunch = Mathf.Max(fovPunch, w.fovPunch);
    }

    public override void OnImpact(IRaidHost stage, RaidImpact hit)
    {
        Ensure(stage);
        var w = Profile.For(hit.slot);
        // STEP 4 — 스파크는 표면에서 반사되는 방향으로 튄다:  r = d − 2(d·n)n
        if (sparks && w.sparks > 0) Burst(hit.point, Vector3.Reflect(hit.direction, hit.normal), w.sparks, w.sparkSpeed, .6f);
        if (hitMarker && hit.body && !hit.killed) Marker(Profile.hitColor, 1);
    }

    public override void OnKill(IRaidHost stage, RaidBody body, Vector3 point)
    {
        Ensure(stage);
        if (hitMarker) Marker(Profile.killColor, 1.45f);
        if (hitStop) Stop(lastWeapon != null ? lastWeapon.killStop : .05f);
        if (shake) AddTrauma(.08f);
    }

    public override void OnBlast(IRaidHost stage, Vector3 center, float radius)
    {
        Ensure(stage);
        var p = Profile;
        // STEP 6 — 거리 감쇠:  f = (1 − clamp01(d / (r·reach)))²   가까울수록 급격히 세진다
        float d = Vector3.Distance(stage.Eye.transform.position, center);
        float f = 1 - Mathf.Clamp01(d / Mathf.Max(.1f, radius * p.blastReach));
        f *= f;
        if (blastPunch)
        {
            AddTrauma(p.blastTrauma * f);
            fovPunch = Mathf.Max(fovPunch, p.blastFov * f);
            blastLight.transform.position = center + Vector3.up * .5f;
            blastLight.color = new Color(1, .62f, .3f); blastLight.range = radius * 2.5f;
            blastPeak = p.blastLight; blastDuration = .32f; blastUntil = Time.time + blastDuration;
            blastLight.enabled = true;
        }
        if (sparks) Burst(center, Vector3.up, 16, 7, 1.1f);
    }

    public override void OnHurt(IRaidHost stage, float damage, Vector3 source)
    {
        Ensure(stage);
        if (shake) AddTrauma(Profile.hurtTrauma);
        if (hurtFlash) flashAlpha = 1; // STEP 7
    }

    public override void AddFeel(ref RaidFeel feel, float dt)
    {
        var w = lastWeapon ?? Profile.For(0);
        if (recoil)
        {
            feel.kick += kick;
            feel.viewOffset += new Vector3(0, kick * w.punchUp, -kick * w.punchBack);
            feel.viewEuler += new Vector3(0, 0, tilt);
            feel.bloom += kick * Profile.bloomPerKick;
        }
        if (shake && trauma > 0)
        {
            var p = Profile;
            float s = trauma * trauma; // 제곱: 작은 trauma 는 거의 안 흔들리고, 큰 trauma 는 확 흔들린다
            float t = Time.unscaledTime * p.shakeFrequency;
            feel.shake += new Vector3(
                (Mathf.PerlinNoise(seed, t) * 2 - 1) * p.maxShakeAngle * s,
                (Mathf.PerlinNoise(seed + 17, t) * 2 - 1) * p.maxShakeAngle * s,
                (Mathf.PerlinNoise(seed + 41, t) * 2 - 1) * p.maxShakeRoll * s);
        }
        feel.fov += fovPunch;
    }

    // ── 재료들 ─────────────────────────────────────────────────────────────
    public void AddTrauma(float amount) => trauma = Mathf.Clamp01(trauma + amount);

    void Muzzle(RaidFire shot, RaidJuiceProfile.Weapon w)
    {
        muzzleLight.transform.position = shot.muzzle + shot.direction * .05f;
        muzzleLight.color = w.flashColor; muzzleLight.range = w.flashRange; muzzleLight.intensity = w.flashIntensity;
        muzzleLight.enabled = true;
        muzzleMesh.position = shot.muzzle + shot.direction * .04f;
        muzzleMesh.rotation = Quaternion.LookRotation(shot.direction) * Quaternion.Euler(0, 0, Random.Range(0, 90f));
        float size = w.flashSize * Random.Range(.8f, 1.25f);
        muzzleMesh.localScale = new Vector3(size, size, size * 2.4f);
        RaidArt.Tint(muzzleMesh.GetComponent<Renderer>(), w.flashColor);
        muzzleMesh.gameObject.SetActive(true);
        muzzleUntil = Time.time + w.flashTime;
    }

    void Eject(RaidFire shot, RaidJuiceProfile.Weapon w)
    {
        ref var s = ref shellPool[nextShell];
        nextShell = (nextShell + 1) % shellPool.Length;
        var rb = s.body;
        Vector3 right = Vector3.Cross(Vector3.up, shot.direction).normalized;
        rb.gameObject.SetActive(false); // 자세를 먼저 옮기고 다시 켜야 한 프레임 튀는 현상이 없다
        rb.transform.SetPositionAndRotation(shot.muzzle - shot.direction * .14f + right * .03f,
            Quaternion.LookRotation(right) * Quaternion.Euler(90, 0, 0));
        rb.transform.localScale = w.shellSize;
        rb.gameObject.SetActive(true);
        rb.linearVelocity = right * Random.Range(1.4f, 2f) + Vector3.up * Random.Range(1f, 1.6f) - shot.direction * .3f;
        rb.angularVelocity = Random.insideUnitSphere * 25;
        s.until = Time.time + 3;
    }

    void Burst(Vector3 at, Vector3 direction, int count, float speed, float life)
    {
        for (int i = 0; i < count; i++)
        {
            ref var s = ref sparkPool[nextSpark];
            nextSpark = (nextSpark + 1) % sparkPool.Length;
            s.t.gameObject.SetActive(true);
            s.t.position = at;
            s.velocity = (direction.normalized + Random.insideUnitSphere * .65f).normalized * speed * Random.Range(.45f, 1f);
            s.life = life * Random.Range(.5f, 1f);
            s.until = Time.time + s.life;
        }
    }

    void Marker(Color color, float scale)
    {
        markerColor = color; markerScale = scale;
        markerUntil = Time.unscaledTime + Profile.markerTime;
        marker.gameObject.SetActive(true);
    }

    void Stop(float seconds)
    {
        if (!live || seconds <= 0) return;
        stopUntil = Mathf.Max(stopUntil, Time.unscaledTime + seconds);
        if (stopping) return;
        stopping = true; restoreScale = Time.timeScale;
        Time.timeScale = restoreScale * Profile.stopTimeScale;
    }

    void EndStop()
    {
        if (!stopping) return;
        stopping = false;
        Time.timeScale = restoreScale;
    }

    // ── 매 프레임 감쇠와 풀 갱신 ───────────────────────────────────────────
    void Update()
    {
        float udt = Time.unscaledDeltaTime; // 히트스톱 중에도 반동 복귀와 흔들림 감쇠는 실제 시간으로
        float recovery = lastWeapon != null ? lastWeapon.recovery : 22;
        kick = Mathf.MoveTowards(kick, 0, udt * recovery);
        tilt = Mathf.MoveTowards(tilt, 0, udt * 25);
        trauma = Mathf.MoveTowards(trauma, 0, udt * Profile.traumaDecay);
        fovPunch = Mathf.MoveTowards(fovPunch, 0, udt * 28);
        if (stopping && Time.unscaledTime >= stopUntil) EndStop();
    }

    void LateUpdate()
    {
        FadeOverlay();
        if (!pool) return;
        float dt = Time.deltaTime;
        if (muzzleLight.enabled && Time.time >= muzzleUntil) { muzzleLight.enabled = false; muzzleMesh.gameObject.SetActive(false); }
        if (blastLight.enabled)
        {
            float life = (blastUntil - Time.time) / blastDuration;
            if (life <= 0) blastLight.enabled = false;
            else blastLight.intensity = blastPeak * life * life;
        }
        for (int i = 0; i < sparkPool.Length; i++)
        {
            ref var s = ref sparkPool[i];
            if (!s.t.gameObject.activeSelf) continue;
            if (Time.time >= s.until) { s.t.gameObject.SetActive(false); continue; }
            s.velocity += Physics.gravity * dt;      // 반암시적 오일러: 속도 먼저,
            s.t.position += s.velocity * dt;         // 그 속도로 위치를 갱신
            s.t.localScale = Vector3.one * (.028f * (s.until - Time.time) / s.life + .004f);
        }
        for (int i = 0; i < shellPool.Length; i++)
            if (shellPool[i].body.gameObject.activeSelf && Time.time >= shellPool[i].until) shellPool[i].body.gameObject.SetActive(false);
    }

    // UI 는 캔버스(Overlay)에 붙어 있어 경기장이 바뀌어도 살아 있으므로 풀과 상관없이 갱신한다
    void FadeOverlay()
    {
        if (marker && marker.gameObject.activeSelf)
        {
            float left = (markerUntil - Time.unscaledTime) / Profile.markerTime;
            if (left <= 0) marker.gameObject.SetActive(false);
            else
            {
                marker.localScale = Vector3.one * markerScale * (1 + .35f * left);
                foreach (var bar in markerBars) bar.color = new Color(markerColor.r, markerColor.g, markerColor.b, left);
            }
        }
        if (flash)
        {
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0, Time.unscaledDeltaTime * 2.6f);
            var tint = Profile.hurtTint;
            flash.color = new Color(tint.r, tint.g, tint.b, tint.a * flashAlpha);
        }
    }

    protected override void OnDisable()
    {
        EndStop();
        trauma = kick = tilt = fovPunch = 0;
        if (marker) marker.gameObject.SetActive(false);
        if (flash) flash.color = Color.clear;
        base.OnDisable();
    }

    void OnDestroy()
    {
        if (marker) Destroy(marker.gameObject);
        if (flash) Destroy(flash.gameObject);
        if (pool) Destroy(pool.gameObject);
    }
}
