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
    private void Awake()
    {
        // Find and assign HoldIndicator and progressCircle if they exist
        if (this.transform.Find("HoldIndicator"))
        {
            HoldIndicator = this.transform.Find("HoldIndicator").gameObject;
        }

        if (HoldIndicator)
        {
            progressCircle = HoldIndicator.GetComponent<Image>();
        }

        // Assign parent and initial positions
        if (ButtonParent == null)
        {
            ButtonParent = this.transform.parent.gameObject;
        }

        originalScale = transform.localScale;
        initialPosition = GetComponent<RectTransform>().anchoredPosition;
        if (hasHighlightedColor) {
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

    // Updates the button's color based on the contrast mode
    private void UpdateUIColor(bool isColorEnhenced)
    {
        if (isColorEnhenced)
        {
            // Apply high contrast colors
        }
        else
        {
            // Restore default colors
        }
    }

    // Handles contrast change event
    private void HandleContrastChange(bool isColorEnhenced)
    {
        UpdateUIColor(isColorEnhenced);
    }

    private void OnDestroy()
    {
        // Unsubscribe from event to prevent memory leaks
        GameManager.instance.OnContrastChanged -= HandleContrastChange;
    }

    // Change the active panel to the child panel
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
        if (GameManager.isTTSOn && !DynamicInputManager.isTutorialMove)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        if (DynamicInputManager.isTutorialMove)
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
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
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
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    // Scale up the button for highlight effect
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

    // Recenter the XR origin
    public void Recenter()
    {
        Debug.Log("Starting Recenter");
       xROrigin.MoveCameraToWorldLocation(GameManager.playerOriginTransform.position);
       xROrigin.MatchOriginUpCameraForward(GameManager.playerOriginTransform.up, GameManager.playerOriginTransform.forward);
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
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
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
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    // Quit from the music game and go to the main menu
    public void QuitFromMusicGame()
    {
        DynamicInputManager.currentGameInputMode = DynamicInputManager.GameInputMode.None;
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
    }
     public void ReloadScene()
    {
        SceneTransationManager.Instance.LoadSceneByName(SceneManager.GetActiveScene().name);
    }

    // Toggle narrator on/off
    public void NarratorButton()
    {
        GameManager.SwitchNarrator();
        if (GameManager.isTTSOn)
        {
            txt.text = "Narrator:" + "\n" + "ON";
        }
        else
        {
            txt.text = "Narrator:" + "\n" + "OFF";
        }
    }

    // Toggle desaturation mode on/off
    public void DesaturateButton()
    {
        GameManager.DesaturateSwitch();
        if (GameManager.instance.IsDesaturated)
        {
            txt.text = "Focus Mode:" + "\n" + "ON";
        }
        else
        {
            txt.text = "Focus Mode:" + "\n" + "OFF";
        }
    }

    // Toggle high contrast mode on/off
    public void HighContrastButton()
    {
        GameManager.HighContrastSwitch();
        if (GameManager.instance.isColorEnhencedMode)
        {
            txt.text = "High Contrast:" + "\n" + "ON";
        }
        else
        {
            txt.text = "High Contrast:" + "\n" + "OFF";
        }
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
        if (!DynamicInputManager.isTutorialMove)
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
