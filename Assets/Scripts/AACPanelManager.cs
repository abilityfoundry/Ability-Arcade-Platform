using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class AACPanelManager : MonoBehaviour
{
    public UIContainer currentContainer;
    public GameObject leftHighlightedButton;
    public void SwitchToPanel(UIContainer targetContainer)
    {
        if (currentContainer == targetContainer)
        {
            return;
        }
        currentContainer.GoInvisible();
        targetContainer.gameObject.SetActive(true);
        targetContainer.GoVisible();
       
      
        currentContainer = targetContainer;
       // GameManager.CurrentPanel = currentContainer;
      //  EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
      //  GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
      
        
    }
}
