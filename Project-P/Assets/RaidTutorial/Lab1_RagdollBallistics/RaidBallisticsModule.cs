using TMPro;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// LAB 1-B · 탄도 예측 (Trajectory forecast) & 투척 거리 표시
//   STEP 1  발사 상태(위치 · 속도)를 복사해서, 실제 수류탄과 "같은 적분기"(RaidFlight.Tick)로
//           미래를 미리 돌려본다. 같은 식 · 같은 시간 간격이므로 예측과 실제가 정확히 일치한다.
//   STEP 2  dotEvery 스텝마다 점을 찍어 포물선을 그린다.
//   STEP 3  폭발 지점에 폭발 반경 링을 그린다:  p(θ) = c + r·(cos θ, 0, sin θ)
//   STEP 4  월드 좌표 → 뷰포트 좌표(0~1)로 바꿔 거리 라벨(UI)을 그 위치에 띄운다.
// 이 모듈이 없으면 수류탄과 로켓은 "감으로" 쏴야 한다.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class RaidBallisticsModule : RaidModule, IRaidForecast
{
    [Range(1, 8)] public int dotEvery = 4;
    public bool showBlastRing = true;
    public bool showDistance = true;
    public Color pathColor = new(.39f, .95f, .83f);
    public Color ringColor = new(.99f, .65f, .34f);

    const int MaxDots = 30, RingDots = 32;

    /// 마지막으로 예측한 비행의 끝 상태 (샌드박스가 오차 측정에 쓴다)
    public RaidFlight Last { get; private set; }
    /// 마지막 예측의 수평 투척 거리 (m)
    public float Range { get; private set; }

    IRaidHost owner;
    Transform root;
    Transform[] dots, ring;
    TextMeshProUGUI label;

    void Ensure(IRaidHost host)
    {
        // 게임은 출동마다 경기장(World)을 새로 짓는다. 옛 경기장에 붙은 점들은 낡은 것으로 본다.
        if (owner == host && root && label && root.parent == host.World) return;
        Discard();
        owner = host;
        root = new GameObject("Throw forecast").transform;
        root.SetParent(host.World, false);
        dots = new Transform[MaxDots];
        for (int i = 0; i < dots.Length; i++) dots[i] = Dot("Path dot", .06f, pathColor);
        ring = new Transform[RingDots];
        for (int i = 0; i < ring.Length; i++) ring[i] = Dot("Blast ring", .07f, ringColor);
        root.gameObject.SetActive(false);

        var rect = new GameObject("Launcher sight", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(host.Overlay, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = new Vector2(0, -25); rect.sizeDelta = new Vector2(230, 72);
        label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = host.Font; label.fontSize = 19; label.color = ringColor;
        label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
        label.gameObject.SetActive(false);
    }

    Transform Dot(string name, float size, Color color)
    {
        var dot = RaidGame.Shape(name, PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * size, color);
        dot.GetComponent<Collider>().enabled = false;
        return dot.transform;
    }

    public void Show(IRaidHost host, RaidFlight launch, float blastRadius)
    {
        Ensure(host);
        Vector3 origin = launch.position;
        var flight = launch; // 구조체이므로 복사본. 실제 비행에는 영향이 없다.
        if (launch.lob)
        {
            root.gameObject.SetActive(true);
            // STEP 1 + 2
            int step = 0, count = 0;
            while (!flight.done)
            {
                flight.Tick();
                if ((++step % dotEvery == 0 || flight.done) && count < dots.Length)
                {
                    var dot = dots[count++];
                    dot.gameObject.SetActive(true);
                    dot.position = flight.position;
                    dot.localScale = Vector3.one * (flight.done ? .21f : .058f);
                }
            }
            for (int i = count; i < dots.Length; i++) dots[i].gameObject.SetActive(false);
            // STEP 3
            for (int i = 0; i < ring.Length; i++)
            {
                float theta = i * Mathf.PI * 2 / ring.Length;
                ring[i].position = flight.position + new Vector3(Mathf.Cos(theta), 0, Mathf.Sin(theta)) * blastRadius;
                ring[i].gameObject.SetActive(showBlastRing && blastRadius > 0);
            }
        }
        else
        {
            root.gameObject.SetActive(false);
            flight.PredictRocket(); // 직선 비행은 SphereCast 한 번이면 충분
        }
        Last = flight;
        Range = Vector3.ProjectOnPlane(flight.position - origin, Vector3.up).magnitude;

        // STEP 4
        label.gameObject.SetActive(showDistance);
        if (!showDistance) return;
        var eye = host.Eye;
        Vector3 view = eye.WorldToViewportPoint(flight.position);
        if (view.z < 0) view = new Vector3(1 - view.x, 0, 0); // 카메라 뒤쪽이면 화면 아래로 밀어낸다
        label.rectTransform.anchorMin = label.rectTransform.anchorMax =
            new Vector2(Mathf.Clamp(view.x, .10f, .90f), Mathf.Clamp(view.y, .12f, .88f));
        if (launch.lob)
            label.text = $"[   {Range:0.0} m   ]\n<size=70%>FUSE {flight.age:0.00} s   /   BLAST {blastRadius:0} m</size>";
        else
        {
            int range = Mathf.RoundToInt(Vector3.Distance(eye.transform.position, flight.position));
            label.text = flight.contact ? $"[   +   ]\n<size=70%>IMPACT    {range} m</size>" : "[       ]\n<size=70%>OUT OF RANGE</size>";
        }
    }

    public void Hide()
    {
        if (root) root.gameObject.SetActive(false);
        if (label) label.gameObject.SetActive(false);
    }

    void Discard()
    {
        if (root) Destroy(root.gameObject);
        if (label) Destroy(label.gameObject);
        root = null; label = null;
    }

    protected override void OnDisable()
    {
        Hide();
        base.OnDisable();
    }

    void OnDestroy() => Discard();
}
