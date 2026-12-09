using UnityEngine;
using TMPro;

// Realistic day and night cycle.
//
// 1 real second = 1 game minute (a 24 minute day), like GTA.
// The sun rises in the east, crosses the sky and sets in the west. At night the same
// directional light becomes the moon, so there is only ever ONE light and ONE shadow pass.
//
// By day (sun more than ~30 degrees up) every value equals the scene's original lighting,
// so the daytime look is untouched. Only dawn, dusk and night differ.
//
// Cost: a handful of property writes four times a second. No extra lights, cameras,
// reflection probes, GI updates or per-frame allocations.
public class DayNightCycle : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The scene's Directional Light.")]
    [SerializeField] private Light sun;

    [Tooltip("Assets/Shaders/LastSignalDayNightSky. Leave empty to only tint the existing sky.")]
    [SerializeField] private Shader skyShader;

    [Tooltip("Optional HUD clock.")]
    [SerializeField] private TMP_Text clockText;

    [Header("Time")]
    [Range(0f, 24f)]
    [SerializeField] private float startHour = 9f;

    [Tooltip("Game minutes per real second. 1 = a 24 minute day.")]
    [SerializeField] private float gameMinutesPerSecond = 1f;

    [Header("Sun path")]
    [Tooltip("Highest the sun gets at noon.")]
    [Range(35f, 85f)]
    [SerializeField] private float maxSunElevation = 62f;

    [Tooltip("Where the moon is compared with the exact opposite of the sun.")]
    [SerializeField] private float moonYawOffset = 25f;

    [Header("Sun look")]
    [Tooltip("Sun colour just after sunrise and just before sunset.")]
    [SerializeField] private Color horizonSunColor = new Color(1f, 0.55f, 0.28f);

    [Header("Night look")]
    [SerializeField] private Color moonColor = new Color(0.55f, 0.66f, 1f);
    [SerializeField] private float moonIntensity = 0.7f;
    [Tooltip("Ambient light at night. 1 = same as day.")]
    [Range(0f, 1f)]
    [SerializeField] private float nightAmbient = 0.14f;
    [Tooltip("Reflections at night. 1 = same as day.")]
    [Range(0f, 1f)]
    [SerializeField] private float nightReflection = 0.12f;
    [SerializeField] private Color nightSkyTint = new Color(0.03f, 0.045f, 0.09f);
    [SerializeField] private Color duskSkyTint = new Color(1f, 0.62f, 0.5f);

    [Header("Fog (0 during the day)")]
    [SerializeField] private float nightFogDensity = 0.004f;
    [SerializeField] private Color nightFogColor = new Color(0.04f, 0.06f, 0.11f);
    [SerializeField] private Color duskFogColor = new Color(0.6f, 0.4f, 0.34f);

    [Header("Painted sun in the sky texture")]
    [Tooltip("Direction (compass yaw) of the sun painted into the sky texture.")]
    [SerializeField] private float paintedSunYaw = 156f;
    [Tooltip("Height of that painted sun in degrees.")]
    [SerializeField] private float paintedSunElevation = 27f;
    [Tooltip("0 keeps the painted sun, 1 softens it so only the real sun is bright.")]
    [Range(0f, 1f)]
    [SerializeField] private float softenPaintedSun = 0.85f;

    [Header("Story")]
    [Tooltip("When this objective becomes active the clock speeds up until night. -1 disables. 5 = the final stand.")]
    [SerializeField] private int nightAtObjective = 5;
    [SerializeField] private float nightStartHour = 20.5f;
    [Tooltip("Game minutes per second while skipping to night.")]
    [SerializeField] private float fastForwardMinutesPerSecond = 120f;

    [Header("Performance")]
    [Tooltip("Seconds between lighting updates. 0.25 is smooth and nearly free.")]
    [SerializeField] private float updateInterval = 0.25f;

    public float Hour => hour;
    public bool IsNight => elevation < -2f;

    private float hour;
    private float elevation;
    private float tick;
    private int lastMinute = -1;

    // Original scene values, so the day look is preserved exactly.
    private Color baseSunColor;
    private float baseSunIntensity;
    private float baseAzimuth;
    private float yawOffset;
    private float latitude;

    private Material skyMaterial;
    private bool customSky;
    private Color baseTint = Color.white;

    private static readonly int SkyMul = Shader.PropertyToID("_SkyMul");
    private static readonly int SunDir = Shader.PropertyToID("_SunDir");
    private static readonly int SunColor = Shader.PropertyToID("_SunColor");
    private static readonly int MoonDir = Shader.PropertyToID("_MoonDir");
    private static readonly int PaintedSun = Shader.PropertyToID("_PaintedSun");
    private static readonly int GlowColor = Shader.PropertyToID("_GlowColor");
    private static readonly int StarAmount = Shader.PropertyToID("_StarAmount");
    private static readonly int StarRow0 = Shader.PropertyToID("_StarRow0");
    private static readonly int StarRow1 = Shader.PropertyToID("_StarRow1");
    private static readonly int StarRow2 = Shader.PropertyToID("_StarRow2");
    private static readonly int TintId = Shader.PropertyToID("_Tint");

    private void Awake()
    {
        if (sun == null)
            sun = RenderSettings.sun != null ? RenderSettings.sun : FindFirstObjectByType<Light>();

        if (sun == null)
        {
            Debug.LogWarning("DayNightCycle: no Directional Light found.");
            enabled = false;
            return;
        }

        baseSunColor = sun.color;
        baseSunIntensity = sun.intensity;

        Vector3 towardsSun = -sun.transform.forward;
        baseAzimuth = Mathf.Atan2(towardsSun.x, towardsSun.z) * Mathf.Rad2Deg;

        latitude = 90f - maxSunElevation;
        hour = Mathf.Repeat(startHour, 24f);

        // Turn the sun path so that at the start hour it comes from the original direction.
        Vector3 start = LocalSunVector(hour);
        float startAzimuth = Mathf.Atan2(start.x, start.z) * Mathf.Rad2Deg;
        yawOffset = baseAzimuth - startAzimuth;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;

        SetUpSky();
        Apply();
    }

    private void OnDestroy()
    {
        if (skyMaterial != null)
            Destroy(skyMaterial);
    }

    private void SetUpSky()
    {
        Material original = RenderSettings.skybox;

        if (original == null)
            return;

        if (skyShader != null && skyShader.isSupported && original.HasProperty("_Tex"))
        {
            skyMaterial = new Material(skyShader);
            skyMaterial.SetTexture("_Tex", original.GetTexture("_Tex"));

            if (original.HasProperty("_Tint")) skyMaterial.SetColor("_Tint", original.GetColor("_Tint"));
            if (original.HasProperty("_Exposure")) skyMaterial.SetFloat("_Exposure", original.GetFloat("_Exposure"));
            if (original.HasProperty("_Rotation")) skyMaterial.SetFloat("_Rotation", original.GetFloat("_Rotation"));

            customSky = true;
        }
        else
        {
            // No shader: copy the sky and only darken it at night. Never edit the project's own material.
            skyMaterial = new Material(original);
            baseTint = skyMaterial.HasProperty("_Tint") ? skyMaterial.GetColor("_Tint") : Color.white;
            customSky = false;

            if (skyShader != null)
                Debug.LogWarning("DayNightCycle: the sky shader is not supported or the sky has no cubemap, using the simple sky tint instead.");
        }

        RenderSettings.skybox = skyMaterial;
    }

    private void Update()
    {
        if (!IsClockRunning())
            return;

        float minutes = gameMinutesPerSecond;

        if (WantsNightSkip())
            minutes = fastForwardMinutesPerSecond;

#if UNITY_EDITOR
        // Testing: hold ] to speed time up.
        if (Input.GetKey(KeyCode.RightBracket))
            minutes = 90f;
#endif

        hour = Mathf.Repeat(hour + Time.deltaTime * minutes / 60f, 24f);

        tick -= Time.deltaTime;

        if (tick <= 0f)
        {
            tick = updateInterval;
            Apply();
        }
    }

    // Time stands still in menus, pause, cinematics and end screens.
    private bool IsClockRunning()
    {
        if (Time.timeScale <= 0f)
            return false;

        return GameManager.Instance == null || GameManager.Instance.IsPlaying;
    }

    private bool WantsNightSkip()
    {
        if (nightAtObjective < 0 || MissionManager.Instance == null)
            return false;

        if (MissionManager.Instance.CurrentObjectiveIndex < nightAtObjective)
            return false;

        bool alreadyNight = hour >= nightStartHour || hour < 5f;
        return !alreadyNight;
    }

    public void SetHour(float newHour)
    {
        hour = Mathf.Repeat(newHour, 24f);
        Apply();
    }

    // ---------- Sun and moon positions ----------

    // Sun direction for an hour with north = +Z and east = +X (before the scene yaw is applied).
    private Vector3 LocalSunVector(float h)
    {
        float hourAngle = (h - 12f) * 15f * Mathf.Deg2Rad;
        float lat = latitude * Mathf.Deg2Rad;

        return new Vector3(
            -Mathf.Sin(hourAngle),
            Mathf.Cos(lat) * Mathf.Cos(hourAngle),
            -Mathf.Sin(lat) * Mathf.Cos(hourAngle));
    }

    private void Apply()
    {
        Quaternion yaw = Quaternion.Euler(0f, yawOffset, 0f);
        Vector3 toSun = yaw * LocalSunVector(hour);
        elevation = Mathf.Asin(Mathf.Clamp(toSun.y, -1f, 1f)) * Mathf.Rad2Deg;

        Vector3 toMoon = Quaternion.Euler(0f, moonYawOffset, 0f) * new Vector3(-toSun.x, -toSun.y, -toSun.z);
        float moonElevation = -elevation;

        // Smooth 0..1 values from the sun's height.
        float lightAmount = Smooth(-1.5f, 22f, elevation);
        float colourAmount = Smooth(0f, 30f, elevation);
        float skyDay = Smooth(-8f, 6f, elevation);
        float skyWhite = Smooth(4f, 30f, elevation);
        float envAmount = Smooth(-8f, 20f, elevation);
        float duskAmount = 1f - Smooth(2f, 25f, elevation);

        ApplyLight(toSun, toMoon, lightAmount, colourAmount, moonElevation);
        ApplyEnvironment(envAmount, duskAmount, skyDay);
        ApplySky(toSun, toMoon, skyDay, skyWhite, moonElevation);
        UpdateClock();
    }

    private void ApplyLight(Vector3 toSun, Vector3 toMoon, float lightAmount, float colourAmount, float moonElevation)
    {
        Transform t = sun.transform;

        if (elevation > -1.5f)
        {
            t.rotation = Quaternion.LookRotation(-toSun);
            sun.color = Color.Lerp(horizonSunColor, baseSunColor, colourAmount);
            sun.intensity = baseSunIntensity * lightAmount;
        }
        else
        {
            t.rotation = Quaternion.LookRotation(-toMoon);
            sun.color = moonColor;
            sun.intensity = moonIntensity * Smooth(-2f, 15f, moonElevation);
        }
    }

    private void ApplyEnvironment(float envAmount, float duskAmount, float skyDay)
    {
        RenderSettings.ambientIntensity = Mathf.Lerp(nightAmbient, 1f, envAmount);
        RenderSettings.reflectionIntensity = Mathf.Lerp(nightReflection, 1f, envAmount);

        // Fog is zero in full daylight, so the day look is exactly as before.
        float nightness = 1f - skyDay;
        RenderSettings.fogDensity = nightFogDensity * duskAmount * (0.35f + 0.65f * nightness);
        RenderSettings.fogColor = Color.Lerp(duskFogColor, nightFogColor, nightness);
    }

    private void ApplySky(Vector3 toSun, Vector3 toMoon, float skyDay, float skyWhite, float moonElevation)
    {
        if (skyMaterial == null)
            return;

        Color dayTint = Color.Lerp(duskSkyTint, Color.white, skyWhite);
        Color skyMul = Color.Lerp(nightSkyTint, dayTint, skyDay);

        if (!customSky)
        {
            skyMaterial.SetColor(TintId, baseTint * skyMul);
            return;
        }

        // Glow around sunrise and sunset, strongest while the sun is near the horizon.
        float glow = Smooth(-9f, 0f, elevation) * (1f - Smooth(0f, 14f, elevation));

        skyMaterial.SetColor(SkyMul, skyMul);

        float sunStrength = Smooth(-3f, 2f, elevation);
        skyMaterial.SetVector(SunDir, new Vector4(toSun.x, toSun.y, toSun.z, sunStrength));
        skyMaterial.SetVector(SunColor, Color.Lerp(horizonSunColor, baseSunColor, Smooth(0f, 30f, elevation)));

        float moonStrength = Smooth(-3f, 4f, moonElevation);
        skyMaterial.SetVector(MoonDir, new Vector4(toMoon.x, toMoon.y, toMoon.z, moonStrength));

        Vector3 painted = Quaternion.Euler(-paintedSunElevation, paintedSunYaw, 0f) * Vector3.forward;
        skyMaterial.SetVector(PaintedSun, new Vector4(painted.x, painted.y, painted.z, softenPaintedSun));

        Color glowColor = Color.Lerp(duskSkyTint, horizonSunColor, 0.5f);
        skyMaterial.SetVector(GlowColor, new Vector4(glowColor.r, glowColor.g, glowColor.b, glow * 0.9f));

        skyMaterial.SetFloat(StarAmount, (1f - skyDay) * (1f - skyDay));

        // The stars turn slowly around the celestial pole during the night.
        Quaternion yaw = Quaternion.Euler(0f, yawOffset, 0f);
        Vector3 pole = yaw * new Vector3(0f, Mathf.Sin(latitude * Mathf.Deg2Rad), Mathf.Cos(latitude * Mathf.Deg2Rad));
        Quaternion spin = Quaternion.AngleAxis(hour * 15f, pole);
        Matrix4x4 inverse = Matrix4x4.Rotate(Quaternion.Inverse(spin));

        skyMaterial.SetVector(StarRow0, inverse.GetRow(0));
        skyMaterial.SetVector(StarRow1, inverse.GetRow(1));
        skyMaterial.SetVector(StarRow2, inverse.GetRow(2));
    }

    private void UpdateClock()
    {
        if (clockText == null)
            return;

        int total = Mathf.FloorToInt(hour * 60f);

        if (total == lastMinute)
            return;

        lastMinute = total;
        clockText.text = (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }

    private static float Smooth(float from, float to, float value)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((value - from) / (to - from)));
    }
}
