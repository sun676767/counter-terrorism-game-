using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 4 · Final Stage 클리어 후 엔딩 (IRaidEnding)
//   STEP 1  기록      훅(OnDeploy · OnFire · OnImpact · OnKill · OnFinish)으로 통계를 모아 저장
//   STEP 2  슬로 모션 Time.timeScale 을 부드럽게 낮췄다 되돌린다. 연출 시계는 unscaled 시간
//   STEP 3  화이트아웃 전체 화면 이미지의 알파 0 → 1, 그 사이에 카메라를 옮긴다
//   STEP 4  시네마틱  자식 Transform(Path 0..n)을 Catmull-Rom 으로 잇고 회전은 Slerp
//   STEP 5  새벽      하늘 분위기를 지금 → dawn 으로 보간
//   STEP 6  크레딧    기록과 제작진을 아래에서 위로 스크롤
//   STEP 7  마무리    Continue(결과 화면으로) 또는 New campaign(Day 1 부터 다시)
// 이 모듈이 없으면 마지막 Day 를 이겨도 평범한 결과 화면만 나온다.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class RaidEndingModule : RaidModule, IRaidEnding
{
    [Header("STEP 2 · Slow motion")]
    [Range(.05f, 1)] public float slowScale = .25f;
    public float slowIn = .25f, slowHold = 1.4f;

    [Header("STEP 3 · Whiteout")]
    public Color fadeColor = new(1, .97f, .92f);
    public float fadeOut = .7f, fadeIn = 1.4f;

    [Header("STEP 4 · Camera (child transforms are the path)")]
    public float flightSeconds = 16;
    public Vector3 focus = new(0, 3, 14);

    [Header("STEP 5 · Dawn")]
    public Color dawnFog = new(.93f, .72f, .58f);
    [Range(0, .05f)] public float dawnDensity = .006f;
    public Color dawnSun = new(1, .76f, .52f);
    public float dawnIntensity = 1.7f;
    public Vector2 dawnSunAngles = new(8, 25);

    [Header("STEP 6 · Credits")]
    public string title = "TIDELINE STATION";
    public string subtitle = "SECURED";
    public float creditSpeed = 48;
    [TextArea(4, 12)]
    public string crew = "<b>CREW</b>\nDesign   ·   You\nRagdoll and ballistics   ·   Lab 1\nWeapon juice   ·   Lab 2\nDay design   ·   Lab 3\nEnding   ·   Lab 4\nPhysics   ·   Unity PhysX";

    public bool Playing { get; private set; }
    public RaidRecord Record => record ??= RaidRecord.Load();
    /// 마지막 연출에서 고른 선택 (샌드박스가 표시한다)
    public string LastChoice { get; private set; } = "";

    RaidRecord record, rehearsalRecord;
    bool rehearsal, skip, quiet;
    int choice; // 0 = 대기, 1 = Continue, 2 = New campaign
    float deployedAt;
    Action pendingDone;
    IRaidHost stage;
    RectTransform ui;
    float restoreScale = 1;
    RaidAtmosphere restoreSky;

    // ── STEP 1 · 기록 ───────────────────────────────────────────────────────
    public override void OnDeploy(IRaidHost host) { Record.deployments++; deployedAt = Time.time; }

    public override void OnFire(IRaidHost host, RaidFire shot)
    {
        switch (shot.weapon.delivery)
        {
            case RaidRules.Delivery.Lob: Record.grenades++; break;
            case RaidRules.Delivery.Rocket: Record.rockets++; break;
            default: Record.rounds++; break;
        }
    }

    public override void OnImpact(IRaidHost host, RaidImpact hit)
    {
        if (hit.body && (!hit.body.Down || hit.killed)) Record.hits++; // 시체를 맞힌 것은 세지 않는다
    }

    public override void OnKill(IRaidHost host, RaidBody body, Vector3 point) => Record.kills++;

    public override void OnFinish(IRaidHost host, RaidOutcome outcome)
    {
        Record.seconds += Time.time - deployedAt;
        if (outcome.won) Record.credits += outcome.reward;
        else Record.failures++;
        Record.Save();
    }

    // ── 연출 ────────────────────────────────────────────────────────────────
    public void Play(IRaidHost host, RaidOutcome outcome, Action done)
    {
        if (Playing) { done?.Invoke(); return; } // 이미 재생 중이면 호출한 쪽이 멈춰 있지 않게 바로 돌려준다
        rehearsal = false;
        StartCoroutine(Sequence(host, done));
    }

    /// 샌드박스용: 저장된 기록 대신 가짜 기록으로 연출만 돌려본다. 저장 · 캠페인 초기화는 하지 않는다.
    public void Rehearse(IRaidHost host, RaidRecord preview, Action done)
    {
        if (Playing) { done?.Invoke(); return; }
        rehearsal = true; rehearsalRecord = preview;
        StartCoroutine(Sequence(host, done));
    }

    IEnumerator Sequence(IRaidHost host, Action done)
    {
        Playing = true; skip = false; choice = 0; LastChoice = ""; quiet = false;
        stage = host; pendingDone = done;
        var eye = host.Eye.transform;
        restoreScale = Time.timeScale;
        restoreSky = RaidAtmosphere.Capture();
        var dawn = new RaidAtmosphere
        {
            fog = dawnFog, density = dawnDensity, sun = dawnSun, intensity = dawnIntensity,
            sunRotation = Quaternion.Euler(dawnSunAngles.x, dawnSunAngles.y, 0)
        };
        BuildUi(host, out var fade, out var titleText, out var credits, out var endCard);
        // try/finally: 중간에 예외가 나거나 카메라가 사라져도 Finish() 가 시간 배율과 UI 를 반드시 되돌린다
        try
        {
            // STEP 2 — 감속: 시간 배율을 smoothstep 으로 낮춘다
            for (float t = 0; t < slowIn && !skip; t += Time.unscaledDeltaTime)
            {
                Time.timeScale = Mathf.Lerp(restoreScale, slowScale, RaidSpline.Smooth(t / slowIn));
                yield return null;
            }
            for (float t = 0; t < slowHold && !skip; t += Time.unscaledDeltaTime) yield return null;
            if (!eye) yield break; // 연출 도중 게임(카메라)이 사라졌다

            // STEP 3 — 화이트아웃
            for (float t = 0; t < fadeOut && !skip; t += Time.unscaledDeltaTime)
            {
                fade.color = WithAlpha(fadeColor, t / fadeOut);
                yield return null;
            }
            fade.color = WithAlpha(fadeColor, 1);
            Time.timeScale = restoreScale;

            // STEP 4 — 카메라를 플레이어에게서 떼어 경로 위로 옮긴다
            eye.SetParent(host.World, true);
            Path(out var points, out var turns);
            var camera = host.Eye;
            camera.fieldOfView = 50;
            // 크레딧 끝("THE END")이 비행이 끝나는 순간 버튼 위에 오도록 속도를 맞춘다:  v = 거리 / 시간
            float rollEnd = credits.sizeDelta.y + 110;
            float rollSpeed = Mathf.Max(creditSpeed, rollEnd / Mathf.Max(1, flightSeconds - 6.5f));
            float clock = 0;
            while (clock < flightSeconds && !skip)
            {
                if (!eye) yield break;
                clock += Time.unscaledDeltaTime;
                float u = RaidSpline.Smooth(clock / flightSeconds);
                eye.SetPositionAndRotation(RaidSpline.Evaluate(points, u), RaidSpline.Rotation(turns, u));
                fade.color = WithAlpha(fadeColor, 1 - Mathf.Clamp01(clock / fadeIn));
                // STEP 5 — 앞쪽 60 % 구간에 걸쳐 새벽으로
                RaidAtmosphere.Lerp(restoreSky, dawn, RaidSpline.Smooth(clock / (flightSeconds * .6f))).Apply();
                // 제목: 1.5 s 부터 나타나 6 s 쯤 사라진다
                float titleAlpha = Mathf.Clamp01((clock - 1.5f) / 1.2f) * (1 - Mathf.Clamp01((clock - 6f) / 1.2f));
                titleText.alpha = titleAlpha;
                // STEP 6 — 6 s 부터 크레딧이 올라온다
                if (clock > 6) credits.anchoredPosition = new Vector2(0, Mathf.Min(rollEnd, credits.anchoredPosition.y + rollSpeed * Time.unscaledDeltaTime));
                yield return null;
            }

            // 건너뛰었으면 마지막 장면으로 바로
            if (!eye) yield break;
            eye.SetPositionAndRotation(points[points.Count - 1], turns[turns.Count - 1]);
            dawn.Apply();
            fade.color = WithAlpha(fadeColor, 0);
            titleText.alpha = 0;
            credits.anchoredPosition = new Vector2(0, rollEnd);

            // STEP 7 — 선택을 기다린다 (Enter = Continue)
            endCard.SetActive(true);
            while (choice == 0)
            {
                var keys = Keyboard.current;
                if (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) choice = 1;
                yield return null;
            }
        }
        finally
        {
            if (choice == 0) choice = 1;
            Finish();
        }
    }

    void Finish()
    {
        if (!Playing) return;
        if (ui) Destroy(ui.gameObject);
        Time.timeScale = restoreScale;
        // Day 캠페인이 있으면 다음 보드 화면에서 그날의 하늘을 다시 칠하므로 새벽 하늘을 그대로 둔다
        if (rehearsal || Get<IRaidCampaign>() == null) restoreSky.Apply();
        LastChoice = choice == 2 ? "New campaign" : "Continue";
        if (choice == 2 && !rehearsal)
        {
            Get<IRaidCampaign>()?.Restart();
            record = new RaidRecord();
            record.Save();
        }
        Playing = false;
        var done = pendingDone;
        pendingDone = null;
        bool hostAlive = !(stage is UnityEngine.Object o) || o;
        stage = null;
        if (hostAlive && !quiet) done?.Invoke();
    }

    void Update()
    {
        if (!Playing || choice != 0) return;
        var keys = Keyboard.current;
        if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)) skip = true;
    }

    protected override void OnDisable()
    {
        if (Playing)
        {
            // 플레이 모드 종료 · 씬 해제 중일 수 있으므로 시간 배율과 UI 만 되돌리고 게임에는 알리지 않는다
            quiet = true;
            StopAllCoroutines();
            choice = 1;
            Finish();
        }
        base.OnDisable();
    }

    // ── 경로: 자식 Transform 이 있으면 그것을, 없으면 기본 궤도를 쓴다 ─────────
    void Path(out List<Vector3> points, out List<Quaternion> turns)
    {
        points = new List<Vector3>(); turns = new List<Quaternion>();
        foreach (Transform child in transform)
        {
            points.Add(child.position);
            turns.Add(child.rotation);
        }
        if (points.Count >= 2) return;
        points.Clear(); turns.Clear();
        Vector3[] orbit = { new(2.5f, 2, -15), new(11, 4.5f, -9), new(18, 9.5f, 9), new(12, 16, 28), new(-12, 15, 34), new(9, 7, 40.5f) };
        foreach (var p in orbit)
        {
            points.Add(p);
            turns.Add(Quaternion.LookRotation(focus - p));
        }
    }

    void OnDrawGizmos()
    {
        if (transform.childCount < 2) return;
        var points = new List<Vector3>();
        foreach (Transform child in transform) points.Add(child.position);
        Gizmos.color = new Color(1, .76f, .52f);
        Vector3 last = points[0];
        for (int i = 1; i <= 120; i++)
        {
            Vector3 next = RaidSpline.Evaluate(points, i / 120f);
            Gizmos.DrawLine(last, next); last = next;
        }
        foreach (Transform child in transform)
        {
            Gizmos.DrawWireSphere(child.position, .35f);
            Gizmos.DrawLine(child.position, child.position + child.forward * 2.5f);
        }
    }

    // ── UI ──────────────────────────────────────────────────────────────────
    static Color WithAlpha(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

    void BuildUi(IRaidHost host, out Image fade, out TMP_Text titleText, out RectTransform credits, out GameObject endCard)
    {
        ui = new GameObject("Ending", typeof(RectTransform)).GetComponent<RectTransform>();
        ui.SetParent(host.Overlay, false);
        Stretch(ui);
        fade = new GameObject("Whiteout", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        fade.rectTransform.SetParent(ui, false); Stretch(fade.rectTransform);
        fade.color = WithAlpha(fadeColor, 0); fade.raycastTarget = false;

        titleText = Text(ui, $"{title}\n<size=45%><color=#E09550>{subtitle}</color></size>", host.Font, 64, new Vector2(0, 40), new Vector2(1100, 260));
        titleText.characterSpacing = 6; titleText.alpha = 0;

        var r = Record;
        var shown = rehearsal && rehearsalRecord != null ? rehearsalRecord : r;
        var campaign = Get<IRaidCampaign>();
        int days = campaign?.Count ?? 3;
        var lines = new List<string>
        {
            "<b>OPERATION RECORD</b>",
            $"Days cleared   {days} / {days}",
            $"Deployments   {shown.deployments}",
            $"Operations failed   {shown.failures}",
            $"Hostiles down   {shown.kills}",
            $"Rounds fired   {shown.rounds}",
            $"Accuracy   {shown.Accuracy * 100:0} %",
            $"Grenades thrown   {shown.grenades}",
            $"Rockets fired   {shown.rockets}",
            $"Time in the field   {(int)(shown.seconds / 60):00}:{(int)(shown.seconds % 60):00}",
            $"Credits earned   {shown.credits} CR",
            "", crew, "", "<size=140%><b>THE END</b></size>"
        };
        var body = Text(ui, string.Join("\n", lines), host.Font, 24, Vector2.zero, new Vector2(800, 100));
        body.rectTransform.anchorMin = body.rectTransform.anchorMax = new Vector2(.5f, 0);
        body.rectTransform.pivot = new Vector2(.5f, 1);
        body.lineSpacing = 18;
        body.rectTransform.sizeDelta = new Vector2(800, body.preferredHeight + 20);
        credits = body.rectTransform;
        credits.anchoredPosition = Vector2.zero;

        endCard = new GameObject("End card", typeof(RectTransform)).gameObject;
        var card = (RectTransform)endCard.transform;
        card.SetParent(ui, false);
        card.anchorMin = card.anchorMax = new Vector2(.5f, 0); card.pivot = new Vector2(.5f, 0);
        card.anchoredPosition = new Vector2(0, 40); card.sizeDelta = new Vector2(620, 60);
        Button(card, "Ending continue", "Continue", new Vector2(-160, 0), host.Font, () => choice = 1);
        Button(card, "Ending restart", "New campaign", new Vector2(160, 0), host.Font, () => choice = 2);
        endCard.SetActive(false);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static TMP_Text Text(RectTransform parent, string text, TMP_FontAsset font, float size, Vector2 position, Vector2 box)
    {
        var label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.anchoredPosition = position; label.rectTransform.sizeDelta = box;
        label.font = font; label.fontSize = size; label.text = text; label.richText = true;
        label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
        label.color = new Color(.95f, .94f, .87f);
        return label;
    }

    static void Button(RectTransform parent, string id, string caption, Vector2 position, TMP_FontAsset font, Action click)
    {
        var rect = new GameObject(id, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position; rect.sizeDelta = new Vector2(280, 54);
        var image = rect.GetComponent<Image>();
        image.color = new Color(.102f, .173f, .191f, .96f);
        var button = rect.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => click());
        var label = Text(rect, caption, font, 24, Vector2.zero, rect.sizeDelta);
        label.fontStyle = FontStyles.Bold;
    }
}
