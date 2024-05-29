using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

public class AACItemButton : BaseButton
{
    
    public Color normalBgColor,highlightedBgColor,normalTextColor, highlightedTextColor;
    public GameObject SideOption;

    
    public override void Highlighted() {
        bgImage.color = highlightedBgColor;
        txt.color = highlightedTextColor;

    }

    public override void DeHighlighted() {
        bgImage.color = normalBgColor;
        txt.color = normalTextColor;
    }
    public void FocusOnItem() {
        GameObject.Find("PanelCover").GetComponent<Canvas>().sortingOrder = 2;
        this.GetComponent<Canvas>().sortingOrder = 3;
        SideOption.GetComponent<Canvas>().sortingOrder = 3;
        Debug.Log("Foucus模式打开");
    }

    public void StopFocus() {
        GameObject.Find("PanelCover").GetComponent<Canvas>().sortingOrder = 0;
        this.GetComponent<Canvas>().sortingOrder = 1;
        SideOption.GetComponent<Canvas>().sortingOrder = 1;
    }
    public void GoSideOption() {

        SideOption.SetActive(true);
        FocusOnItem();
        GameManager.currentButton = GetFirstActiveChild(SideOption).gameObject;
        Debug.Log("进入对应SideOption，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();

        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }
}
