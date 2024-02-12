using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Note : GameItems
{
    public enum NoteType
    {
        Do,
        Re,
        Mi,
        Fa,
        So,
        La,
        Si,
        Empty
    }

    // 音符的类型
    public NoteType noteType;

    // 当音符被选中时播放的音效
    public AudioClip noteSound;

    // 音频源组件，用于播放音效
    private AudioSource audioSource;

    private void Awake()
    {
        // 获取或添加音频源组件
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    // 重写选中（select）方法
    public override void SelectItem()
    {
        MusicManager.Instance.AddNoteToContainer(noteType);
       
    }

    // 播放音符对应的声音
    private void PlayNoteSound()
    {
        if (noteSound != null && audioSource != null)
        {
            audioSource.clip = noteSound;
            audioSource.Play();
        }
    }

    public  override void UpdateSelectionVisual()
    {
        // 假设有一个方法来调整UI元素的位置以表现选中状态
        // 由于这个方法每次被调用时，都是针对当前被选中的项，所以不需要传入参数
        transform.localPosition += new Vector3(0, 2, 0); // 示意位置上移
        PlayNoteSound();
    }

    // 重置选中状态的视觉表现，如恢复原位
    public override void ResetSelectionVisual()
    {
        transform.localPosition -= new Vector3(0, 2, 0); // 示意恢复原位
    }
    public override void GoNext()
    {
        if (!NextItem.GetComponent<GameItems>().isSelectable)
        {
            NextItem.GetComponent<GameItems>().GoNext();
            return;
        }
        ResetSelectionVisual();
        NextItem.GetComponent<GameItems>().UpdateSelectionVisual();
        GameManager.currentItem = NextItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }
    }

    public override void GoLast()
    {
        if (!LastItem.GetComponent<GameItems>().isSelectable)
        {
            LastItem.GetComponent<GameItems>().GoLast();
            return;
        }
        ResetSelectionVisual();
        LastItem.GetComponent<GameItems>().UpdateSelectionVisual();
        GameManager.currentItem = LastItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }


    }
}