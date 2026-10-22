using System;
using UnityEngine;

public class VoiceInputManager : MonoBehaviour
{
    [Header("Voice Input Settings")]
    public float threshold = 0.1f;         
    public int clipLengthSeconds = 10;     

    private const int sampleWindow = 128;   

    private AudioClip microphoneClip;
    private bool voiceTriggered = false;   


    public static event Action OnVoiceTriggered;

    private void Start()
    {
        StartMicrophone();
    }

    private void Update()
    {
        if (microphoneClip != null)
        {
            float currentVolume = GetAveragedVolume();
            if (currentVolume > threshold && !voiceTriggered)
            {
                voiceTriggered = true;
                OnVoiceTriggered?.Invoke();
            }
            else if (currentVolume < threshold)
            {
                voiceTriggered = false;
            }
        }
    }

    private void StartMicrophone()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        Debug.LogWarning("Microphone is not available on WebGL.");
        return;
#else
        if (Microphone.devices.Length > 0)
        {
            microphoneClip = Microphone.Start(null, true, clipLengthSeconds, AudioSettings.outputSampleRate);
        }
        else
        {
            Debug.LogError("No microphone detected!");
        }
#endif
    }


    private float GetAveragedVolume()
    {
        if (microphoneClip == null)
            return 0f;

        float[] data = new float[sampleWindow];
#if UNITY_WEBGL && !UNITY_EDITOR
        return 0f;
#else
        int startPosition = Microphone.GetPosition(null) - sampleWindow + 1;
        if (startPosition < 0)
            return 0f;
        microphoneClip.GetData(data, startPosition);

        float sum = 0f;
        for (int i = 0; i < sampleWindow; i++)
        {
            sum += Mathf.Abs(data[i]);
        }
        return sum / sampleWindow;
#endif
    }
}
