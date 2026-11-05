using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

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
        
        Debug.Log("Focus mode enabled");
    }

    public void StopFocus() {
        GameObject.Find("PanelCover").GetComponent<Canvas>().sortingOrder = 0;
        Debug.Log("Occlusion panel set to 0");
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
            Debug.Log("Ready to send");
            return;
        }
        Debug.Log("Entered the corresponding side option; current button: " + GameManager.currentButton.name);
        SideOption.SetActive(true);
        FocusOnItem();
        GameManager.currentButton = GetFirstActiveChild(SideOption).gameObject;
       // Debug.Log("Entered the corresponding side option; current button: " + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();

        Narration.SpeakCurrentButton();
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

        // Instantiate the prefab
        currentSendPanel = Instantiate(SendPanelPrefab);

        // Parent the instantiated prefab to the target object
        currentSendPanel.transform.SetParent(parentObject.transform, false);
        currentSendPanel.GetComponent<SetParentButton>().SetParent(parentObject);
        // Reset the local transform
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
        Debug.Log("Entered the corresponding side option; current button: " + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();

        Narration.SpeakCurrentButton();
    }
}
