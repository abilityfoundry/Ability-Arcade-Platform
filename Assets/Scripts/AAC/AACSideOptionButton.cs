using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class AACSideOptionButton : BaseButton
{

  
    public Color normalBgColor, highlightedBgColor,normalTextColor, highlightedTextColor;
    public GameObject parentButton,thisPanel;
    public AACTextManager aacTextManager;


    private void Start()
    {
        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
    }

    public override void Highlighted()
    {
        SetBgColor(highlightedBgColor);
        txt.color = highlightedTextColor;
    }

    public override void DeHighlighted()
    {
        SetBgColor(normalBgColor);
        txt.color = normalTextColor;
    }

    private void SetBgColor(Color color)
    {
        if (bgImage != null)
        {
            bgImage.color = color;
        }
        else
        {
            Debug.LogWarning("bgImage is not set or not an Image component.");
        }
    }
    public void GoSend() {
        parentButton.GetComponent<AACItemButton>().SpawnPrefabAsChild(this.gameObject);
    }
 

    public void Send()
    {

         TCPServer.Instance.SendTodoListTask(aacTextManager.AACText.text);
        FirestoreService.Instance.AddTaskForClient(FirestoreService.Instance.GetClientId(),aacTextManager.category, aacTextManager.detail, aacTextManager.notes);
        aacTextManager.ResetDetail();
        aacTextManager.OnBackButtonPressed();
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = parentButton;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();

        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        Destroy(thisPanel);
    }

    public void Cancel()
    {
        aacTextManager.OnBackButtonPressed();
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = parentButton;
        parentButton.GetComponent<AACSideOptionButton>().parentButton.GetComponent<AACItemButton>().StopFocus();
        Debug.Log("进入对应Panel，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        Destroy(thisPanel);
     
    }
}
