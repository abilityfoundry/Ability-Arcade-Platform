using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Herb : GameItems
{




    public string herbColor;
   
    public Animator Anim;
    private void Awake()
    {





        Anim = this.GetComponent<Animator>();
    }



    public override void GoNext()
    {
        if (!NextItem.GetComponent<GameItems>().isSelectable)
        {
            NextItem.GetComponent<GameItems>().GoNext();
            return;
        }
        GameManager.currentItem = NextItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }

        if (NextItem.GetComponent<GameItems>().isSelectable)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }


        Pointer.transform.position = NextItem.transform.position + new Vector3(0, 2.5f, -0.1f);
    }

    public override void GoLast()
    {

        if (!LastItem.GetComponent<GameItems>().isSelectable)
        {
            LastItem.GetComponent<GameItems>().GoLast();
            return;
        }
        GameManager.currentItem = LastItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }

        if (LastItem.GetComponent<GameItems>().isSelectable)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }

        Pointer.transform.position = NextItem.transform.position + new Vector3(0, 2.5f, -0.1f);

    }
    public override void SelectItem()
    {

        if (isSelectable)
        {

            Anim.Play("ItemDroping");

            isSelectable = false;
        }

    }
    public void AfterDrop()
    {

         
        Anim.Play("New State");
        Anim.enabled = false;
        GetComponent<MeshRenderer>().enabled = false;
        if (PotGameManager.isFirstInPot)
        {
            PotGameManager.isSecondInPot = true;
            PotGameManager.secondColor = herbColor;
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().ItemInPot();
            PotGameManager.potGameManager.MixedInPot();
            Pointer.SetActive(false);
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();

        }
        else
        {
            PotGameManager.isFirstInPot = true;
            PotGameManager.firstColor = herbColor;
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().ItemInPot();
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
        PotGameManager.potGameManager.pot.audioSource.Play();
    }

    public void ResetHerb() {
        GetComponent<MeshRenderer>().enabled = true;     
        Pointer.SetActive(true);
        isSelectable = true;
        Anim.enabled = true;
        Anim.Play("New State");
    }
}
