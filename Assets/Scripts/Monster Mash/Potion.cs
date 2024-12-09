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
        this.GetComponent<SpriteRenderer>().enabled = false;
        Pointer.SetActive(false);
        changeJelly();
    }
    void changeJelly() {

        GameManager.currentItem = PotGameManager.instance.book.gameObject;
        GameManager.currentButton.GetComponent<InfoPanelUpdate>().PotionUsed();
        if (GameManager.isTTSOn)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
        PotGameManager.instance.currentJelly.GetComponent<SpriteRenderer>().sprite= PotGameManager.instance.jellyBufferSprite;
        PotGameManager.instance.currentJelly.itemSprite = PotGameManager.instance.jellyBufferSprite;
        PotGameManager.instance.MixResult.GetComponent<Image>().sprite = PotGameManager.instance.jellyBufferSprite;

        PotGameManager.instance.currentJelly.itemColor = PotGameManager.instance.jellyBufferColor;
        PotGameManager.instance.MixResult.GetComponent<Image>().sprite = PotGameManager.instance.jellyBufferSprite;
        PotGameManager.instance.currentJelly.itemTag = "Your Monster";
        PotGameManager.instance.currentJelly.PlayNoise();
        PotGameManager.instance.CheckLevelFinished();

    }

}
