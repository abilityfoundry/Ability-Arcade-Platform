using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ReadyPanel : MonoBehaviour
{
    public Image noteImage;
    private Vector3 originalScale;  // 用于存储原始缩放
    private float originalAlpha;
    public GameObject ReadyPanelEffect;
    private void Start()
    {
        originalScale = ReadyPanelEffect.transform.localScale;
        originalAlpha = noteImage.color.a;
    }
    public void HitEffect()
    {
        // 激活面板并应用初始状态
        ReadyPanelEffect.SetActive(true);
       // ReadyPanelEffect.transform.localScale = originalScale;
        noteImage.color = new Color(noteImage.color.r, noteImage.color.g, noteImage.color.b, originalAlpha);

        // 执行缩放动画
        ReadyPanelEffect.transform.DOScale(3f, 0.2f);

        // 执行淡出动画，并在完成后恢复初始状态并隐藏
        noteImage.DOFade(0, 0.3f).OnComplete(() =>
        {
            Debug.Log("恢复初始状态");
            ReadyPanelEffect.SetActive(false);
            ReadyPanelEffect.transform.localScale = originalScale;
            noteImage.color = new Color(noteImage.color.r, noteImage.color.g, noteImage.color.b, originalAlpha);
        });
        
    }


}
