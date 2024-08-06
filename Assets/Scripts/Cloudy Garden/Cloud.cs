using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening; // 引入DoTween命名空间

public class Cloud : GameItems
{
    CloudMovement cloudMovement;
    public GameObject rainPrefab; // 雨滴的预制体
    public AudioSource audioSource;
    Vector3 originalScale;
    private void Awake()
    {
        cloudMovement = GetComponent<CloudMovement>();
        originalScale = transform.localScale;
    }

    public override void GoNext()
    {
        cloudMovement.SwitchMovement();
    }
    
    public override void GoLast()
    {
        // 实现留空
    }

    public override void SelectItem()
    {
        MakeRain();
        Debug.Log("Raining");
    }

    public void MakeRain()
    {
        // 首先，使云彩变大然后变回原始大小
        transform.DOScale(originalScale * 1.2f, 0.5f).OnComplete(() =>
            {
                Debug.Log("Enlarged");
                audioSource.Play(); // 在变大动画完成后，播放音效

                // 使用保存的初始值来缩小云彩
                transform.DOScale(originalScale, 0.5f).OnComplete(() =>
                {
                    Debug.Log("back");
                    // 在云彩回到原始大小后生成雨滴
                    Instantiate(rainPrefab, transform.position-new Vector3(0,0,0.01f), Quaternion.identity);
                });
            });
    }
}