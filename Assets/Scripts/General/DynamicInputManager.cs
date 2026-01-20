using System;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;
using InputIcons;
using static System.Net.Mime.MediaTypeNames;
using Unity.XR.CoreUtils;
using DG.Tweening.Core.Easing;
using UnityEngine.XR;

public class DynamicInputManager : MonoBehaviour
{
    public static DynamicInputManager instance;
    public VoiceInputManager voice;
    public bool isAnimating = false;

    private float ActualHoldTime = 0;
    private float ActualInterval = 0;
    public PlayerControls controls;

    private string rawPrimaryButtonPath = "";
    private string rawSecondaryButtonPath = "";
    private string primaryButtonPath = "";
    private string secondaryButtonPath = "";

    public static string primaryDevice = "";
    public static string secondaryDevice = "";
    public static bool CanPerformHoldAction = true;
    public static float HoldTime;
    public static float tapDuration;
   

    public static float timePressed = 0;
    public static float timeReleased;
    private bool primaryActionBound = false;
    private bool secondaryActionBound = false;
    public static bool isTutorialMove, moveNextFinished, moveLastFinished;
    public XROrigin xROrigin;

    [SerializeField]
    public InputMode currentInputMode = InputMode.Uninitialized;
    [SerializeField]
    public SettingState currentSettingState = SettingState.None;
    public static GameInputMode currentGameInputMode = GameInputMode.None;

    public Animator FrogAnimator;

    private float buttonDownTimestamp;
    private float firstButtonUpTimestamp;
    private float secondButtonDownTimestamp;
    private bool firstTapRegistered = false;
    private bool isSecondHoldAttemp = false;
    private bool oneButtonConfirm = false;

    bool isPrimaryPressed = false;
    bool isSecondaryPressed = false;

    bool isOneClick = false;
    bool isDoubleClick = false;
    bool isSecondaryOneClick = false;

    public enum SettingState
    {
        None,
        SettingHoldingTime,
        SettingTapDuration,
        SecondButtonOrHold,
        SecondButtonOrDoubleClick,
        Finished
    }

    public enum InputMode
    {
        Uninitialized,
        SingleButtonHolding,
        SingleButtonLite,
        DualButtonHolding,
        DualButtonLite
    }
    public enum GameInputMode
    {
        None,
        Regular,
        OneTap,
        MultiReact,
        Other
    }
    public DynamicButtonIcon ConfirmOneButtonText, tutorialText1, tutorialText2, tutorialText3;
    private IDisposable onAnyButtonPressSubscription;

    // Added: store button icon info
    [System.Serializable]
    public class ButtonIconInfo
    {
        public string buttonName;
        public string deviceType;
        public string spriteTag;
        
        public ButtonIconInfo(string name, string device)
        {
            buttonName = name;
            deviceType = device;
            spriteTag = GenerateSpriteTag(name, device);
        }
        
        private string GenerateSpriteTag(string buttonName, string deviceType)
        {
            switch (deviceType.ToLower())
            {
                case "mouse":
                case "keyboard":
                    return $"<sprite=\"Keyboard and Mouse_Grey\" name=\"{buttonName}\">";
                case "xbox":
                    return $"<sprite=\"XBOX\" name=\"{buttonName}\">";
                case "ps5":
                    return $"<sprite=\"PS5\" name=\"{buttonName}\">";
                case "ps4":
                    return $"<sprite=\"PS4\" name=\"{buttonName}\">";
                case "quest":
                    return $"<sprite=\"QUEST\" name=\"{buttonName}\">";
                case "switch":
                    return $"<sprite=\"Nintendo Switch\" name=\"{buttonName}\">";
                default:
                    return $"<sprite=\"Default\" name=\"{buttonName}\">";
            }
        }
    }
    
    public static ButtonIconInfo primaryButtonIcon;
    public static ButtonIconInfo secondaryButtonIcon;

