using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class AACSideBarButton : BaseButton
{
    public GameObject TargetPanelBackground;
    public GameObject TargetPanel;
    public override void Highlighted()
    {
        BonusElement.SetActive(true);
       
        UpdatePanel();
        Debug.Log(gameObject.name + "的下划线状态：" + BonusElement.activeSelf);
    }

    public override void DeHighlighted()
    {
        BonusElement.SetActive(false);
    }

    public void UpdatePanel() {
        Debug.Log("更新内容");
        TargetPanelBackground.GetComponent<AACPanelManager>().SwitchToPanel(TargetPanel.GetComponent<UIContainer>());
    }

    public void GoPanel() {

        
       
        GameManager.currentButton = GetFirstActiveChild(TargetPanel).gameObject;
        Debug.Log("进入对应Panel，当前按钮为"+GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
       
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }
}
