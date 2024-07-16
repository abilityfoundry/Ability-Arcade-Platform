using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AACPanelManager : MonoBehaviour
{
    public UIContainer currentContainer;
    public GameObject leftHighlightedButton,rightPanelbackButton;
    public GameObject nextPanelButton; // 引用Next Panel按钮
    public GameObject lastPanelButton; // 引用Last Panel按钮
    public List<GameObject> fatherPanelsList = new List<GameObject>(); 
    public bool isSubPanel = false;
    public void SwitchToPanel(UIContainer targetContainer)
    {

        Debug.Log("前往新面板" + targetContainer.gameObject.name);
       /* if (currentContainer == targetContainer)
        {
            return;
        }
       */
        currentContainer.gameObject.SetActive(false);
        targetContainer.gameObject.SetActive(true);
        //targetContainer.GoVisible();
       
      
        currentContainer = targetContainer;
        nextPanelButton.SetActive(true);
        lastPanelButton.SetActive(true);
        nextPanelButton.GetComponent<AACNavigationButton>().CheckSelectable();
        lastPanelButton.GetComponent<AACNavigationButton>().CheckSelectable();
        // GameManager.CurrentPanel = currentContainer;
        //  EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        //  GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        Debug.Log("更换新面板后的当前按钮"+GameManager.currentButton);

    }
    public void GoChildPanel(UIContainer targetContainer) {

        fatherPanelsList.Add(currentContainer.gameObject);
        Debug.Log("存放父亲panel" + currentContainer.gameObject);
        
        GameManager.currentButton = GetFirstActiveChild(targetContainer.gameObject).gameObject;
        SwitchToPanel(targetContainer);
        targetContainer.gameObject.GetComponent<SetupButtons>().SetUpButtons();
        Debug.Log("进入儿子Panel，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        isSubPanel = true;
     
                if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    public void GoFatherPanel()
    {
        SwitchToPanel(fatherPanelsList[fatherPanelsList.Count - 1].GetComponent<UIContainer>());
        
        Debug.Log("需要隐藏的界面为" + currentContainer.gameObject);
       
     
        Debug.Log("进入父亲panel" + fatherPanelsList[fatherPanelsList.Count - 1].gameObject);
        GameManager.currentButton = GetFirstActiveChild(fatherPanelsList[fatherPanelsList.Count - 1]).gameObject;
        fatherPanelsList[fatherPanelsList.Count - 1].gameObject.GetComponent<SetupButtons>().SetUpButtons();
      //  Debug.Log("进入父亲Panel，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        Debug.Log("删除列表中存放的父亲Panel" + fatherPanelsList[fatherPanelsList.Count - 1].gameObject);
        fatherPanelsList.RemoveAt(fatherPanelsList.Count - 1);
      

        if (fatherPanelsList.Count == 0)
        {
            Debug.Log("没有父亲panel了");
            isSubPanel = false;
        }
        else {

            Debug.Log("删除后的父亲Panel" + fatherPanelsList[fatherPanelsList.Count - 1].gameObject);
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
