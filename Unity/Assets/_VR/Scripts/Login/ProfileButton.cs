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
    private Tween pulseTween;
    [SerializeField] private float pulseDurationMultiplier = 4f;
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
        ButtonParent.GetComponent<UIContainer>().GoInvisibleAndShowNext(childrenPanel.GetComponent<UIContainer>());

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
        if (!InputProfile.isTutorialMove)
        {
            Narration.SpeakCurrentButton();
        }
      
    }

    public void SelectProfile() {
#if !UNITY_WEBGL || UNITY_EDITOR
        if (accountSelector != null && accountSelector.IsChoosing)
        {
            // Choosing which Caretaker Player to add, not who plays.
            accountSelector.Choose(index);
            return;
        }
        AccountManager.instance.SwitchAccount(index, success =>
        {
            if (!success)
            {
                Debug.LogWarning("[DeviceAuth] Player selection failed. The headset remains on the selection screen.");
                return;
            }
            GameManager.isGuestMode = false;
            GameManager.currentClientName = txt.text;
            GameManager.currentClientSprite = img.sprite;
            UserProfileManager.instance.UpdateAllUIElements();
            ChangePanel();
        });
#else
        GameManager.isGuestMode = false;
        GameManager.currentClientName = txt.text;
        GameManager.currentClientSprite = img.sprite;
        UserProfileManager.instance.UpdateAllUIElements();
        ChangePanel();
#endif
    }

    public void ScaleUp()
    {
        if (InputProfile.CurrentSettingState == BindingCalibrator.SettingState.Finished)
        {
            if (pulseTween != null && pulseTween.IsActive())
            {
                pulseTween.Kill();
            }
            pulseTween = transform.DOScale(originalScale * scaleMultiplier, transitionDuration * pulseDurationMultiplier)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
            
        }
    }

    // Scale down the button to normal size
    public void ScaleDown()
    {
        if (InputProfile.CurrentSettingState == BindingCalibrator.SettingState.Finished)
        {
            if (pulseTween != null && pulseTween.IsActive())
            {
                pulseTween.Kill();
                pulseTween = null;
            }
            transform.DOScale(originalScale, transitionDuration); // Start scale down animation
            
        }
    }
}
