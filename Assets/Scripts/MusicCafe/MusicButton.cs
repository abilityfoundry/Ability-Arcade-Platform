using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MusicButton : MonoBehaviour
{
    private Vector2 initialPosition, initialPositionEffect;
    public float moveDistance = 5f; // 按下时按钮移动的距离
    public Material normalMaterial; // 按钮的正常材质
    public Material glowMaterial; // 按钮按下时的发光材质
    public Image buttonImage;
    public GameObject Effect;
    
   
    void Awake()
    {
        //buttonImage = GetComponent<Image>();
        initialPosition = GetComponent<RectTransform>().anchoredPosition;
        initialPositionEffect=Effect.GetComponent<RectTransform>().anchoredPosition;
    }

    // 按钮按下时调用此方法
    public void AnimateButtonDown()
    {
        if (!MusicManager.Instance.isReady)
        {
            MusicManager.Instance.isReady = true;
            MusicManager.Instance.ReadyPanel.GetComponent<ReadyPanel>().HitEffect();
            MusicManager.Instance.ReadyPanel.SetActive(false);
        }
        else {
            
//        Debug.Log("音乐按钮按下");
        GetComponent<RectTransform>().anchoredPosition = new Vector2(initialPosition.x, initialPosition.y - moveDistance);
       Effect.GetComponent<RectTransform>().anchoredPosition = new Vector2(initialPositionEffect.x, initialPositionEffect.y - moveDistance);
        Effect.GetComponent<Animator>().Play("MusicButtonEffect",-1,0);
        buttonImage.material = glowMaterial; // 更改材质为发光材质
        }
    }

    // 按钮释放时调用此方法
    public void AnimateButtonUp()
    {
//        Debug.Log("音乐按钮返回");
        GetComponent<RectTransform>().anchoredPosition = initialPosition;
        Effect.GetComponent<RectTransform>().anchoredPosition = initialPositionEffect;
        buttonImage.material = normalMaterial; // 恢复到正常材质
    }
  public void MusicGameButton()
{
    if (GameManager.currentItem && Effect)
    {
        Note noteComponent = GameManager.currentItem.GetComponent<Note>();
        Image effectImageComponent = Effect.GetComponent<Image>();
        
        if (noteComponent != null && effectImageComponent != null&& MusicManager.Instance.continuePlaying)
        {
                GameManager.currentItem.GetComponent<NoteMovement>().PlayNoteSound();
                effectImageComponent.color = noteComponent.NoteColor;
        }
        else
        {
            Debug.Log("Note组件或Effect上的Image组件未找到.");
        }
    }
    else
    {
        Debug.Log("GameManager.currentItem或Effect为null.");
        if (Effect && Effect.GetComponent<Image>())
        {
            Effect.GetComponent<Image>().color = Color.white; // 提供一个默认反馈
        }
    }
}
}