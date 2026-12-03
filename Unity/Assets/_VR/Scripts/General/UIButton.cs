using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using DG.Tweening;
using Unity.XR.CoreUtils;
using UnityEngine.SceneManagement;

public class UIButton : BaseButton
{
    public GameObject GameIcon;
    public XROrigin xROrigin;
    public Color OptionalHighlightColor,defaultColor;
  
    public bool hasHighlightedColor = false;
    protected override void Awake()
    {
        base.Awake();

        if (hasHighlightedColor && img != null)
        {
            defaultColor = img.color;
        }
    }

    public override void Highlighted()
    {
        ScaleUp();
        if (hasHighlightedColor) {
            img.color = OptionalHighlightColor;
        }
    }

    public override void DeHighlighted()
    {
        ScaleDown();
        if (hasHighlightedColor)
        {
            img.color = defaultColor;
        }
        
       
    }

    private void OnEnable()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnContrastChanged += HandleContrastChange;
            HandleContrastChange(GameManager.instance.isColorEnhencedMode);
        }
    }

    private void OnDisable()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnContrastChanged -= HandleContrastChange;
        }
    }

    // TODO: high contrast has no visual treatment yet. The event is wired and the
    // current mode arrives here, but the palette still needs to be designed.
    private void HandleContrastChange(bool isColorEnhenced)
    {
    }

    // Change the active panel to the child panel
    public void ChangePanel()
    {
        ButtonParent.GetComponent<UIContainer>().GoInvisibleAndShowNext(childrenPanel.GetComponent<UIContainer>());
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        Transform first = GetFirstActiveChild(childrenPanel);
        if (first != null)
        {
            GameManager.currentButton = first.gameObject;
            if (GameManager.currentButton.GetComponent<UIContainer>())
            {
                GameManager.CurrentPanel = GameManager.currentButton.GetComponent<UIContainer>();
                Transform nested = GetFirstActiveChild(GameManager.currentButton);
                if (nested != null)
                {
                    GameManager.currentButton = nested.gameObject;
                }
            }
            EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
            GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        }
        GameObject.Find("Background Panel").GetComponent<TutorialManager>().NextStep();
        if (!InputProfile.isTutorialMove)
        {
            Narration.SpeakCurrentButton();
        }
        if (InputProfile.isTutorialMove)
        {
            GameObject.Find("TutorialPanelMove").GetComponent<ReadTutorial>().startReading();
        }
    }

    // Browse child elements in the panel
    public void BrowseChildren()
    {
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        ButtonParent.GetComponent<UIContainer>().GoUp();
        childrenPanel.SetActive(true);
        childrenPanel.GetComponent<UIContainer>().SetPositionDown(ButtonParent.GetComponent<UIContainer>().GetRectTransform());
        childrenPanel.GetComponent<UIContainer>().GoVisible();
        childrenPanel.GetComponent<UIContainer>().GoUp();
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = GetFirstActiveChild(childrenPanel).gameObject;
        GameManager.CurrentPanel = GameManager.currentButton.GetComponent<BaseButton>().ButtonParent.GetComponent<UIContainer>();
        if (GameManager.currentButton.GetComponent<UIContainer>())
        {
            GameManager.CurrentPanel = GameManager.currentButton.GetComponent<UIContainer>();
            GameManager.currentButton = GetFirstActiveChild(GameManager.currentButton).gameObject;
        }
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        Narration.SpeakCurrentButton();
    }

    // Return to the parent panel
    public void ReturnBack()
    {
        ButtonParent.GetComponent<UIContainer>().GoDown();
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        fatherPanel.SetActive(true);
        fatherPanel.GetComponent<UIContainer>().GoDown();
        fatherPanel.GetComponent<UIContainer>().GoVisible();
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = fatherPanel.transform.GetChild(0).gameObject;
        GameManager.CurrentPanel = GameManager.currentButton.GetComponent<BaseButton>().ButtonParent.GetComponent<UIContainer>();
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        Narration.SpeakCurrentButton();
    }

    // Scale up the button for highlight effect
    public void ScaleUp()
    {
        if (InputProfile.CurrentSettingState == BindingCalibrator.SettingState.Finished)
        {
            transform.DOScale(originalScale * scaleMultiplier, transitionDuration); // Start scale up animation
           
        }
    }

    // Scale down the button to normal size
    public void ScaleDown()
    {
        if (InputProfile.CurrentSettingState == BindingCalibrator.SettingState.Finished)
        {
            transform.DOScale(originalScale, transitionDuration); // Start scale down animation
           
        }
    }

    // Recenter the XR origin
    public void Recenter()
    {
        RecenterOrigin(xROrigin);
    }

    /// <summary>Puts the player back at the scene's player origin, facing its way.</summary>
    public static void RecenterOrigin(XROrigin origin)
    {
        if (origin == null || GameManager.playerOriginTransform == null)
        {
            return;
        }
        Debug.Log("Starting Recenter");
        origin.MoveCameraToWorldLocation(GameManager.playerOriginTransform.position);
        origin.MatchOriginUpCameraForward(GameManager.playerOriginTransform.up, GameManager.playerOriginTransform.forward);
    }

    // Browse AAC children
    public void ACCBrowseChildren()
    {
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        childrenPanel.SetActive(true);
        childrenPanel.GetComponent<UIContainer>().GoVisible();
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = childrenPanel.transform.GetChild(0).gameObject;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        Narration.SpeakCurrentButton();
    }

    // Return back in AAC browsing
    public void ACCReturnBack()
    {
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        fatherPanel.SetActive(true);
        fatherPanel.GetComponent<UIContainer>().GoVisible();
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = fatherPanel.transform.GetChild(0).gameObject;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        Narration.SpeakCurrentButton();
    }

    // Quit from the music game and go to the main menu
    public void QuitFromMusicGame()
    {
        InputProfile.currentGameInputMode = InputProfile.GameInputMode.None;
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
    }
     public void ReloadScene()
    {
        SceneTransationManager.Instance.LoadSceneByName(SceneManager.GetActiveScene().name);
    }

    public void CycleLocale()
    {
        XogoLocale.Cycle();
        ApplyLanguageLabel();
    }

    public void ApplyLanguageLabel()
    {
        string spoken = XogoLocale.LanguageRowLabel();
        tag = spoken;
        if (txt != null)
        {
            txt.text = XogoCopy.Get(XogoCopy.Key.LanguageTitle) + "\n" +
                       XogoLocale.CurrentDisplayName();
            XogoTextFit.Apply(txt);
        }
    }

    // Toggle narrator on/off
    public void NarratorButton()
    {
        GameManager.SwitchNarrator();
        ApplyToggleLabel(
            GameManager.isTTSOn ? XogoCopy.Key.NarratorOn : XogoCopy.Key.NarratorOff);
    }

    // Toggle desaturation mode on/off
    public void DesaturateButton()
    {
        GameManager.DesaturateSwitch();
        ApplyToggleLabel(
            GameManager.instance.IsDesaturated ? XogoCopy.Key.FocusOn : XogoCopy.Key.FocusOff);
    }

    // Toggle high contrast mode on/off
    public void HighContrastButton()
    {
        GameManager.HighContrastSwitch();
        ApplyToggleLabel(
            GameManager.instance.isColorEnhencedMode ? XogoCopy.Key.ContrastOn : XogoCopy.Key.ContrastOff);
    }

    /// <summary>Headset setting. The ray only moves the highlight; this button is still confirmed with the bound switch.</summary>
    public void RaySelectionButton()
    {
        RaySelection.Toggle();
    }

    public void ShowRaySelectionLabel()
    {
        ApplyToggleLabel(RaySelection.Enabled ? XogoCopy.Key.RayOn : XogoCopy.Key.RayOff);
    }

    private void ApplyToggleLabel(string key)
    {
        string label = XogoCopy.Get(key);
        if (txt != null)
        {
            txt.text = label;
        }
        tag = label;
    }

    public void NarratorOn()
    {
        GameManager.SwitchNarrator(true);
    }

    public void NarratorOff()
    {
        GameManager.SwitchNarrator(false);
    }

    // Navigate to the next panel
    public void NextPanelButton()
{
    
    UIContainer cur  = GameManager.CurrentPanel;
    UIContainer next = cur.nextContainer;
    if (next == null) return;           
    cur.GoInvisibleAndShowNext(next);
    GameManager.CurrentPanel = next;
    LastButton = next.transform.GetChild(next.transform.childCount - 1).gameObject;
    NextButton.GetComponent<BaseButton>().NextButton =
        next.transform.GetChild(0).gameObject; 
    GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
}


    // Placeholder for contrast switch
    public void ContrastSwitch()
    {
        Debug.Log("Switching contrast");
    }

    // Check if tutorial move is finished and change panel if so
    public void CheckTutorialMoveFinished()
    {
        if (!InputProfile.isTutorialMove)
        {
            ChangePanel();
        }
    }


    public void ChangeScene(string scene) {

        SceneTransationManager.Instance.LoadSceneByName(scene);
    }

    public void ARVRSwitch(){

        SceneTransationManager.Instance.GoARSwitchFade();

    }

    public void RaiseView(){

        SceneTransationManager.Instance.GoRaiseView();
    }
    public void LowerView(){

        SceneTransationManager.Instance.GoLowerView();
    }
    public void ZoomIn(){

        SceneTransationManager.Instance.GoZoomIn();
    }
    public void ZoomOut(){

        SceneTransationManager.Instance.GoZoomOut();
    }
    public void QuitGame() {

        if (Application.platform == RuntimePlatform.Android)
        {
           
            AndroidJavaObject activity = null;
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            }

           
            activity.Call<bool>("moveTaskToBack", true);
        }
        else
        {
          
            Application.Quit();
        }
    }
}
