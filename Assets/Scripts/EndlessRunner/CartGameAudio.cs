using UnityEngine;

public class CartGameAudio : MonoBehaviour
{
    public static CartGameAudio Instance;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void PlayClipAtPoint3D(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) return;
        AudioSource.PlayClipAtPoint(clip, position, volume);
       
    }
}
