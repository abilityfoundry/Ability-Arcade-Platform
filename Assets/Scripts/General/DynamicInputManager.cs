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
using Unity.XR.CoreUtils;
using DG.Tweening.Core.Easing;

public class DynamicInputManager : MonoBehaviour
{
    public static DynamicInputManager instance;
    public bool isAnimating = false;

    private int testTimes = 0;
    public PlayerControls controls;

    private string primaryButtonPath = "";
    private string secondaryButtonPath = "";

    public static string primaryDevice = "";
    public static string secondaryDevice = "";
    public static bool CanPerformHoldAction = true;
    public static float HoldTime;
    public static float tapDuration;
    public static bool isGameMode = false;
    public static bool isOneTapMode = false;
    public static bool isQuickResponseMode = false;

    public static float timePressed = 0;
    public static float timeReleased;
    private bool primaryActionBound = false;
    private bool secondaryActionBound = false;
    public static bool isTutorialMove, moveNextFinished, moveLastFinished;
    public XROrigin xROrigin;
    public Transform playerOrigin;

    [SerializeField]
    public InputMode currentInputMode = InputMode.Uninitialized;
    [SerializeField]
    public SettingState currentSettingState = SettingState.None;

    public Animator FrogAnimator;

    private float buttonDownTimestamp;
    private float firstButtonUpTimestamp;
    private float secondButtonDownTimestamp;
    private bool firstTapRegistered = false;

    bool isPrimaryPressed = false;
    bool isSecondaryPressed = false;
    public static bool firstPress = true;
    bool isOneClick = false;
    bool isDoubleClick = false;
    bool isSecondaryOneClick = false;

    // Enum for different setting states
    public enum SettingState
    {
        None,
        SettingHoldingTime,
        SettingTapDuration,
        WaitingSecondButton,
        Finished
    }

    // Enum for different input modes
    public enum InputMode
    {
        Uninitialized,
        SingleButtonHolding,
        SingleButtonLite,
        DualButtonHolding,
        DualButtonLite
    }

    public DynamicButtonIcon tutorialText1, tutorialText2, tutorialText3;
    private IDisposable onAnyButtonPressSubscription;

