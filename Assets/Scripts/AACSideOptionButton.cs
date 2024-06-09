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
       // parentButton.GetComponent<AACItemButton>().SpawnPrefabAsChild(this.gameObject);
    }

    public void Cancel()
    {
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = parentButton;
        
        Debug.Log("进入对应Panel，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        Destroy(thisPanel);
     
    }
}
