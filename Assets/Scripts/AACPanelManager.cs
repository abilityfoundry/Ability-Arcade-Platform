using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AACPanelManager : MonoBehaviour
{
    public UIContainer currentContainer;
    public GameObject leftHighlightedButton,rightPanelbackButton;
    public List<GameObject> fatherPanelsList = new List<GameObject>(); 
    public bool isSubPanel = false;
    public void SwitchToPanel(UIContainer targetContainer)
    {
        if (currentContainer == targetContainer)
        {
            return;
        }

        currentContainer.gameObject.SetActive(false);
        targetContainer.gameObject.SetActive(true);
        //targetContainer.GoVisible();
       
      
        currentContainer = targetContainer;
       // GameManager.CurrentPanel = currentContainer;
      //  EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
      //  GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
      
        
    }
    public void GoChildPanel(UIContainer targetContainer) {

        fatherPanelsList.Add(currentContainer.gameObject);
        currentContainer.gameObject.SetActive(false);
        targetContainer.gameObject.SetActive(true);
        GameManager.currentButton = GetFirstActiveChild(targetContainer.gameObject).gameObject;
        targetContainer.gameObject.GetComponent<SetupButtons>().SetUpButtons();
        Debug.Log("进入对应Panel，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        isSubPanel = true;
     
                if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    public void GoFatherPanel()
    {
        currentContainer.gameObject.SetActive(false);
        fatherPanelsList[fatherPanelsList.Count-1].gameObject.SetActive(true);
        GameManager.currentButton = GetFirstActiveChild(fatherPanelsList[fatherPanelsList.Count - 1]).gameObject;
        fatherPanelsList[fatherPanelsList.Count - 1].gameObject.GetComponent<SetupButtons>().SetUpButtons();
        Debug.Log("进入对应Panel，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        fatherPanelsList.RemoveAt(fatherPanelsList.Count - 1);
        if (fatherPanelsList.Count==0)
        {
            isSubPanel = false;
        }
       
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    public Transform GetFirstActiveChild(GameObject parent)
    {
        foreach (Transform child in parent.transform)
        {
            if (child.gameObject.activeSelf)
            {
                // 检查当前子物体是否拥有BaseButton组件
                if (child.GetComponent<BaseButton>() != null)
                {
                    return child;
                }
                // 递归检查子物体的子物体
                Transform result = GetFirstActiveChild(child.gameObject);
                if (result != null)
                {
                    return result;
                }
            }
        }
        return null;
    }
}
