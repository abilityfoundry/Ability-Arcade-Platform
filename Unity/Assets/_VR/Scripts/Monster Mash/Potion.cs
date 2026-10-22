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

        GameManager.currentItem = PotGameManager.Instance.book.gameObject;
       
        Narration.SpeakCurrentButton();
        PotGameManager.Instance.currentJelly.GetComponent<SpriteRenderer>().sprite= PotGameManager.Instance.jellyBufferSprite;
        PotGameManager.Instance.currentJelly.itemSprite = PotGameManager.Instance.jellyBufferSprite;
        PotGameManager.Instance.MixResult.GetComponent<Image>().sprite = PotGameManager.Instance.jellyBufferSprite;

        PotGameManager.Instance.currentJelly.itemColor = PotGameManager.Instance.jellyBufferColor;
        PotGameManager.Instance.MixResult.GetComponent<Image>().sprite = PotGameManager.Instance.jellyBufferSprite;
        PotGameManager.Instance.currentJelly.itemTag = XogoCopy.Get(XogoCopy.Key.MashYourMonster);
        PotGameManager.Instance.currentJelly.PlayNoise();
        PotGameManager.Instance.CheckLevelFinished();

    }

}
