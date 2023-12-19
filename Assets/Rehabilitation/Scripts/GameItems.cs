using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using DG.Tweening;
using Unity.XR.CoreUtils;

public class GameItems : MonoBehaviour
{
   
  
    public GameObject LastItem;
    public GameObject Pointer;
    public GameObject NextItem;
    public string itemTag;
    public Sprite itemSprite;
    public Color itemColor;
    public Animator Anim;
    public Image progressCircle;

    private Vector3 originalScale; // 原始大小
    public bool isCharging = false;
    public bool isInPot = false;
    private Vector2 initialPosition;
    private void Awake()
    {

     

        
        
        Anim = this.GetComponent<Animator>();
    }

    

    public void GoNext() {
        if (NextItem.GetComponent<GameItems>().isInPot)
        {
            NextItem.GetComponent<GameItems>().GoNext();
            return;
        }
        GameManager.currentItem = NextItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }

        if (!NextItem.GetComponent<GameItems>().isInPot)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
        
        
        Pointer.transform.position = NextItem.transform.position+ new Vector3(0, 2.5f, 0);
    }

    public void GoLast()
    {

        if (LastItem.GetComponent<GameItems>().isInPot)
        {
            LastItem.GetComponent<GameItems>().GoLast();
            return;
        }
        GameManager.currentItem = LastItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }

        if (!LastItem.GetComponent<GameItems>().isInPot)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
       
        Pointer.transform.position = LastItem.transform.position + new Vector3(0, 2.5f, 0);

    }
    public void SelectItem()
    {

        if (!isInPot)
        {
            
            Anim.Play("ItemDroping");
            
            isInPot = true;
        }
       
    }
    public void AfterDrop() {
       // Anim.Play("New State");
        Anim.enabled = false;
        GetComponent<MeshRenderer>().enabled = false;
        if (PotGameManager.isFirstInPot)
        {
            PotGameManager.isSecondInPot = true;
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().ItemInPot();
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();

        }
        else {
            PotGameManager.isFirstInPot = true;
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().ItemInPot();
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
    }

    
}
