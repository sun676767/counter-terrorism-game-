using System;
using UnityEngine;

// LAB 2 · 무기별 주스 수치표. 슬롯 순서는 RaidRules.weapons 와 같다 (권총 · 소총 · 수류탄 · RPG).
// 플레이 중에 이 에셋 값을 바꿔도 즉시 반영된다 (ScriptableObject 는 플레이 모드 변경이 저장된다).
[CreateAssetMenu(menuName = "Physics Raid/Juice Profile")]
public sealed class RaidJuiceProfile : ScriptableObject
{
    [Serializable]
    public class Weapon
    {
        public string label;
        [Header("STEP 1 · Recoil")]
        [Tooltip("한 발마다 카메라가 들리는 각도 (deg)")] public float kick = 2;
        [Tooltip("초당 복귀 속도 (deg/s)")] public float recovery = 22;
        public float maxKick = 6;
        [Range(0, 1)] [Tooltip("제동기(Brake) 장착 시 반동 배율")] public float brakeFactor = .52f;
        [Tooltip("뷰모델이 뒤/위로 밀리는 양 (kick 1도당 m)")] public float punchBack = .014f, punchUp = .003f;
        [Tooltip("뷰모델이 좌우로 비틀리는 최대 각도")] public float tilt = 2;
        [Header("STEP 2 · Screen shake")]
        [Range(0, 1)] [Tooltip("발사마다 더하는 trauma (0~1)")] public float trauma = .07f;
        [Header("STEP 3 · Muzzle flash")]
        public Color flashColor = new(1, .82f, .45f);
        public float flashIntensity = 2.5f, flashRange = 3.5f, flashTime = .045f, flashSize = .07f;
        [Header("STEP 4 · Impact")]
        public int sparks = 5;
        public float sparkSpeed = 3.5f;
        [Tooltip("이 무기로 처치했을 때 멈추는 시간 (s)")] public float killStop = .045f;
        [Tooltip("발사 순간 FOV 펀치 (deg)")] public float fovPunch;
        [Header("STEP 5 · Brass")]
        public bool shell = true;
        public Vector3 shellSize = new(.009f, .016f, .009f);
    }

    public Weapon[] weapons =
    {
        new() { label = "Pistol", kick = 1.98f, recovery = 22, trauma = .07f, flashIntensity = 2.5f, flashSize = .07f, sparks = 5, killStop = .045f },
        new() { label = "Rifle", kick = 1.32f, recovery = 22, trauma = .05f, punchBack = .011f, tilt = 1.2f, flashColor = new Color(1, .74f, .36f),
                flashIntensity = 3, flashTime = .035f, flashSize = .09f, sparks = 4, killStop = .03f, shellSize = new Vector3(.011f, .022f, .011f) },
        new() { label = "Grenade", kick = 1.5f, recovery = 14, trauma = .04f, punchBack = .02f, tilt = 4, flashIntensity = 0, sparks = 0,
                killStop = .06f, shell = false },
        new() { label = "RPG", kick = 6, recovery = 14, trauma = .35f, punchBack = .02f, tilt = 3, flashColor = new Color(1, .55f, .25f),
                flashIntensity = 6, flashRange = 6, flashTime = .08f, flashSize = .16f, sparks = 0, killStop = .08f, fovPunch = 4, shell = false },
    };

    [Header("STEP 2 · Shake shape")]
    public float maxShakeAngle = 5;
    public float maxShakeRoll = 3;
    public float shakeFrequency = 22;
    [Tooltip("초당 감소하는 trauma")] public float traumaDecay = 1.6f;

    [Header("STEP 4 · Hit feedback")]
    public Color hitColor = new(.95f, .94f, .87f);
    public Color killColor = new(1, .33f, .24f);
    public float markerTime = .16f;
    [Range(.01f, 1)] public float stopTimeScale = .05f;

    [Header("STEP 6 · Blast")]
    [Range(0, 1)] public float blastTrauma = .9f;
    [Tooltip("폭발 반경의 몇 배 거리까지 흔들림이 전해지는가")] public float blastReach = 3;
    public float blastFov = 7;
    public float blastLight = 9;

    [Header("STEP 7 · Hurt")]
    [Range(0, 1)] public float hurtTrauma = .28f;
    public Color hurtTint = new(.85f, .08f, .05f, .38f);

    [Header("Reticle")]
    public float bloomPerKick = .09f;

    public Weapon For(int slot) => weapons[Mathf.Clamp(slot, 0, weapons.Length - 1)];
}
