using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
public class Note : MonoBehaviour
{
    public enum NoteType
    {
        Do, Re, Mi, Fa, So, La, Si
    }
    public Color NoteColor;
    public Sprite Splash;
    public bool isCompleted = false;
    // Note type
    public NoteType noteType;
    public int noteIndex = -1;
    // Sound played when the note is selected
    public AudioClip noteSound;

    // AudioSource used for sound effects
    private AudioSource audioSource;

    private void Awake()
    {
        // Ensure the note has an AudioSource for playback
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.clip = noteSound;
    }
    public void SetToGrayScale()
    {
        transform.GetChild(0).GetComponent<Image>().color = new Color(0.5f, 0.5f, 0.5f); // Greyed-out appearance
    }

    public void RestoreOriginalColor()
    {
        transform.GetChild(0).GetComponent<Image>().color = Color.white; // Restore the original color
    }
    // Play the note sound when needed
    public void PlayNoteSound()
    {
        if (noteSound != null)
        {
            audioSource.Play();
        }
    }

    public void AnimateNote()
    {
        // Example: use DOTween to enlarge and restore the scale
        transform.DOScale(1.2f, 0.1f).SetLoops(2, LoopType.Yoyo);
       
    }
    public void SplashNote()
    {
        // Example: use DOTween to enlarge and restore the scale
        transform.DOScale(1.2f, 0.1f).SetLoops(2, LoopType.Yoyo);
        transform.GetComponentInChildren<Image>().sprite = Splash;
        transform.GetComponentInChildren<Image>().color = NoteColor;
    }

    
}