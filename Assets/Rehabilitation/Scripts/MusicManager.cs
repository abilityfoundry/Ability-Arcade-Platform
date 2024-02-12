using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class MusicManager : MonoBehaviour
{
    public GameObject[] notePrefabs; // 存储不同颜色音符的Prefabs
    public Transform contentPanel; // 指向ScrollView的Content面板
    public static MusicManager Instance; // 使MusicManager能够被全局访问
    bool checkedFirstSelected = false;
    // 指向ScrollView的Content面板
    public GameObject firstObject,InfoPanel;
    public float noteDuration = 0.5f;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }

        GameManager.currentItem = firstObject;
        firstObject.GetComponent<Note>().UpdateSelectionVisual();
        GameManager.currentButton = InfoPanel;
    }
    private void Update()
    {
        //        Debug.Log(EventSystem.current.currentSelectedGameObject);
        if (!checkedFirstSelected)
        {
            if (EventSystem.current.currentSelectedGameObject != null)
            {
                GameManager.currentItem = EventSystem.current.currentSelectedGameObject;
                Debug.Log("初始选择物体" + EventSystem.current.currentSelectedGameObject.name);
            }
            else
            {
                Debug.Log("NOT DEFINE");
            }

            checkedFirstSelected = true;
        }
    }

    // 根据NoteType添加音符Prefab到容器中
    public void AddNoteToContainer(Note.NoteType noteType)
    {
        int index = (int)noteType;
        if (index >= 0 && index < notePrefabs.Length)
        {
            Instantiate(notePrefabs[index], contentPanel);
        }
    }
    public void RemoveLastNote()
    {
        if (contentPanel.childCount > 0)
        {
            // 获取最后一个子元素
            Transform lastNote = contentPanel.GetChild(contentPanel.childCount - 1);

            // 销毁最后一个音符GameObject
            Destroy(lastNote.gameObject);
        }
    }
    // 根据音符类型（颜色）添加音符
    public void AddNote(int noteIndex)
    {
        if (noteIndex < 0 || noteIndex >= notePrefabs.Length) return;
        Instantiate(notePrefabs[noteIndex], contentPanel);
        Debug.Log("加入新音符");
    }

    public void PlaySequence()
    {
        StartCoroutine(PlayNotesSequence());
    }

    IEnumerator PlayNotesSequence()
    {
        foreach (Transform noteTransform in contentPanel)
        {
            Note note = noteTransform.GetComponent<Note>();
            if (note != null && note.noteSound != null)
            {
                // 播放音符的音效
                AudioSource.PlayClipAtPoint(note.noteSound, Camera.main.transform.position);
                // 等待noteDuration时间后再播放下一个音符
                yield return new WaitForSeconds(noteDuration);
            }
        }
    }

}