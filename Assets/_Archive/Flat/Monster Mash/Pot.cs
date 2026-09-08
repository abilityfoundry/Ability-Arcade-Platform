using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Pot : GameItems
{
    public Animator Anim;
    public AudioSource audioSource;
    private void Awake()
    {
        Anim = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
    }
    public override void SelectItem()
    {
        Anim.Play("New State");
        CreatePotion();
       
    }
    public void CreatePotion()
    {

        PotGameManager.Instance.currentPotion.GetComponent<SpriteRenderer>().enabled = true;
        PotGameManager.Instance.currentPotion.Pointer.SetActive(true);
        GameManager.currentItem = PotGameManager.Instance.currentPotion.gameObject;
        Pointer.SetActive(false);
        GameManager.currentButton.GetComponent<InfoPanelUpdate>().PotionReady();
        PotGameManager.Instance.currentPotion.audioSource.Play();
        Narration.SpeakCurrentButton();
      
    }
}
