using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening; // 引入DoTween命名空间

public class Cloud : GameItems
{
    CloudMovement cloudMovement;
    public GameObject rainPrefab; // 雨滴的预制体
    public AudioSource audioSource;
    private void Awake()
    {
        cloudMovement = GetComponent<CloudMovement>();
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

    void MakeRain()
    {
        // 首先，使云彩变大然后变回原始大小
        transform.DOScale(transform.localScale * 1.2f, 0.5f) // 使云彩增大20%，持续时间为0.5秒
            .OnComplete(() =>
            {
                audioSource.Play();// 在变大动画完成后，使云彩缩回原始大小
                transform.DOScale(transform.localScale / 1.2f, 0.5f).OnComplete(() =>
                {
                    // 在云彩回到原始大小后生成雨滴
                    Instantiate(rainPrefab, transform.position, Quaternion.identity);
                });
            });
    }
}