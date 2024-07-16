using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

public class AACFunctionalButton : BaseButton
{

    public Color normalBgColor, highlightedBgColor, normalTextColor, highlightedTextColor;
    public GameObject TargetPanelBackground;
    public GameObject optionPanel,parentButton;
    public AACTextManager aacTextManager;


    private void Start()
    {
        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
    }
    public override void Highlighted()
    {
        bgImage.color = highlightedBgColor;
        txt.color = highlightedTextColor;
    }

    public override void DeHighlighted()
    {
        bgImage.color = normalBgColor;
        txt.color = normalTextColor;
    }
 
    
    public void GoBack()
    {
        if (TargetPanelBackground.GetComponent<AACPanelManager>().isSubPanel)
        {

            GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
            TargetPanelBackground.GetComponent<AACPanelManager>().GoFatherPanel();


        }
        else {

        
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = TargetPanelBackground.GetComponent<AACPanelManager>().leftHighlightedButton;
        Debug.Log("进入对应Panel，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        }

        aacTextManager.OnBackButtonPressed();
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    public void GoBackOption()
    {
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        optionPanel.SetActive(false);
        GameManager.currentButton = parentButton;
        parentButton.GetComponent<AACItemButton>().StopFocus();
        Debug.Log("进入对应Panel，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        aacTextManager.OnBackButtonPressed();
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    
}
