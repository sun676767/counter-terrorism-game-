using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// 모든 랩 샌드박스가 공유하는 "작은 무대": 카메라 · 조명 · UI 캔버스 · 폰트 · 이동 조작.
// IRaidHost 를 구현하므로, 모듈 입장에서는 진짜 게임(RaidGame)과 구별되지 않는다.
// → 샌드박스에서 검증한 모듈을 그대로 게임에 옮겨 붙일 수 있는 이유.
public sealed class LabRig : MonoBehaviour, IRaidHost
{
    public Camera Eye { get; private set; }
    public Transform World => transform;
    public RectTransform Overlay { get; private set; }
    public TMP_FontAsset Font { get; private set; }

    [Tooltip("true: 커서 잠금 FPS 시점 (Tab 으로 전환) / false: 우클릭을 누른 채 시선 회전")]
    public bool lockedLook;
    public bool allowTabToggle = true;
    public bool allowFly = true;
    [Tooltip("false 이면 카메라를 건드리지 않는다 (엔딩 연출이 카메라를 가져갈 때)")]
    public bool controlCamera = true;
    public float moveSpeed = 5, baseFov = 60;
    public float yaw, pitch;
    /// 샌드박스가 매 프레임 넣어주는 주스 오프셋 (RaidGame 이 하는 일과 같다)
    public RaidFeel feel;

    public static LabRig Create(Transform parent, Vector3 eyePosition, float yaw, float pitch = 0)
    {
        var rig = new GameObject("Lab rig").AddComponent<LabRig>();
        rig.transform.SetParent(parent, false);
        rig.yaw = yaw; rig.pitch = pitch;
        rig.Build(eyePosition);
        return rig;
    }

    void Build(Vector3 eyePosition)
    {
        var sun = new GameObject("Lab sun").AddComponent<Light>();
        sun.transform.SetParent(transform, false);
        sun.type = LightType.Directional; sun.intensity = 1.7f; sun.shadows = LightShadows.Soft;
        sun.color = new Color(1, .96f, .9f);
        sun.transform.rotation = Quaternion.Euler(50, -30, 0);

        Eye = new GameObject("Lab camera").AddComponent<Camera>();
        Eye.transform.SetParent(transform, false);
        Eye.transform.position = eyePosition;
        Eye.nearClipPlane = .035f; Eye.farClipPlane = 220; Eye.fieldOfView = baseFov;
        Eye.tag = "MainCamera";
        Eye.gameObject.AddComponent<AudioListener>();
        var data = Eye.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .008f; RenderSettings.fogColor = new Color(.60f, .70f, .72f);

        var canvas = new GameObject("Lab overlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.transform.SetParent(transform, false);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        Overlay = (RectTransform)canvas.transform;
        if (!FindAnyObjectByType<EventSystem>())
        {
            var events = new GameObject("Lab events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        Font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (!Font) Font = TMP_Settings.defaultFontAsset;
    }

    void Update()
    {
        var keys = Keyboard.current; var mouse = Mouse.current;
        if (keys == null || mouse == null || !controlCamera) return;
        if (allowTabToggle && keys.tabKey.wasPressedThisFrame) lockedLook = !lockedLook;
        Cursor.lockState = lockedLook ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockedLook;
        if (lockedLook || mouse.rightButton.isPressed)
        {
            Vector2 look = mouse.delta.ReadValue() * .12f * (Eye.fieldOfView / 60f);
            yaw += look.x; pitch = Mathf.Clamp(pitch - look.y, -85, 85);
        }
        Vector3 move = new((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
            allowFly ? (keys.eKey.isPressed ? 1 : 0) - (keys.qKey.isPressed ? 1 : 0) : 0,
            (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
        float speed = moveSpeed * (keys.leftShiftKey.isPressed ? 3 : 1);
        Vector3 flat = Quaternion.Euler(0, yaw, 0) * new Vector3(move.x, 0, move.z);
        Eye.transform.position += (flat + Vector3.up * move.y) * speed * Time.unscaledDeltaTime;
    }

    void LateUpdate()
    {
        if (!controlCamera) return;
        Eye.transform.rotation = Quaternion.Euler(pitch - feel.kick + feel.shake.x, yaw + feel.shake.y, feel.shake.z);
        Eye.fieldOfView = baseFov + feel.fov;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
}
