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
        
    }

    public override void SelectItem()
    {
        MakeRain();
        Debug.Log("Raining");
    }

    public void MakeRain()
    {
        FlowerGameManager.Instance.AddAttempts();
        transform.DOScale(originalScale * 1.2f, 0.5f).OnComplete(() =>
            {
                Debug.Log("Enlarged");
                audioSource.Play(); 

               
                transform.DOScale(originalScale, 0.5f).OnComplete(() =>
                {
                    Debug.Log("back");
                   
                    Instantiate(rainPrefab, transform.position-new Vector3(0,0,0.01f), Quaternion.identity);
                });
            });


    }
}