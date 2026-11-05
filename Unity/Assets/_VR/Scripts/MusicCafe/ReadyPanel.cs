using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ReadyPanel : MonoBehaviour
{
    public Image noteImage;
    private Vector3 originalScale;  // Stores the original scale
    private float originalAlpha;
    public GameObject ReadyPanelEffect;
    private void Start()
    {
        originalScale = ReadyPanelEffect.transform.localScale;
        originalAlpha = noteImage.color.a;
    }
    public void HitEffect()
    {
      
        ReadyPanelEffect.SetActive(true);
      
        noteImage.color = new Color(noteImage.color.r, noteImage.color.g, noteImage.color.b, originalAlpha);

     
        ReadyPanelEffect.transform.DOScale(3f, 0.2f);

      
        noteImage.DOFade(0, 0.3f).OnComplete(() =>
        {
         
            ReadyPanelEffect.SetActive(false);
            ReadyPanelEffect.transform.localScale = originalScale;
            noteImage.color = new Color(noteImage.color.r, noteImage.color.g, noteImage.color.b, originalAlpha);
        });
        
    }


}
