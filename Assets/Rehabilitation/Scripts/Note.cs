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
    // 音符的类型
    public NoteType noteType;
    public int noteIndex = -1;
    // 当音符被选中时播放的音效
    public AudioClip noteSound;

    // 音频源组件，用于播放音效
    private AudioSource audioSource;

    private void Awake()
    {
        // 确保音符有一个用于播放声音的 AudioSource 组件
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.clip = noteSound;
    }
    public void SetToGrayScale()
    {
        transform.GetChild(0).GetComponent<Image>().color = new Color(0.5f, 0.5f, 0.5f); // 灰色效果
    }

    public void RestoreOriginalColor()
    {
        transform.GetChild(0).GetComponent<Image>().color = Color.white; // 恢复原始颜色
    }
    // 在需要时播放音符声音的函数
    public void PlayNoteSound()
    {
        if (noteSound != null)
        {
            audioSource.Play();
        }
    }

    public void AnimateNote()
    {
        // 示例：使用DOTween来放大然后恢复
        transform.DOScale(1.2f, 0.1f).SetLoops(2, LoopType.Yoyo);
       
    }
    public void SplashNote()
    {
        // 示例：使用DOTween来放大然后恢复
        transform.DOScale(1.2f, 0.1f).SetLoops(2, LoopType.Yoyo);
        transform.GetComponentInChildren<Image>().sprite = Splash;
        transform.GetComponentInChildren<Image>().color = NoteColor;
    }

    
}