using System;
using UnityEngine;

// Sunny crash site -> misty jungle -> dusk -> storm.
public class MoodController : MonoBehaviour
{
    [Serializable]
    public class Mood
    {
        public Color sunColor = Color.white;
        public float sunIntensity = 1.2f;
        public Color fogColor = new Color(0.7f, 0.8f, 0.85f);
        public float fogDensity = 0.004f;
        public Color ambient = new Color(0.6f, 0.65f, 0.7f);
    }

    [SerializeField] private Light sun;
    [Tooltip("One per objective, in mission order (6).")]
    [SerializeField] private Mood[] moods;
    [SerializeField] private float blendSpeed = 0.4f;

    private void Start()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    }

    private int lastIndex = -1;
    private float settleTimer;

    private void Update()
    {
        if (moods == null || moods.Length == 0 || MissionManager.Instance == null)
            return;

        int index = Mathf.Clamp(
            MissionManager.Instance.CurrentObjectiveIndex, 0, moods.Length - 1);

        // Blend for a while after each change, then stop touching the lighting.
        if (index != lastIndex)
        {
            lastIndex = index;
            settleTimer = 12f;
        }

        if (settleTimer <= 0f)
            return;

        settleTimer -= Time.deltaTime;

        Mood mood = moods[index];
        float t = blendSpeed * Time.deltaTime;

        if (sun != null)
        {
            sun.color = Color.Lerp(sun.color, mood.sunColor, t);
            sun.intensity = Mathf.Lerp(sun.intensity, mood.sunIntensity, t);
        }

        RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, mood.fogColor, t);
        RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, mood.fogDensity, t);
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, mood.ambient, t);
    }
}
