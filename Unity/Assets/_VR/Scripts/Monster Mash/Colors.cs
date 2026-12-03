using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Colors : GameItems
{

    public string MonsterColor;
    public Sprite MonsterImage;
    public Animator Anim;
    private void Awake()
    {
        Anim = this.GetComponent<Animator>();
    }
    public override void GoNext()
    {
        PotGameManager.NavPressCount++;
        StepFocus(true);
    }

    public override void GoLast()
    {
        PotGameManager.NavPressCount++;
        StepFocus(false);
    }

    public override void SelectItem()
    {

        if (isSelectable)
        {
            Anim = this.GetComponent<Animator>();
            Anim.Play("ItemDroping");

            isSelectable = false;
        }

    }
    public void AfterDrop()
    {

         
        Anim.Play("New State");
        Anim.enabled = false;
        GetComponent<SpriteRenderer>().enabled = false;
        if (PotGameManager.isFirstInPot)
        {
            PotGameManager.isSecondInPot = true;
            PotGameManager.secondColor = MonsterColor;
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().ItemInPot();
            PotGameManager.Instance.MixElement2.GetComponent<Image>().sprite = MonsterImage;
            PotGameManager.Instance.MixedInPot();
            Pointer.SetActive(false);
            Narration.SpeakCurrentButton();

        }
        else
        {
            PotGameManager.isFirstInPot = true;
            PotGameManager.firstColor = MonsterColor;
            PotGameManager.Instance.MixElement1.GetComponent<Image>().sprite = MonsterImage;
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().ItemInPot();
            Narration.SpeakCurrentButton();
        }
        PotGameManager.Instance.pot.audioSource.Play();
    }

    public void ResetColor() {
        GetComponent<SpriteRenderer>().enabled = true;     
        Pointer.SetActive(true);
        isSelectable = true;
        Anim.enabled = true;
        GetComponent<GameItems>().enabled = true;
        Anim.Play("New State");
    }
}
