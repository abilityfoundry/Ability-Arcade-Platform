using UnityEngine;

public class CartGameAudio : MonoBehaviour
{
    public static CartGameAudio Instance;

    private void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("CartGameAudio initialized successfully");
        }
        else 
        {
            Debug.LogWarning("Multiple CartGameAudio instances detected, destroying duplicate");
            Destroy(gameObject);
        }
    }

    public void PlayClipAtPoint3D(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) 
        {
            Debug.LogWarning("Attempted to play null audio clip");
            return;
        }
        
        try
        {
            AudioSource.PlayClipAtPoint(clip, position, volume);
            Debug.Log($"Playing audio clip: {clip.name} at position: {position}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error playing audio clip: {e.Message}");
        }
    }
    
    // Public method to check if audio system is working
    [ContextMenu("Test Audio System")]
    public void TestAudioSystem()
    {
        Debug.Log($"CartGameAudio Instance: {(Instance != null ? "Valid" : "Null")}");
        Debug.Log($"Audio system is {(Instance != null ? "working" : "not working")}");
    }
}
