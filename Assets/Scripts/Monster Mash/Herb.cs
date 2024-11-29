using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Herb : GameItems
{




    public string herbColor;
    public Sprite herbImage;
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
            if (GameManager.isTTSOn)
            {
                GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
            }
           
        }

        if (NextItem.GetComponent<Door>())
        {

            Pointer.transform.position = NextItem.GetComponent<Door>().fixedPointerPosition.position + new Vector3(0, 2.5f, -0.1f);
            NextItem.GetComponent<Door>().Anim.Play("DoorHalfOpen");
            NextItem.GetComponent<Door>().doorlight.SetActive(true);
        }
        if (NextItem.GetComponent<Jelly>())
        {

            PotGameManager.instance.InfoPanel.GetComponent<InfoPanelUpdate>().itemImage.rectTransform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        }
        else
        {
            Pointer.transform.position = NextItem.transform.position + new Vector3(0, 2.5f, -0.1f);
        }

    }

    public override void GoLast()
    {

        if (!LastItem.GetComponent<GameItems>().isSelectable)
        {
            LastItem.GetComponent<GameItems>().GoLast();
            Debug.Log("跳过");
            return;
        }
        GameManager.currentItem = LastItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }

        if (LastItem.GetComponent<GameItems>().isSelectable)
        {
            if (GameManager.isTTSOn)
            {
                GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
            }
        }
        if (LastItem != null)
        {
            Door doorComponent = LastItem.GetComponent<Door>();

            // 检查是否找到了 Door 组件，以及 fixedPointerPosition 是否非null
            if (doorComponent != null && doorComponent.fixedPointerPosition != null)
            {
                // 你的逻辑代码
                Pointer.transform.position = doorComponent.fixedPointerPosition.position + new Vector3(0, 2.5f, -0.1f);
                doorComponent.Anim.Play("DoorHalfOpen");
                doorComponent.doorlight.SetActive(true);
            }
        }
        if (LastItem.GetComponent<Jelly>())
        {

            PotGameManager.instance.InfoPanel.GetComponent<InfoPanelUpdate>().itemImage.rectTransform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        }
        else
        {
            Pointer.transform.position = LastItem.transform.position + new Vector3(0, 2.5f, -0.1f);
        }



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
            PotGameManager.instance.MixElement2.GetComponent<Image>().sprite = herbImage;
            PotGameManager.instance.MixedInPot();
            Pointer.SetActive(false);
            if (GameManager.isTTSOn)
            {
                GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
            }

        }
        else
        {
            PotGameManager.isFirstInPot = true;
            PotGameManager.firstColor = herbColor;
            PotGameManager.instance.MixElement1.GetComponent<Image>().sprite = herbImage;
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().ItemInPot();
            if (GameManager.isTTSOn)
            {
                GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
            }
        }
        PotGameManager.instance.pot.audioSource.Play();
    }

    public void ResetHerb() {
        GetComponent<MeshRenderer>().enabled = true;     
        Pointer.SetActive(true);
        isSelectable = true;
        Anim.enabled = true;
        Anim.Play("New State");
    }
}
