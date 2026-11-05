using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class AACNavigationButton : BaseButton
{
    public Color normalBgColor, highlightedBgColor, normalTextColor, highlightedTextColor;
    public AACPanelManager APM;
    public bool isLastPageButton;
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


    public void CheckSelectable() {
        if (APM.currentContainer.gameObject.GetComponent<PanelInfo>())
        {
            if (isLastPageButton)
            {
                if (APM.currentContainer.gameObject.GetComponent<PanelInfo>().lastPanel != null)
                {
                    isSelectable = true;
                }
                else
                {
                    isSelectable = false;
                    this.gameObject.SetActive(false);
//                    Debug.Log(gameObject.name + "Not selectable");
                }

            }
            else
            {
                if (APM.currentContainer.gameObject.GetComponent<PanelInfo>().nextPanel != null)
                {
                    isSelectable = true;
                }
                else
                {
                    isSelectable = false;
                    this.gameObject.SetActive(false);
                 //   Debug.Log(gameObject.name + "Not selectable");
                }

            }
        }
        else {
            isSelectable = false;
            this.gameObject.SetActive(false);
          //  Debug.Log(gameObject.name + "Not applicable");
        }

    }

    public void GoNextPanel() {
        DeHighlighted();
        UIContainer nextContainer = APM.currentContainer.gameObject.GetComponent<PanelInfo>().nextPanel.GetComponent<UIContainer>();
        APM.SwitchToPanel(nextContainer);
        GameManager.currentButton = GetFirstActiveChild(nextContainer.gameObject).gameObject;
        nextContainer.gameObject.GetComponent<SetupButtons>().SetUpButtons();
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
    }


    public void GoLastPanel()
    {
        DeHighlighted();
        UIContainer lastContainer= APM.currentContainer.gameObject.GetComponent<PanelInfo>().lastPanel.GetComponent<UIContainer>();
        APM.SwitchToPanel(lastContainer);
        GameManager.currentButton = GetFirstActiveChild(lastContainer.gameObject).gameObject;    
        lastContainer.gameObject.GetComponent<SetupButtons>().SetUpButtons();
       
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
    }

}
