using UnityEngine;
using System;

public class RealTimeDayNightCycle : MonoBehaviour
{
    public Light directionalLight;
    public AnimationCurve lightCurve; // Animation curve controlling light intensity
    public AnimationCurve ambientCurve; // Animation curve controlling ambient light
    public bool debugMode = false; // Debug mode toggle
    public float debugCycleDuration = 60f; // Day/night cycle duration in debug mode (seconds)

    private float debugTime = 0f;

    void Start()
    {
        // Initialize the ambient light curve if unset
        if (ambientCurve == null)
        {
            ambientCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(1, 1));
        }

        // Initialize the light intensity curve if unset
        if (lightCurve == null)
        {
            lightCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(1, 1));
        }
    }

    void Update()
    {
        float cycle;

        if (debugMode)
        {
            // Use debugTime to simulate the cycle in debug mode
            debugTime += Time.deltaTime;
            cycle = (debugTime % debugCycleDuration) / debugCycleDuration;
        }
        else
        {
            // Get the current time
            DateTime currentTime = DateTime.Now;
            float hours = currentTime.Hour + currentTime.Minute / 60f + currentTime.Second / 3600f;

            // Convert the current time to a fraction of the day
            cycle = hours / 24f;
        }

        // Map time to the sun angle, highest at noon and lowest at midnight
        float angle = Mathf.Lerp(-90, 270, cycle);
        directionalLight.transform.rotation = Quaternion.Euler(angle, 90, 0);

        // Adjust light intensity using the animation curve
        float lightIntensity = lightCurve.Evaluate(cycle);
        directionalLight.intensity = lightIntensity;

        // Adjust ambient light intensity
        float ambientIntensity = ambientCurve.Evaluate(cycle);
        RenderSettings.ambientIntensity = ambientIntensity;

        // Log the current time and corresponding brightness
    //    Debug.Log($"Current mode: {(debugMode ? "Debug mode" : "Real-time mode")}, Current time: {(debugMode ? "Simulated time" : DateTime.Now.ToString("HH:mm:ss"))}, Light intensity: {lightIntensity}, Ambient intensity: {ambientIntensity}, Sun angle: {angle}");
    }
}
