using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Potion : GameItems
{
    public Animator anim;
    public Sprite currentSprite;
    public Color currentColor;
    public AudioSource audioSource;
    private void Awake()
    {
        anim = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
    }

    public override void SelectItem()
    {
        this.GetComponent<MeshRenderer>().enabled = false;
        Pointer.SetActive(false);
        changeJelly();
    }
    void changeJelly() {

        GameManager.currentItem = PotGameManager.potGameManager.book.gameObject;
        GameManager.currentButton.GetComponent<InfoPanelUpdate>().PotionUsed();
        if (GameManager.isTTSOn)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
        PotGameManager.potGameManager.currentJelly.GetComponent<Animator>().Play(PotGameManager.potGameManager.jellyBufferMonster.name);
        PotGameManager.potGameManager.currentJelly.itemSprite = PotGameManager.potGameManager.jellyBufferSprite;
        PotGameManager.potGameManager.currentJelly.itemColor = PotGameManager.potGameManager.jellyBufferColor;
        PotGameManager.potGameManager.currentJelly.itemTag = "Your Monster";
        PotGameManager.potGameManager.currentJelly.PlayNoise();
    }

}
