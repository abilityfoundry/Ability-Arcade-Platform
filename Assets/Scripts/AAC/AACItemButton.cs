using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEditor.Rendering;

public class AACItemButton : BaseButton
{
    
    public Color normalBgColor,highlightedBgColor,normalTextColor, highlightedTextColor;
    public GameObject SideOption,SendPanelPrefab,currentSendPanel;
    public TextMeshProUGUI Unicode,OptionName;
    public AACPanelManager apm;
    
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
        if (SideOption != null)
        {
            SideOption.GetComponent<Canvas>().sortingOrder = 3;
        }
        
        Debug.Log("Foucus模式打开");
    }

    public void StopFocus() {
        GameObject.Find("PanelCover").GetComponent<Canvas>().sortingOrder = 0;
        Debug.Log("遮挡面板已设置为0");
        this.GetComponent<Canvas>().sortingOrder = 1;
        if (SideOption != null)
        {
            SideOption.GetComponent<Canvas>().sortingOrder = 1;
        }
       
    }
    public void GoSideOption() {

        if (SideOption.transform.Find("SidePanel").transform.childCount==0)
        {
            SpawnPrefabAsChild(this.gameObject);
            Debug.Log("准备发送了");
            return;
        }
        Debug.Log("进入对应SideOption，当前按钮为" + GameManager.currentButton.name);
        SideOption.SetActive(true);
        FocusOnItem();
        GameManager.currentButton = GetFirstActiveChild(SideOption).gameObject;
       // Debug.Log("进入对应SideOption，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();

        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    public void GoChildPanel() {
        DeHighlighted();
        apm.GoChildPanel(childrenPanel.GetComponent<UIContainer>());
        
    }
    public void SpawnPrefabAsChild(GameObject parentObject)
    {
        if (SendPanelPrefab == null)
        {
            Debug.LogError("Prefab is not assigned.");
            return;
        }

        if (parentObject == null)
        {
            Debug.LogError("Parent object is not assigned.");
            return;
        }

        // 实例化Prefab
        currentSendPanel = Instantiate(SendPanelPrefab);

        // 将实例化的Prefab设置为目标物体的子物体
        currentSendPanel.transform.SetParent(parentObject.transform, false);
        currentSendPanel.GetComponent<SetParentButton>().SetParent(parentObject);
        // 重置局部变换
        RectTransform rectTransform = currentSendPanel.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = currentSendPanel.GetComponent<RectTransform>().anchoredPosition;
            rectTransform.sizeDelta = currentSendPanel.GetComponent<RectTransform>().sizeDelta;
            rectTransform.anchorMin = currentSendPanel.GetComponent<RectTransform>().anchorMin;
            rectTransform.anchorMax = currentSendPanel.GetComponent<RectTransform>().anchorMax;
            rectTransform.pivot = currentSendPanel.GetComponent<RectTransform>().pivot;
            rectTransform.localScale = currentSendPanel.GetComponent<RectTransform>().localScale;
        }
        FocusOnItem();

        GameManager.currentButton = GetFirstActiveChild(currentSendPanel).gameObject;
        Debug.Log("进入对应SideOption，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();

        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }
}
