using UnityEngine;

public class CartGameAudio : MonoBehaviour
{
    public static CartGameAudio Instance;

    private void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;
            Debug.Log("CartGameAudio initialized successfully");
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
