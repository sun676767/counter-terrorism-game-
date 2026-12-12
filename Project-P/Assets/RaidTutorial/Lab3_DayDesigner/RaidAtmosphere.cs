using UnityEngine;

// 하늘 분위기(안개 + 태양) 한 벌. Day 마다 바꾸고(Lab 3), 엔딩에서 새벽으로 보간한다(Lab 4).
public struct RaidAtmosphere
{
    public Color fog;
    public float density;
    public Color sun;
    public float intensity;
    public Quaternion sunRotation;

    public static Light Sun()
    {
        if (RenderSettings.sun && RenderSettings.sun.isActiveAndEnabled) return RenderSettings.sun;
        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light.type == LightType.Directional && light.isActiveAndEnabled) return light;
        return null;
    }

    public static RaidAtmosphere Capture()
    {
        var sun = Sun();
        return new RaidAtmosphere
        {
            fog = RenderSettings.fogColor, density = RenderSettings.fogDensity,
            sun = sun ? sun.color : Color.white, intensity = sun ? sun.intensity : 1,
            sunRotation = sun ? sun.transform.rotation : Quaternion.Euler(50, -30, 0)
        };
    }

    public static RaidAtmosphere Of(RaidDay day) => new()
    {
        fog = day.fogColor, density = day.fogDensity, sun = day.sunColor, intensity = day.sunIntensity,
        sunRotation = Quaternion.Euler(day.sunAngles.x, day.sunAngles.y, 0)
    };

    public static RaidAtmosphere Lerp(RaidAtmosphere a, RaidAtmosphere b, float t) => new()
    {
        fog = Color.Lerp(a.fog, b.fog, t), density = Mathf.Lerp(a.density, b.density, t),
        sun = Color.Lerp(a.sun, b.sun, t), intensity = Mathf.Lerp(a.intensity, b.intensity, t),
        sunRotation = Quaternion.Slerp(a.sunRotation, b.sunRotation, t)
    };

    public void Apply()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fog; RenderSettings.fogDensity = density;
        var light = Sun();
        if (!light) return;
        light.color = sun; light.intensity = intensity; light.transform.rotation = sunRotation;
    }
}
