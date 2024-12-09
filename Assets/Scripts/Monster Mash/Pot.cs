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

        PotGameManager.instance.currentPotion.GetComponent<SpriteRenderer>().enabled = true;
        PotGameManager.instance.currentPotion.Pointer.SetActive(true);
        GameManager.currentItem = PotGameManager.instance.currentPotion.gameObject;
        Pointer.SetActive(false);
        GameManager.currentButton.GetComponent<InfoPanelUpdate>().PotionReady();
        PotGameManager.instance.currentPotion.audioSource.Play();
        if (GameManager.isTTSOn)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
      
    }
}