    #region Unity Lifecycle
    public void ApplyCalibrationRefs(
        XROrigin xr,
        Animator frog,
        DynamicButtonIcon confirm,
        DynamicButtonIcon t1,
        DynamicButtonIcon t2,
        DynamicButtonIcon t3)
{
    xROrigin             = xr;
    FrogAnimator         = frog;
    ConfirmOneButtonText = confirm;
    tutorialText1        = t1;
    tutorialText2        = t2;
    tutorialText3        = t3;
}
    private void Awake()
    {
        controls = new PlayerControls();
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        voice = GetComponent<VoiceInputManager>();
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(this.gameObject);
            controls.DynamicControls.PrimaryAction.performed += OnPrimaryPressed;
            controls.DynamicControls.PrimaryAction.canceled += OnPrimaryReleased;
        }
        else if (instance != this)
        {
           Destroy(gameObject);

        }
    }

    private void Start()
    {
        GameManager.AddOffset();
    }

    private void OnEnable()
    {
        controls.DynamicControls.PrimaryAction.Enable();
        controls.DynamicControls.SecondaryAction.Disable();
        VoiceInputManager.OnVoiceTriggered += HandleVoiceInput;
    }

    private void OnDisable()
    {
        VoiceInputManager.OnVoiceTriggered -= HandleVoiceInput;
        onAnyButtonPressSubscription?.Dispose();
        if (controls != null)
        {
            controls.Disable();
        }
    }

    private void Update()
    {
        if (currentGameInputMode == GameInputMode.OneTap)
        {
            return;
        }
        if (currentSettingState == SettingState.Finished)
        {
            switch (currentInputMode)
            {
                case InputMode.Uninitialized:
                    break;
                case InputMode.SingleButtonHolding:
                    singleButtonHoldingUpdate();
                    break;
                case InputMode.SingleButtonLite:
                    singleButtonLiteUpdate();
                    break;
                case InputMode.DualButtonHolding:
                    dualButtonHoldingUpdate();
                    break;
                case InputMode.DualButtonLite:
                    dualButtonLiteUpdate();
                    break;
            }
        }
        else
        {
            if (currentSettingState == SettingState.SettingHoldingTime)
            {
                // Activate bonus element after 1.5 seconds
                if (Time.time - buttonDownTimestamp > 1.5f && buttonDownTimestamp != 0)
                {
                    GetBaseButton("HoldButton")?.BonusElement.SetActive(true);
                }
            }
            if (currentSettingState == SettingState.SecondButtonOrHold)
            {
                if (Time.time - buttonDownTimestamp > HoldTime && buttonDownTimestamp != 0)
                {
                    oneButtonConfirm = true;
                    Debug.Log(Time.time - buttonDownTimestamp);
                }
            }
        }
    }

    #endregion

    #region Input Event Handlers

    private void OnPrimaryPressed(InputAction.CallbackContext context)
    {
        if (isAnimating) return;
        if (!primaryActionBound && currentSettingState == SettingState.None)
        {
            string pressedButtonPath = context.control.path;
            Debug.Log("Primary action triggered by: " + pressedButtonPath);
            HandlePrimaryButtonBind(pressedButtonPath, context.control.device);
            primaryActionBound = true;
            return;
        }

        if (currentSettingState == SettingState.SettingHoldingTime)
        {
            buttonDownTimestamp = Time.time;
            ActivateHoldIndicator("HoldButton", "ButtonCharge");
        }
        else if (currentSettingState == SettingState.SettingTapDuration)
        {
            if (!firstTapRegistered)
            {
                firstTapRegistered = true;
            }
            else
            {
                secondButtonDownTimestamp = Time.time;
                tapDuration = secondButtonDownTimestamp - firstButtonUpTimestamp;
                if (CanPerformHoldAction)
                {
                    currentSettingState = SettingState.SecondButtonOrHold;
                    ConfirmOneButtonText.prefix = "2.Hold";
                }
                else
                {
                    currentSettingState = SettingState.SecondButtonOrDoubleClick;
                    ConfirmOneButtonText.prefix = "2.Double Click";
                }
                // Activate hold indicator for double tap button
                ActivateHoldIndicator("DoubleTapButton", ""); // No specific animation if empty
                controls.DynamicControls.SecondaryAction.Enable();
                controls.DynamicControls.SecondaryAction.performed += OnSecondaryPressed;
                controls.DynamicControls.SecondaryAction.canceled += OnSecondaryReleased;
                FrogAnimator.Play("Dance");
                firstTapRegistered = false;
            }
        }
        else
        {
            HandlePrimaryButtonPressed();
        }
    }

    private void OnPrimaryReleased(InputAction.CallbackContext obj)
    {
        if (isAnimating) return;
        isPrimaryPressed = false;

        if (currentSettingState == SettingState.None)
        {
            ActivateHoldIndicator("PressButton", ""); // Animation can be specified if needed
            FrogAnimator.Play("wave");
            currentSettingState = SettingState.SettingHoldingTime;
            return;
        }
        else if (currentSettingState == SettingState.SettingHoldingTime)
        {
            Debug.Log("SettingHoldingTime");
            HoldTime = ((Time.time - buttonDownTimestamp) < 0.8f) ? (Time.time - buttonDownTimestamp) : 0.8f;
            if (HoldTime < 0.25f)
            {
                if (!isSecondHoldAttemp)
                {
                    isSecondHoldAttemp = true;
                    Debug.Log("Holding first attempt failed");
                    ActivateHoldIndicator("HoldButton", "New State");
                    GetBaseButton("HoldButton").txt.color = Color.red;
                    buttonDownTimestamp = 0;
                    return;
                }
                else
                {
                    CanPerformHoldAction = false;
                }
            }
            ActivateHoldIndicator("HoldButton", "ButtonChargeFinish");
            GetBaseButton("HoldButton")?.GetComponent<Button>()?.onClick.Invoke();
            timePressed = 0;
            currentSettingState = SettingState.SettingTapDuration;
            FrogAnimator.Play("backflip");
            buttonDownTimestamp = 0;
            return;
        }
        else if (currentSettingState == SettingState.SettingTapDuration)
        {
            firstButtonUpTimestamp = Time.time;
        }
        else if (currentSettingState == SettingState.Finished)
        {
            HandlePrimaryButtonReleased();
        }
    }

    private void OnSecondaryPressed(InputAction.CallbackContext context)
    {
        if (currentSettingState == SettingState.SecondButtonOrHold)
        {
            string pressedButtonPath = context.control.path;
            if (ProcessInputPath(pressedButtonPath, GetHandPrefixFromUsages(context.control.device)) == primaryButtonPath)
            {
                buttonDownTimestamp = Time.time;
                ActivateHoldIndicator("Skip", "ButtonCharge");
                return;
            }
        }
        if (isAnimating) return;
        HandleSecondaryButtonPressed();
    }

    private void OnSecondaryReleased(InputAction.CallbackContext context)
    {
        if (isAnimating) return;

        if (!secondaryActionBound)
        {
            string pressedButtonPath = context.control.path;
            if (ProcessInputPath(pressedButtonPath, GetHandPrefixFromUsages(context.control.device)) == primaryButtonPath)
            {
                if (currentSettingState == SettingState.SecondButtonOrDoubleClick)
                {
                    if (!firstTapRegistered)
                    {
                        firstTapRegistered = true;
                        return;
                    }
                    else
                    {
                        oneButtonConfirm = true;
                    }
                }
                if (currentSettingState == SettingState.SecondButtonOrHold)
                {
                    if (!oneButtonConfirm)
                    {
                        Debug.Log("Secondary release");
                        buttonDownTimestamp = 0;
                        DeactivateHoldIndicator("Skip");
                        return;
                    }
                }
            }
            HandleSecondaryButtonBind(pressedButtonPath, context.control.device);

            bool isSingleButton = (secondaryButtonPath == primaryButtonPath);
            FinalizeBinding(isSingleButton);
        }
        HandleSecondaryButtonReleased();
    }

    private void OnAdditionalPressed(InputAction.CallbackContext context)
    {
        if (context.control.path == rawPrimaryButtonPath || context.control.path == rawSecondaryButtonPath)
        {
            return;
        }
        else
        {
            if (context.control.path.Contains("dpad/right"))
            {
                // Additional logic for dpad/right press if needed
            }
            else if (context.control.path.Contains("dpad/left"))
            {
                // Additional logic for dpad/left press if needed
            }
        }
    }

    private void OnAdditionalReleased(InputAction.CallbackContext context)
    {
        if (context.control.path == rawPrimaryButtonPath || context.control.path == rawSecondaryButtonPath)
        {
            return;
        }
        else
        {
            Debug.Log("Additional button released: " + context.control.path);
            if (context.control.path.Contains("dpad/right"))
            {
                Debug.Log("Additional button released: RIGHT");
                MoveNext();
                isOneClick = false;
                isDoubleClick = false;
            }
            else if (context.control.path.Contains("dpad/left"))
            {
                Debug.Log("Additional button released: LEFT");
                MoveLast();
                isOneClick = false;
                isDoubleClick = false;
            }
        }
    }
    private void HandleVoiceInput()
    {
         bool DoesCurrentModeSupportVoice()
        { 
            return (currentGameInputMode == GameInputMode.MultiReact || currentGameInputMode == GameInputMode.Regular);
        }

        if (DoesCurrentModeSupportVoice())
        {
            if (GameManager.currentButton != null)
            {
                GameManager.currentButton.GetComponent<EndlessRunnerControllerButton>().FirstAction();
            }
        }
       
    }
    
    #endregion

    #region Button Binding & Handling

    private void HandlePrimaryButtonBind(string buttonPath)
    {
        HandlePrimaryButtonBind(buttonPath, null);
    }

    private void HandlePrimaryButtonBind(string buttonPath, UnityEngine.InputSystem.InputDevice device)
    {
        controls.DynamicControls.PrimaryAction.Disable();
        controls.DynamicControls.PrimaryAction.RemoveAllBindingOverrides();
        controls.DynamicControls.PrimaryAction.ApplyBindingOverride(buttonPath);
        controls.DynamicControls.PrimaryAction.Enable();

        Debug.Log("Primary action binded: " + buttonPath);
        rawPrimaryButtonPath = buttonPath;
        var handHint = GetHandPrefixFromUsages(device);
        primaryButtonPath = ProcessInputPath(buttonPath, handHint);
        primaryDevice = DetectDeviceType(buttonPath);
        
        // Store primary button icon info
        primaryButtonIcon = new ButtonIconInfo(primaryButtonPath, primaryDevice);
        
        Debug.Log("Primary Device is " + primaryDevice);
    }

    private void HandleSecondaryButtonBind(string buttonPath)
    {
        HandleSecondaryButtonBind(buttonPath, null);
    }

    private void HandleSecondaryButtonBind(string buttonPath, UnityEngine.InputSystem.InputDevice device)
    {
        rawSecondaryButtonPath = buttonPath;
        var handHint = GetHandPrefixFromUsages(device);
        secondaryButtonPath = ProcessInputPath(buttonPath, handHint);
        secondaryDevice = DetectDeviceType(buttonPath);
        
        // Store secondary button icon info
        secondaryButtonIcon = new ButtonIconInfo(secondaryButtonPath, secondaryDevice);
        
        Debug.Log("Secondary Device is " + secondaryDevice);
        controls.DynamicControls.SecondaryAction.RemoveAllBindingOverrides();
        controls.DynamicControls.SecondaryAction.ApplyBindingOverride(buttonPath);
        secondaryActionBound = true;
    }

    private void HandlePrimaryButtonPressed()
    {
        isPrimaryPressed = true;
        isOneClick = true;
        timePressed = 0;
        if (currentGameInputMode == GameInputMode.OneTap)
        {
            GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonDown();
            isOneClick = false;
            GameManager.currentButton.GetComponent<Button>().onClick.Invoke();
            return;
        }
        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                if (isDoubleClick)
                {
                    return;
                }
                if (timeReleased < tapDuration)
                {
                    ActualInterval = timeReleased;
                    isDoubleClick = true;
                    isOneClick = false;
                }
                else if (currentGameInputMode == GameInputMode.MultiReact)
                {
                    GameManager.currentButton.GetComponent<EndlessRunnerControllerButton>().FirstAction();
                }
                break;
            case InputMode.SingleButtonLite:
                if (isDoubleClick)
                {
                    return;
                }
                if (timeReleased < tapDuration)
                {
                    GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonDown();
                    isDoubleClick = true;
                    isOneClick = false;
                }
                else if (currentGameInputMode == GameInputMode.MultiReact)
                {
                    GameManager.currentButton.GetComponent<EndlessRunnerControllerButton>().FirstAction();
                }
                break;
            case InputMode.DualButtonHolding:
                 if (currentGameInputMode == GameInputMode.MultiReact)
                    {
                        GameManager.currentButton.GetComponent<EndlessRunnerControllerButton>().FirstAction();
                    }
                isSecondaryOneClick = false;
                break;
            case InputMode.DualButtonLite:
             if (currentGameInputMode == GameInputMode.MultiReact)
                    {
                        GameManager.currentButton.GetComponent<EndlessRunnerControllerButton>().FirstAction();
                    }
                isSecondaryOneClick = false;
                break;
        }
        timeReleased = 0;
    }

    private void HandlePrimaryButtonReleased()
    {
        if (currentGameInputMode == GameInputMode.OneTap)
        {
            GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonUp();
        }
        
        isPrimaryPressed = false;
        timeReleased = 0;

        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                CancelButtonCharge();
                if (timePressed >= HoldTime && !isTutorialMove)
                {
                    SelectButton();
                    if (currentGameInputMode == GameInputMode.MultiReact)
                    {
                       
                        isDoubleClick = false;
                        isOneClick = false;
                        timePressed = 0;
                        return;
                    }
                    isDoubleClick = false;
                    isOneClick = false;
                    timePressed = 0;
                }
                else if (isDoubleClick)
                {
                    MoveLast();
                    isDoubleClick = false;
                    isOneClick = false;
                }   
                
                break;
            case InputMode.SingleButtonLite:
                
                if (isDoubleClick& !isTutorialMove)
                {
                  SelectButton();
                  isDoubleClick = false;
                  isOneClick = false;
                  
                }
               
                break;
            case InputMode.DualButtonHolding:
                CancelButtonCharge();
                if (timePressed >= HoldTime && !isTutorialMove)
                {
                    SelectButton();
                    isDoubleClick = false;
                    isOneClick = false;
                    timePressed = 0;
                }
                if (isOneClick)
                {
                    MoveNext();
                    isOneClick = false;
                    isSecondaryOneClick = false;
                   
                }
                
                break;
            case InputMode.DualButtonLite:
               
                MoveNext();
                isOneClick = false;
                isSecondaryOneClick = false;
                break;
        }
    }

    private void HandleSecondaryButtonPressed()
    {
        isSecondaryPressed = true;
        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                Debug.LogWarning("Not supposed to have a secondary button input");
                break;
            case InputMode.SingleButtonLite:
                Debug.LogWarning("Not supposed to have a secondary button input");
                break;
            case InputMode.DualButtonHolding:
                isSecondaryOneClick = true;
                isOneClick = false;
                break;
            case InputMode.DualButtonLite:
                if (!isTutorialMove)
                    GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonDown();
                isSecondaryOneClick = true;
                isOneClick = false;
                break;
        }
    }

    private void HandleSecondaryButtonReleased()
    {
        isSecondaryPressed = false;
        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                break;
            case InputMode.SingleButtonLite:
                break;
            case InputMode.DualButtonHolding:
                if (isSecondaryOneClick)
                    MoveLast();
                    isSecondaryOneClick = false;
                    isOneClick = false;
                if (currentGameInputMode == GameInputMode.MultiReact)
                {
                    GameManager.currentButton.GetComponent<EndlessRunnerControllerButton>().SecondAction();
                    return;
                }
                break;
            case InputMode.DualButtonLite:
                if (!isTutorialMove)
                { 
                GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonUp();
                SelectButton();
                isSecondaryOneClick = false;
                isOneClick = false;
                    if (currentGameInputMode == GameInputMode.MultiReact)
                    {
                        GameManager.currentButton.GetComponent<EndlessRunnerControllerButton>().SecondAction();
                        return;
                    }
                }
                break;
        }
    }

    #endregion

    #region Update Methods

    private void singleButtonHoldingUpdate()
    {
        if (isPrimaryPressed)
        {
            timePressed += Time.deltaTime;
            if (timePressed > 0.15f && !isTutorialMove)
            {
                var btn = GameManager.currentButton.GetComponent<BaseButton>();
                if (!btn.isCharging)
                {
                    btn.isCharging = true;
                    btn.BeginCharge();
                }
            }
        }
        else
        {
            timeReleased += Time.deltaTime;
            if (!isPrimaryPressed && timeReleased > tapDuration)
            {
                if (isOneClick)
                {
                    if (currentGameInputMode == GameInputMode.MultiReact)
                    {
                        GameManager.currentButton.GetComponent<EndlessRunnerControllerButton>().FirstAction();
                    }
                    isOneClick = false;
                    isDoubleClick = false;
                    MoveNext();
                }
            }
        }
    }

    private void singleButtonLiteUpdate()
    {
        if (isPrimaryPressed)
        {
            timePressed += Time.deltaTime;
        }
        else
        {
            timeReleased += Time.deltaTime;
        }
        if (!isPrimaryPressed && timeReleased > tapDuration)
        {
            if (isOneClick)
            {
                isOneClick = false;
                isDoubleClick = false;
                if (currentGameInputMode == GameInputMode.MultiReact)
                {
                    GameManager.currentButton.GetComponent<EndlessRunnerControllerButton>().FirstAction();
                }
                MoveNext();
            }
            
        }
    }

    private void dualButtonHoldingUpdate()
    {
        if (isPrimaryPressed)
        {
            timePressed += Time.deltaTime;
            if (timePressed > 0.15f && !isTutorialMove)
            {
                var btn = GameManager.currentButton.GetComponent<BaseButton>();
                if (!btn.isCharging)
                {
                    btn.isCharging = true;
                    btn.BeginCharge();
                }
            }
        }
        else
        {
            timeReleased += Time.deltaTime;
        }
       
    }

    private void dualButtonLiteUpdate()
    {
        if (!isPrimaryPressed)
        {
            timeReleased += Time.deltaTime;
            //Will be used if we need add LastButton Function for it
        }
    }

    #endregion

    #region Game Actions

    public void MoveNext()
    {
        if (currentGameInputMode == GameInputMode.MultiReact || currentGameInputMode == GameInputMode.OneTap)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            GameManager.currentItem.GetComponent<GameItems>().GoNext();
            return;
        }
        else
        {
            if (currentSettingState == SettingState.SecondButtonOrHold || currentSettingState == SettingState.SecondButtonOrDoubleClick)
            {
                return;
            }
            GameManager.currentButton.GetComponent<BaseButton>().GoNext();
            if (GameManager.isTTSOn && !isTutorialMove)
                GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
        if (isTutorialMove)
        {
            if (!moveNextFinished)
            {
                moveNextFinished = true;
                tutorialText1.transform.Find("HoldIndicator").gameObject.SetActive(true);
            }
            CheckTutorialMove();
        }
    }

    public void MoveLast()
    {
        if (currentGameInputMode == GameInputMode.MultiReact || currentGameInputMode == GameInputMode.OneTap)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            GameManager.currentItem.GetComponent<GameItems>().GoLast();
            return;
        }
        else
        {
            if (currentSettingState == SettingState.SecondButtonOrHold || currentSettingState == SettingState.SecondButtonOrDoubleClick)
            {
                return;
            }
            GameManager.currentButton.GetComponent<BaseButton>().GoLast();
            if (GameManager.isTTSOn && !isTutorialMove)
                GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
        if (isTutorialMove)
        {
            if (!moveLastFinished)
            {
                moveLastFinished = true;
                tutorialText2.transform.Find("HoldIndicator").gameObject.SetActive(true);
            }
            CheckTutorialMove();
        }
    }

    public void SelectButton()
    {
       
        if (currentGameInputMode == GameInputMode.Regular)
        {
            GameManager.currentItem.GetComponent<GameItems>().SelectItem();
            return;
        }
        else if(currentGameInputMode==GameInputMode.None)
        {
            isPrimaryPressed = false;
            if (GameManager.currentButton.GetComponent<BaseButton>())
            {
                Debug.Log(GameManager.currentButton.name);
                var btn = GameManager.currentButton.GetComponent<BaseButton>();
                btn.HoldIndicator.GetComponent<Animator>().enabled = true;
                btn.HoldIndicator.GetComponent<Animator>().Play("ButtonSelected");
            }
        }
    }

    public void CheckTutorialMove()
    {
        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                if (moveNextFinished && moveLastFinished)
                {
                    isTutorialMove = false;
                }
                break;
            case InputMode.SingleButtonLite:
                if (moveNextFinished)
                {
                    isTutorialMove = false;
                }
                break;
            case InputMode.DualButtonHolding:
                if (moveNextFinished && moveLastFinished)
                {
                    isTutorialMove = false;
                }
                break;
            case InputMode.DualButtonLite:
                if (moveNextFinished)
                {
                    isTutorialMove = false;
                }
                break;
        }
    }

    #endregion

    #region Getters & Reset

    public string GetPrimaryActionBindingPath()
    {
        if (string.IsNullOrEmpty(primaryButtonPath))
        {
            return "Not Bound";
        }
        return primaryButtonPath;
    }

    public string GetSecondActionBindingPath()
    {
        return secondaryButtonPath;
    }

    public string GetInputMode()
    {
        return currentInputMode.ToString();
    }

    public string GetSettingState()
    {
        return currentSettingState.ToString();
    }

    public void ResetToDefaultBindings()
    {
        controls.DynamicControls.SecondaryAction.performed -= OnSecondaryPressed;
        controls.DynamicControls.SecondaryAction.canceled -= OnSecondaryReleased;
        controls.DynamicControls.PrimaryAction.Disable();
        controls.DynamicControls.PrimaryAction.RemoveAllBindingOverrides();
        controls.DynamicControls.PrimaryAction.Enable();
        controls.DynamicControls.SecondaryAction.RemoveAllBindingOverrides();
        controls.DynamicControls.SecondaryAction.Disable();
        primaryButtonPath = "";
        secondaryButtonPath = "";
        primaryDevice = "";
        secondaryDevice = "";
        rawPrimaryButtonPath = "";
        rawSecondaryButtonPath = "";
        
        // Clear stored button icon info
        primaryButtonIcon = null;
        secondaryButtonIcon = null;
        
        isPrimaryPressed = false;
        isSecondaryPressed = false;
        isOneClick = false;
        isDoubleClick = false;
        isSecondaryOneClick = false;
        timePressed = 0;
        timeReleased = 0;
        HoldTime = 0;
        tapDuration = 0;
        firstTapRegistered = false;
        primaryActionBound = false;
        secondaryActionBound = false;
        currentInputMode = InputMode.Uninitialized;
        currentSettingState = SettingState.None;
        CanPerformHoldAction = true;
        buttonDownTimestamp = 0;
        moveLastFinished = false;
        moveNextFinished = false;
        isSecondaryOneClick = false;
        isSecondHoldAttemp = false;
        oneButtonConfirm = false;
    }

    // Added: getter for primary button icon
    public static ButtonIconInfo GetPrimaryButtonIcon()
    {
        return primaryButtonIcon;
    }
    
    // Added: getter for secondary button icon
    public static ButtonIconInfo GetSecondaryButtonIcon()
    {
        return secondaryButtonIcon;
    }
    
    // Added: get primary button sprite tag
    public static string GetPrimaryButtonSpriteTag()
    {
        return primaryButtonIcon?.spriteTag ?? "";
    }
    
    // Added: get secondary button sprite tag
    public static string GetSecondaryButtonSpriteTag()
    {
        return secondaryButtonIcon?.spriteTag ?? "";
    }
    
    // Added: get button sprite tag by action type
    public static string GetButtonSpriteTagForAction(string actionType)
    {
        switch (actionType.ToLower())
        {
            case "primary":
            case "main":
            case "first":
                return GetPrimaryButtonSpriteTag();
            case "secondary":
            case "second":
                return GetSecondaryButtonSpriteTag();
            default:
                return GetPrimaryButtonSpriteTag(); // default to primary button
        }
    }

    #endregion

    #region Scene Management

    private void OnSceneUnloaded(Scene scene)
    {
        // No additional handling on scene unload
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();

        if (scene.name == "Calibration")
        {
            ResetToDefaultBindings();
            FrogAnimator = GameObject.Find("Frog").GetComponent<Animator>();
        }
        GameManager.ResetOrigin();
    }

    #endregion

    #region Helper Methods

    // Find and return the BaseButton component by name
    private BaseButton GetBaseButton(string buttonName)
    {
        return GameObject.Find(buttonName)?.GetComponent<BaseButton>();
    }

    // Activate the HoldIndicator on the button and play a specified animation
    private void ActivateHoldIndicator(string buttonName, string animationName)
    {
        var button = GetBaseButton(buttonName);
        if (button != null && button.HoldIndicator != null)
        {
            button.HoldIndicator.SetActive(true);
            var animator = button.HoldIndicator.GetComponent<Animator>();
            if (animator != null)
            {
                animator.Play(animationName);
            }
        }
    }

    // Stop any animation and deactivate the HoldIndicator
    private void DeactivateHoldIndicator(string buttonName)
    {
        var button = GetBaseButton(buttonName);
        if (button != null && button.HoldIndicator != null)
        {
            var animator = button.HoldIndicator.GetComponent<Animator>();
            if (animator != null)
            {
                animator.StopPlayback();
            }
            button.HoldIndicator.SetActive(false);
        }
    }

    // Cancel the charging effect on the current button
    private void CancelButtonCharge()
    {
        var btn = GameManager.currentButton?.GetComponent<BaseButton>();
        if (btn != null)
        {
            if (btn.isCharging)
            {
                btn.CancelCharge();
            }
            btn.isCharging = false;
        }
    }

    // Set the tutorial text properties
    private void SetTutorialText(DynamicButtonIcon icon, bool isPrimary, bool noIcon, string prefix, string suffix)
    {
        icon.isPrimary = isPrimary;
        icon.NoIcon = noIcon;
        icon.prefix = prefix;
        icon.suffix = suffix;
    }

    // Finalize binding by setting input mode and updating UI accordingly
    private void FinalizeBinding(bool isSingleButton)
    {
        if (isSingleButton)
        {
            currentInputMode = CanPerformHoldAction ? InputMode.SingleButtonHolding : InputMode.SingleButtonLite;
            Debug.Log("InputMode is " + currentInputMode.ToString());
        }
        else
        {
            currentInputMode = CanPerformHoldAction ? InputMode.DualButtonHolding : InputMode.DualButtonLite;
        }
        currentSettingState = SettingState.Finished;
        isDoubleClick = false;
        isOneClick = false;
        isPrimaryPressed = false;
        isSecondaryPressed = false;
        timePressed = 0;

        var skipButton = GetBaseButton("Skip");
        var anotherButton = GetBaseButton("AnotherButton");
        if (skipButton != null && anotherButton != null)
        {
            skipButton.childrenPanel.SetActive(true);
            anotherButton.childrenPanel.SetActive(true);
            UpdateTutorialText();
            anotherButton.childrenPanel.GetComponent<ReadTutorial>()?.SetText();
            skipButton.childrenPanel.SetActive(false);
            anotherButton.childrenPanel.SetActive(false);
        }

        if (isSingleButton)
        {
            GetBaseButton("Skip")?.GetComponent<Button>()?.onClick.Invoke();
        }
        else
        {
            GetBaseButton("AnotherButton")?.HoldIndicator?.SetActive(true);
        }

        controls.DynamicControls.AdditionalAction.Enable();
        controls.DynamicControls.AdditionalAction.performed += OnAdditionalPressed;
        controls.DynamicControls.AdditionalAction.canceled += OnAdditionalReleased;

        isTutorialMove = true;
    }

    // Determine hand prefix (LEFT/RIGHT) from device usages only for XR/Quest inputs.
    private static string GetHandPrefix(string path)
    {
        if (string.IsNullOrEmpty(path)) return "";
        var s = path.ToLowerInvariant();

        // 0) Only handle handedness for XR/Quest; do not prefix for keyboard/mouse or gamepads
        bool isXR =
            s.Contains("openxr") ||
            s.Contains("xrcontroller") ||
            s.Contains("oculustouchcontroller") ||
            s.Contains("{lefthand}") || s.Contains("{righthand}") ||
            s.Contains("metaquest") || s.Contains("quest");
        if (!isXR) return "";

        // 1) Use device usages (provided via external hint)
        // For this path-only variant we cannot read usages; return empty to avoid false prefixing.

        return "";
    }

    // Process the input path string and return a formatted button path
    private static string ProcessInputPath(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return "";
        }

        string handPrefix = GetHandPrefix(input);

        int firstSlashIndex = input.IndexOf('/');
        if (firstSlashIndex == -1)
        {
            string upper = input.ToUpper();
            if (handPrefix == "RIGHT") return "RIGHT" + upper;
            if (handPrefix == "LEFT")  return "LEFT"  + upper;
            return upper;
        }
        int secondSlashIndex = input.IndexOf('/', firstSlashIndex + 1);
        if (secondSlashIndex == -1)
        {
            secondSlashIndex = firstSlashIndex;
        }
        string processedString = input.Substring(secondSlashIndex + 1).ToUpper();
        bool alreadyPrefixed = processedString.StartsWith("LEFT") || processedString.StartsWith("RIGHT");
        if (!alreadyPrefixed)
        {
            if (handPrefix == "RIGHT")
                processedString = "RIGHT" + processedString;
            else if (handPrefix == "LEFT")
                processedString = "LEFT" + processedString;
        }
        return processedString;
    }

    // Overload: apply handedness hint derived from Input System device usages
    private static string ProcessInputPath(string input, string handHint)
    {
        if (string.IsNullOrEmpty(input)) return "";

        int firstSlashIndex = input.IndexOf('/');
        if (firstSlashIndex == -1)
        {
            string upper = input.ToUpper();
            if (handHint == "RIGHT") return "RIGHT" + upper;
            if (handHint == "LEFT")  return "LEFT"  + upper;
            return upper;
        }
        int secondSlashIndex = input.IndexOf('/', firstSlashIndex + 1);
        if (secondSlashIndex == -1) secondSlashIndex = firstSlashIndex;
        string processedString = input.Substring(secondSlashIndex + 1).ToUpper();
        bool alreadyPrefixed = processedString.StartsWith("LEFT") || processedString.StartsWith("RIGHT");
        if (!alreadyPrefixed)
        {
            if (handHint == "RIGHT") processedString = "RIGHT" + processedString;
            else if (handHint == "LEFT") processedString = "LEFT" + processedString;
        }
        return processedString;
    }

    // Extract handedness from Input System device.usages
    private static string GetHandPrefixFromUsages(UnityEngine.InputSystem.InputDevice device)
    {
        if (device == null) return "";
        foreach (var usage in device.usages)
        {
            var u = usage.ToString();
            if (string.Equals(u, "RightHand", StringComparison.OrdinalIgnoreCase)) return "RIGHT";
            if (string.Equals(u, "LeftHand", StringComparison.OrdinalIgnoreCase))  return "LEFT";
        }
        return "";
    }

    // Detect the device type based on the input string
    private static string DetectDeviceType(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return "";
        }

        if (input.ToLower().Contains("mouse"))
        {
            return "Mouse";
        }
        if (input.ToLower().Contains("keyboard"))
        {
            return "Keyboard";
        }
        if (input.ToLower().Contains("xbox"))
        {
            return "Xbox";
        }
        if (input.ToLower().Contains("ps4"))
        {
            return "PS4";
        }
        // Quest / XR controllers (covering multiple vendor strings)
        var s = input.ToLower();
        if (s.Contains("openxr") || s.Contains("xrcontroller") || s.Contains("oculustouchcontroller") || s.Contains("metaquest") || s.Contains("quest"))
        {
            return "Quest";
        }
        if (s.Contains("switchpro"))
        {
            return "Switch";
        }
        if (s.Contains("dualsense"))
        {
            return "PS5";
        }
        if (s.Contains("playstation"))
        {
            return "PS5";
        }
        return "";
    }

    #endregion

    #region Tutorial Text

    // Update the tutorial text based on the current input mode
    private void UpdateTutorialText()
    {
       
        if (primaryButtonIcon == null || secondaryButtonIcon == null)
        {
            Debug.LogWarning("Button icon information not available for tutorial text");
            return;
        }

        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                
                SetTutorialTextWithButtonIcon(tutorialText1, "Press", "primary", "to go next");
                SetTutorialTextWithButtonIcon(tutorialText2, "Double click", "primary", "to go back");
                SetTutorialTextWithButtonIcon(tutorialText3, "Hold", "primary", "to confirm");
                break;
            case InputMode.SingleButtonLite:
                SetTutorialTextWithButtonIcon(tutorialText1, "Press", "primary", "to go next");
                SetTutorialTextWithButtonIcon(tutorialText2, "", "", "");
                SetTutorialTextWithButtonIcon(tutorialText3, "Double click", "primary", "to confirm");
                break;
            case InputMode.DualButtonHolding:
                SetTutorialTextWithButtonIcon(tutorialText1, "Press", "primary", "to go next");
                SetTutorialTextWithButtonIcon(tutorialText2, "Press", "secondary", "to go back");
                SetTutorialTextWithButtonIcon(tutorialText3, "Hold", "primary", "to confirm");
                break;
            case InputMode.DualButtonLite:
                SetTutorialTextWithButtonIcon(tutorialText1, "Press", "primary", "to go next");
                SetTutorialTextWithButtonIcon(tutorialText2, "", "", ""); 
                SetTutorialTextWithButtonIcon(tutorialText3, "Press", "secondary", "to confirm");
                break;
        }
    }
    
  
    private void SetTutorialTextWithButtonIcon(DynamicButtonIcon icon, string prefix, string actionType, string suffix)
    {
        if (icon == null) return;
        
        icon.isPrimary = (actionType == "primary");
        icon.NoIcon = string.IsNullOrEmpty(actionType);
        icon.prefix = prefix;
        icon.suffix = suffix;
        
        
        icon.useStoredIconInfo = true;
        icon.UpdateButtonText();
    }

    #endregion
}