    private void Awake()
    {
        controls = new PlayerControls();
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;

        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(this.gameObject);
            controls.DynamicControls.PrimaryAction.performed += OnPrimaryPressed;
            controls.DynamicControls.PrimaryAction.canceled += OnPrimaryReleased;
        }
        else if (instance != this)
        {
            Destroy(this.gameObject);
        }
    }

    private void Start()
    {
        xROrigin.MoveCameraToWorldLocation(playerOrigin.position);
        xROrigin.MatchOriginUpCameraForward(playerOrigin.up, playerOrigin.forward);
        GameManager.AddOffset();
    }

    private void OnEnable()
    {
        controls.DynamicControls.PrimaryAction.Enable();
        controls.DynamicControls.SecondaryAction.Disable();
    }

    private void ButtonPressed(InputControl ctrl)
    {
        if (!primaryActionBound && currentSettingState == SettingState.None)
        {
            string pressedButtonPath = ctrl.path;
            Debug.Log("Primary action triggered by: " + pressedButtonPath);
            HandlePrimaryButtonBind(pressedButtonPath);
            primaryActionBound = true;
            return;
        }

        if (!secondaryActionBound && currentSettingState == SettingState.WaitingSecondButton)
        {
            controls.DynamicControls.SecondaryAction.Disable();
            controls.DynamicControls.SecondaryAction.AddBinding(ctrl.path);
            controls.DynamicControls.SecondaryAction.Enable();
        }
    }

    private void OnDisable()
    {
        onAnyButtonPressSubscription?.Dispose();
        if (controls != null)
        {
            controls.Disable();
        }
    }

    private void Update()
    {
        if (isOneTapMode)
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
                if (Time.time - buttonDownTimestamp > 1.5f && buttonDownTimestamp != 0)
                {
                    GameObject.Find("HoldButton").GetComponent<BaseButton>().BonusElement.SetActive(true);
                }
            }
        }
    }

    private void OnPrimaryPressed(InputAction.CallbackContext context)
    {
        if (isAnimating) return;

        if (!primaryActionBound && currentSettingState == SettingState.None)
        {
            string pressedButtonPath = context.control.path;
            Debug.Log("Primary action triggered by: " + pressedButtonPath);
            HandlePrimaryButtonBind(pressedButtonPath);
            primaryActionBound = true;
            return;
        }

        if (currentSettingState == SettingState.SettingHoldingTime)
        {
            buttonDownTimestamp = Time.time;
            GameObject.Find("HoldButton").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
            Debug.Log("Button down time: " + buttonDownTimestamp);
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
                currentSettingState = SettingState.WaitingSecondButton;
                Debug.Log("Waiting for second button input");
                GameObject.Find("DoubleTapButton").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
                controls.DynamicControls.SecondaryAction.Enable();
                controls.DynamicControls.SecondaryAction.performed += OnSecondaryPressed;
                controls.DynamicControls.SecondaryAction.canceled += OnSecondaryReleased;
                Debug.Log("Secondary input detection enabled");
                FrogAnimator.Play("Dance");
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
            GameObject.Find("PressButton").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
            FrogAnimator.Play("wave");
            currentSettingState = SettingState.SettingHoldingTime;
            return;
        }
        else if (currentSettingState == SettingState.SettingHoldingTime)
        {
            HoldTime = ((Time.time - buttonDownTimestamp) < 0.8f) ? (Time.time - buttonDownTimestamp) : 0.8f;
            GameObject.Find("HoldButton").GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().Play("ButtonChargeFinish");
            GameObject.Find("HoldButton").GetComponent<Button>().onClick.Invoke();
            Debug.Log("End time: " + Time.time + " Button down time: " + buttonDownTimestamp);

            if (HoldTime < 0.25f)
            {
                CanPerformHoldAction = false;
            }
            else
            {
                CanPerformHoldAction = true;
            }

            timePressed = 0;
            currentSettingState = SettingState.SettingTapDuration;
            FrogAnimator.Play("backflip");
            return;
        }
        else if (currentSettingState == SettingState.SettingTapDuration)
        {
            firstButtonUpTimestamp = Time.time;
        }
        else if (currentSettingState == SettingState.WaitingSecondButton)
        {
            // No action required
        }
        else if (currentSettingState == SettingState.Finished)
        {
            HandlePrimaryButtonReleased();
        }
    }

    private void OnSecondaryPressed(InputAction.CallbackContext context)
    {
        if (isAnimating) return;

        testTimes++;
        HandleSecondaryButtonPressed();
    }

    private void OnSecondaryReleased(InputAction.CallbackContext context)
    {
        if (isAnimating) return;
        string pressedButtonPath = context.control.path;

        if (!secondaryActionBound && currentSettingState == SettingState.WaitingSecondButton)
        {
            HandleSecondaryButtonBind(pressedButtonPath);
            secondaryActionBound = true;

            if (secondaryButtonPath == primaryButtonPath)
            {
                if (CanPerformHoldAction)
                {
                    currentInputMode = InputMode.SingleButtonHolding;
                }
                else
                {
                    currentInputMode = InputMode.SingleButtonLite;
                }
                currentSettingState = SettingState.Finished;
                ResetInteractionFlags();
                UpdateTutorialText();
            }
            else
            {
                if (CanPerformHoldAction)
                {
                    currentInputMode = InputMode.DualButtonHolding;
                }
                else
                {
                    currentInputMode = InputMode.DualButtonLite;
                }
                currentSettingState = SettingState.Finished;
                ResetInteractionFlags();
                UpdateTutorialText();
            }
            isTutorialMove = true;
        }
        HandleSecondaryButtonReleased();
    }

    private void HandlePrimaryButtonBind(string buttonPath)
    {
        controls.DynamicControls.PrimaryAction.Disable();
        controls.DynamicControls.PrimaryAction.RemoveAllBindingOverrides();
        controls.DynamicControls.PrimaryAction.ApplyBindingOverride(buttonPath);
        controls.DynamicControls.PrimaryAction.Enable();

        Debug.Log("Primary action binded: " + buttonPath);
        primaryButtonPath = ProcessInputPath(buttonPath);
        primaryDevice = DetectDeviceType(buttonPath);
        Debug.Log("Primary Device is " + primaryDevice);
    }

    private void HandleSecondaryButtonBind(string buttonPath)
    {
        secondaryButtonPath = ProcessInputPath(buttonPath);
        secondaryDevice = DetectDeviceType(buttonPath);
        Debug.Log("Secondary Device is " + primaryDevice);

        controls.DynamicControls.SecondaryAction.RemoveAllBindingOverrides();
        controls.DynamicControls.SecondaryAction.ApplyBindingOverride(buttonPath);
    }

    // Handle primary button press for different input modes
    private void HandlePrimaryButtonPressed()
    {
        isPrimaryPressed = true;
        isOneClick = true;
        timePressed = 0;

        if (isOneTapMode)
        {
            isOneClick = false;
            GameManager.currentButton.GetComponent<MusicButton>().AnimateButtonDown();
            SelectButton();
            return;
        }

        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                if (isDoubleClick) return;

                if (!firstPress && timeReleased < tapDuration && !isQuickResponseMode)
                {
                    isDoubleClick = true;
                    isOneClick = false;
                }
                break;
            case InputMode.SingleButtonLite:
                if (isDoubleClick) return;

                if (!firstPress && timeReleased < tapDuration && !isQuickResponseMode)
                {
                    GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonDown();
                    isDoubleClick = true;
                    isOneClick = false;
                }
                break;
            case InputMode.DualButtonHolding:
                isSecondaryOneClick = false;
                break;
            case InputMode.DualButtonLite:
                isSecondaryOneClick = false;
                break;
        }
        timeReleased = 0;
        firstPress = false;
    }

    private void HandlePrimaryButtonReleased()
    {
        if (isOneTapMode)
        {
            GameManager.currentButton.GetComponent<MusicButton>().AnimateButtonUp();
        }

        isPrimaryPressed = false;
        timeReleased = 0;

        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                if (GameManager.currentButton.GetComponent<BaseButton>().isCharging)
                {
                    GameManager.currentButton.GetComponent<BaseButton>().CancelCharge();
                }
                GameManager.currentButton.GetComponent<BaseButton>().isCharging = false;

                if (timePressed >= HoldTime && !isTutorialMove)
                {
                    SelectButton();
                    ResetInteractionFlags();
                }
                break;
            case InputMode.SingleButtonLite:
                if (isDoubleClick)
                {
                }
                break;
            case InputMode.DualButtonHolding:
                if (GameManager.currentButton.GetComponent<BaseButton>().isCharging)
                {
                    GameManager.currentButton.GetComponent<BaseButton>().CancelCharge();
                }
                GameManager.currentButton.GetComponent<BaseButton>().isCharging = false;

                if (timePressed >= HoldTime && !isTutorialMove)
                {
                    SelectButton();
                    ResetInteractionFlags();
                }
                break;
            case InputMode.DualButtonLite:
                break;
        }
    }

    // Update methods for different input modes
    private void singleButtonHoldingUpdate()
    {
        if (isPrimaryPressed)
        {
            timePressed += Time.deltaTime;
            if (timePressed > 0.15f && !isTutorialMove)
            {
                if (!GameManager.currentButton.GetComponent<BaseButton>().isCharging)
                {
                    GameManager.currentButton.GetComponent<BaseButton>().isCharging = true;
                    GameManager.currentButton.GetComponent<BaseButton>().BeginCharge();
                }
            }
        }
        else
        {
            timeReleased += Time.deltaTime;
        }

        if (!isQuickResponseMode)
        {
            if (!isPrimaryPressed && timeReleased > tapDuration)
            {
                HandleTapOrDoubleClick();
            }
        }
        else
        {
            if (!isPrimaryPressed)
            {
                HandleTapOrDoubleClick();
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
            HandleTapOrDoubleClick();
        }
    }

    private void dualButtonHoldingUpdate()
    {
        if (isPrimaryPressed)
        {
            timePressed += Time.deltaTime;

            if (timePressed > 0.15f && !isTutorialMove)
            {
                if (!GameManager.currentButton.GetComponent<BaseButton>().isCharging)
                {
                    GameManager.currentButton.GetComponent<BaseButton>().isCharging = true;
                    GameManager.currentButton.GetComponent<BaseButton>().BeginCharge();
                }
            }
        }
        else
        {
            timeReleased += Time.deltaTime;
        }

        if (!isPrimaryPressed)
        {
            HandleTapOrDoubleClick();
        }
    }

    private void dualButtonLiteUpdate()
    {
        if (isPrimaryPressed)
        {
            // No action required
        }
        else
        {
            timeReleased += Time.deltaTime;
        }

        if (!isPrimaryPressed)
        {
            HandleTapOrDoubleClick();
        }
    }

    private void HandleTapOrDoubleClick()
    {
        if (isOneClick)
        {
            MoveNext();
            isOneClick = false;
            isDoubleClick = false;
        }
        else if (isDoubleClick)
        {
            MoveLast();
            isDoubleClick = false;
            isOneClick = false;
        }
    }

    // Handle secondary button press and release
    private void HandleSecondaryButtonPressed()
    {
        isSecondaryPressed = true;

        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                break;
            case InputMode.SingleButtonLite:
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
                break;
            case InputMode.DualButtonLite:
                if (!isTutorialMove)
                    GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonUp();
                break;
        }
    }

    // Movement methods
    public void MoveNext()
    {
        if (isGameMode)
        {
            GameManager.currentItem.GetComponent<GameItems>().GoNext();
        }
        else
        {
            if (currentSettingState == SettingState.WaitingSecondButton)
            {
                currentSettingState = SettingState.Finished;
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
        if (isGameMode)
        {
            GameManager.currentItem.GetComponent<GameItems>().GoLast();
        }
        else
        {
            if (currentSettingState == SettingState.WaitingSecondButton)
            {
                currentSettingState = SettingState.Finished;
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
        if (isOneTapMode)
        {
            GameManager.currentButton.GetComponent<Button>().onClick.Invoke();
            return;
        }

        if (isGameMode)
        {
            GameManager.currentItem.GetComponent<GameItems>().SelectItem();
            return;
        }
        else
        {
            isPrimaryPressed = false;

            if (GameManager.currentButton.GetComponent<BaseButton>())
            {
                GameManager.currentButton.GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().enabled = true;
                GameManager.currentButton.GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().Play("ButtonSelected");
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

        if (!isTutorialMove)
        {
            Debug.Log("Tutorial move completed");
        }
    }

    public string GetPrimaryActionBindingPath()
    {
        return string.IsNullOrEmpty(primaryButtonPath) ? "Not Bound" : primaryButtonPath;
    }

    public string GetSecondActionBindingPath()
    {
        return string.IsNullOrEmpty(secondaryButtonPath) ? "Not Bound" : secondaryButtonPath;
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
        HoldTime = 0;
        tapDuration = 0;
        firstTapRegistered = false;
        primaryActionBound = false;
        secondaryActionBound = false;
        currentInputMode = InputMode.Uninitialized;
        currentSettingState = SettingState.None;
        CanPerformHoldAction = true;
        buttonDownTimestamp = 0;
    }

    private void OnSceneUnloaded(Scene scene)
    {
        // Remove other event listeners if needed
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

        if (scene.buildIndex == 3 || scene.buildIndex == 4)
        {
            isGameMode = true;
        }
    }

    private void UpdateTutorialText()
    {
        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                break;
            case InputMode.SingleButtonHolding:
                UpdateTutorialTextForSingleButtonHolding();
                break;
            case InputMode.SingleButtonLite:
                UpdateTutorialTextForSingleButtonLite();
                break;
            case InputMode.DualButtonHolding:
                UpdateTutorialTextForDualButtonHolding();
                break;
            case InputMode.DualButtonLite:
                UpdateTutorialTextForDualButtonLite();
                break;
        }
    }

    private void UpdateTutorialTextForSingleButtonHolding()
    {
        tutorialText1.isPrimary = true;
        tutorialText1.NoIcon = false;
        tutorialText1.prefix = "Press";
        tutorialText1.suffix = "to go next";

        tutorialText2.isPrimary = true;
        tutorialText2.NoIcon = false;
        tutorialText2.prefix = "Double click";
        tutorialText2.suffix = "to go back";

        tutorialText3.isPrimary = true;
        tutorialText3.NoIcon = false;
        tutorialText3.prefix = "Hold";
        tutorialText3.suffix = "to confirm";

        TutorialTag(tutorialText1);
        TutorialTag(tutorialText2);
        TutorialTag(tutorialText3);
    }

    private void UpdateTutorialTextForSingleButtonLite()
    {
        tutorialText1.isPrimary = true;
        tutorialText1.NoIcon = false;
        tutorialText1.prefix = "Press";
        tutorialText1.suffix = "to go next";

        tutorialText2.NoIcon = true;
        tutorialText2.prefix = "";
        tutorialText2.suffix = "";

        tutorialText3.isPrimary = true;
        tutorialText3.NoIcon = false;
        tutorialText3.prefix = "Double click";
        tutorialText3.suffix = "to confirm";

        TutorialTag(tutorialText1);
        TutorialTag(tutorialText2);
        TutorialTag(tutorialText3);
    }

    private void UpdateTutorialTextForDualButtonHolding()
    {
        tutorialText1.isPrimary = true;
        tutorialText1.NoIcon = false;
        tutorialText1.prefix = "Press";
        tutorialText1.suffix = "to go next";

        tutorialText2.isPrimary = false;
        tutorialText2.NoIcon = false;
        tutorialText2.prefix = "Press";
        tutorialText2.suffix = "to go back";

        tutorialText3.isPrimary = true;
        tutorialText3.NoIcon = false;
        tutorialText3.prefix = "Hold";
        tutorialText3.suffix = "to confirm";

        TutorialTag(tutorialText1);
        TutorialTag(tutorialText2);
        TutorialTag(tutorialText3);
    }

    private void UpdateTutorialTextForDualButtonLite()
    {
        tutorialText1.isPrimary = true;
        tutorialText1.NoIcon = false;
        tutorialText1.prefix = "Press";
        tutorialText1.suffix = "to go next";

        tutorialText2.NoIcon = true;
        tutorialText2.prefix = "";
        tutorialText2.suffix = "";

        tutorialText3.isPrimary = false;
        tutorialText3.NoIcon = false;
        tutorialText3.prefix = "Press";
        tutorialText3.suffix = "to confirm";

        TutorialTag(tutorialText1);
        TutorialTag(tutorialText2);
        TutorialTag(tutorialText3);
    }

    public static void TutorialTag(DynamicButtonIcon baseButton)
    {
        if (baseButton.isPrimary)
        {
            // baseButton.transform.parent.GetComponent<BaseButton>().tag = baseButton.prefix + DynamicInputManager.instance.primaryButtonPath + " " + baseButton.suffix;
        }
        else
        {
            // baseButton.transform.parent.GetComponent<BaseButton>().tag = baseButton.prefix + DynamicInputManager.instance.secondaryButtonPath + " " + baseButton.suffix;
        }
    }

    public static string ProcessInputPath(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return "";
        }

        bool isRightController = input.ToLower().Contains("oculustouchcontrolleropenxr1");
        bool isLeftController = input.ToLower().Contains("oculustouchcontrolleropenxr");

        int lastSlashIndex = input.LastIndexOf('/');

        if (lastSlashIndex == -1 || lastSlashIndex == input.Length - 1)
        {
            return AddControllerPrefix(input.ToUpper(), isRightController, isLeftController);
        }

        string processedString = input.Substring(lastSlashIndex + 1).ToUpper();
        return AddControllerPrefix(processedString, isRightController, isLeftController);
    }

    private static string AddControllerPrefix(string input, bool isRightController, bool isLeftController)
    {
        if (isRightController)
        {
            return "RIGHT " + input;
        }
        if (isLeftController)
        {
            return "LEFT " + input;
        }
        return input;
    }

    public static string DetectDeviceType(string input)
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
        if (input.ToLower().Contains("oculustouchcontroller"))
        {
            return "Quest";
        }

        return "";
    }

    // Resets interaction flags for a fresh state
    private void ResetInteractionFlags()
    {
        isDoubleClick = false;
        isOneClick = false;
        isPrimaryPressed = false;
        isSecondaryPressed = false;
        timePressed = 0;
    }
}
