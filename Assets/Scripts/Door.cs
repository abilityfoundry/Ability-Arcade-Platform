using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Door : GameItems
{
    public Animator Anim;
    public AudioSource audioSource;
    public Transform fixedPointerPosition;
    public GameObject doorlight;
    private void Awake()
    {
        Anim = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
    }
    public override void SelectItem()
    {
        GameObject.Find("Transation Manager").GetComponent<SceneTransationManager>().GoToSceneName("Main Menu");
       // PotGameManager.potGameManager.ResetPotGame();
        DynamicInputManager.isGameMode = false;
      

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

      
        if (NextItem.GetComponent<Jelly>())
        {

            PotGameManager.potGameManager.InfoPanel.GetComponent<InfoPanelUpdate>().itemImage.rectTransform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        }
        else {
            Pointer.transform.position = NextItem.transform.position + new Vector3(0, 2.5f, -0.1f);
        }
        Anim.Play("DoorClose");
        doorlight.SetActive(false);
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
            if (GameManager.isTTSOn)
            {
                GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
            }
        }
        
        if (LastItem.GetComponent<Jelly>())
        {

            PotGameManager.potGameManager.InfoPanel.GetComponent<InfoPanelUpdate>().itemImage.rectTransform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        }
        else
        {
            Pointer.transform.position = LastItem.transform.position + new Vector3(0, 2.5f, -0.1f);
        }
        Anim.Play("DoorClose");
        doorlight.SetActive(false);

    }
}
