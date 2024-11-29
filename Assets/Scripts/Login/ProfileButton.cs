using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ProfileButton : BaseButton
{
   
    public int index;
    public string clientId;
    public AccountSelector accountSelector;
    public override void Highlighted()
    {
        ScaleUp();
    }

    public override void DeHighlighted()
    {
        ScaleDown();
    }

    public override void GoLast()
    {
        base.GoLast();
       // accountSelector.CheckAndSlide(LastButton);
    }

    public override void GoNext()
    {
        base.GoNext();
       // accountSelector.CheckAndSlide(NextButton);
    }
    public void ChangePanel()
    {
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        childrenPanel.SetActive(true);
        childrenPanel.GetComponent<UIContainer>().GoVisible();
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = GetFirstActiveChild(childrenPanel).gameObject;
        if (GameManager.currentButton.GetComponent<UIContainer>())
        {
            GameManager.CurrentPanel = GameManager.currentButton.GetComponent<UIContainer>();
            GameManager.currentButton = GetFirstActiveChild(GameManager.currentButton).gameObject;
        }
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        GameObject.Find("Background Panel").GetComponent<TutorialManager>().NextStep();
        if (GameManager.isTTSOn && !DynamicInputManager.isTutorialMove)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
      
    }

    public void SelectProfile() {
        AccountManager.instance.SwitchAccount(index);
        ChangePanel();
    }

    public void ScaleUp()
    {
        if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
        {
            transform.DOScale(originalScale * scaleMultiplier, transitionDuration); // Start scale up animation
          
        }
    }

    // Scale down the button to normal size
    public void ScaleDown()
    {
        if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
        {
            transform.DOScale(originalScale, transitionDuration); // Start scale down animation
           
        }
    }
}
