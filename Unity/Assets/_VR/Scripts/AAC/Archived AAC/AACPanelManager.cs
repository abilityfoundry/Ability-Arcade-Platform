using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AACPanelManager : MonoBehaviour
{
    public UIContainer currentContainer;
    public GameObject leftHighlightedButton,rightPanelbackButton;
    public GameObject nextPanelButton; // Reference to the Next Panel button
    public GameObject lastPanelButton; // Reference to the Last Panel button
    public List<GameObject> fatherPanelsList = new List<GameObject>(); 
    public bool isSubPanel = false;
    public void SwitchToPanel(UIContainer targetContainer)
    {

        Debug.Log("Opening new panel: " + targetContainer.gameObject.name);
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
        Debug.Log("Current button after switching panels: "+GameManager.currentButton);

    }
    public void GoChildPanel(UIContainer targetContainer) {

        fatherPanelsList.Add(currentContainer.gameObject);
        Debug.Log("Storing parent panel: " + currentContainer.gameObject);
        
        GameManager.currentButton = GetFirstActiveChild(targetContainer.gameObject).gameObject;
        SwitchToPanel(targetContainer);
        targetContainer.gameObject.GetComponent<SetupButtons>().SetUpButtons();
        Debug.Log("Entered child panel; current button: " + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        isSubPanel = true;
     
                Narration.SpeakCurrentButton();
    }

    public void GoFatherPanel()
    {
        SwitchToPanel(fatherPanelsList[fatherPanelsList.Count - 1].GetComponent<UIContainer>());
        
        Debug.Log("Panel to hide: " + currentContainer.gameObject);
       
     
        Debug.Log("Entering parent panel: " + fatherPanelsList[fatherPanelsList.Count - 1].gameObject);
        GameManager.currentButton = GetFirstActiveChild(fatherPanelsList[fatherPanelsList.Count - 1]).gameObject;
        fatherPanelsList[fatherPanelsList.Count - 1].gameObject.GetComponent<SetupButtons>().SetUpButtons();
      //  Debug.Log("Entered parent panel; current button: " + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        Debug.Log("Removing stored parent panel from the list: " + fatherPanelsList[fatherPanelsList.Count - 1].gameObject);
        fatherPanelsList.RemoveAt(fatherPanelsList.Count - 1);
      

        if (fatherPanelsList.Count == 0)
        {
            Debug.Log("No parent panels remain");
            isSubPanel = false;
        }
        else {

            Debug.Log("Parent panel after removal: " + fatherPanelsList[fatherPanelsList.Count - 1].gameObject);
        }
       
        Narration.SpeakCurrentButton();
    }

    public Transform GetFirstActiveChild(GameObject parent)
    {
        foreach (Transform child in parent.transform)
        {
            if (child.gameObject.activeSelf)
            {
                // Check whether the current child has a BaseButton component
                if (child.GetComponent<BaseButton>() != null)
                {
                    return child;
                }
                // Recursively check nested children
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
