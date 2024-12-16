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

//using static UnityEditor.Timeline.TimelinePlaybackControls;
//using static Unity.Tutorials.Core.Editor.TutorialWelcomePage;

public class DynamicInputManager : MonoBehaviour
{
    public static DynamicInputManager instance;
    public bool isAnimating = false;

    private int testTimes = 0;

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
    public static bool isGameMode = false;
    public static bool isOneTapMode = false;
    public static bool isQuickResponseMode = false;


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


    public Animator FrogAnimator;

    private float buttonDownTimestamp;
    private float firstButtonUpTimestamp;
    private float secondButtonDownTimestamp;
    private bool firstTapRegistered = false;
    private bool isSecondHoldAttemp = false;
    private bool oneButtonConfirm = false;



    bool isPrimaryPressed = false;
    bool isSecondaryPressed = false;
    
    public static bool firstPress = true;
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

    public DynamicButtonIcon ConfirmOneButtonText, tutorialText1, tutorialText2, tutorialText3;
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

            // Debug.Log("k k");
        }
        else if (instance != this)
        {
            Destroy(this.gameObject);
        }


    }

    private void Start()
    {   
        GameManager.AddOffset();//


    }
    private void OnEnable()
    {

        
        controls.DynamicControls.PrimaryAction.Enable();
        controls.DynamicControls.SecondaryAction.Disable();
      
    }

  /*  private void ButtonPressed(InputControl ctrl)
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
            // controls.DynamicControls.SecondaryAction.RemoveAllBindingOverrides();
            controls.DynamicControls.SecondaryAction.AddBinding(ctrl.path);
            controls.DynamicControls.SecondaryAction.Enable();
        }

    }
  */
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
                    // 双按键模式的输入处理逻辑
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
            if (currentSettingState == SettingState.SecondButtonOrHold)
            {
                if (Time.time - buttonDownTimestamp > 1.5f && buttonDownTimestamp != 0)
                {
                    oneButtonConfirm = true;
                    Debug.Log(Time.time - buttonDownTimestamp);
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
            GameObject.Find("HoldButton").GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().Play("ButtonCharge");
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
                else {
                    currentSettingState = SettingState.SecondButtonOrDoubleClick;
                    ConfirmOneButtonText.prefix = "2.Double Click";
                }
                GameObject.Find("DoubleTapButton").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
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

            GameObject.Find("PressButton").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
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
                    Debug.Log("HoldingFirstAttempFail");
                    GameObject.Find("HoldButton").GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().Play("New State");
                    GameObject.Find("HoldButton").GetComponent<BaseButton>().txt.color = Color.red;
                    buttonDownTimestamp = 0;
                    return;
                }  
                else {
                    CanPerformHoldAction = false;
                }
            }
            else
            {
                CanPerformHoldAction = true;
            }
            GameObject.Find("HoldButton").GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().Play("ButtonChargeFinish");
            GameObject.Find("HoldButton").GetComponent<Button>().onClick.Invoke();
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
            if (ProcessInputPath(pressedButtonPath) == primaryButtonPath)
            {
            buttonDownTimestamp = Time.time;
            GameObject.Find("Skip").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
            GameObject.Find("Skip").GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().Play("ButtonCharge");
            return;
        }
        }
        if (isAnimating) return;
        testTimes++;
        HandleSecondaryButtonPressed();

    }

    private void OnSecondaryReleased(InputAction.CallbackContext context)
    {
       
        if (isAnimating) return;
        
        if (!secondaryActionBound)
        {
        
            string pressedButtonPath = context.control.path;
            if (ProcessInputPath(pressedButtonPath) == primaryButtonPath)
            {
               
                if (currentSettingState == SettingState.SecondButtonOrDoubleClick)
                {

                    if (!firstTapRegistered)
                    {
                        firstTapRegistered = true;
                        return;
                    }
                    else {
                        
                        oneButtonConfirm = true;
                    }

                }
                if (currentSettingState == SettingState.SecondButtonOrHold)
                {
                  
                    if (!oneButtonConfirm)
                    {
                        Debug.Log("releaseSecondary");
                        buttonDownTimestamp = 0;
                        Debug.Log("打断");
                        GameObject.Find("Skip").GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().StopPlayback();
                        GameObject.Find("Skip").GetComponent<BaseButton>().HoldIndicator.SetActive(false);
                        return;
                    }
                  
                }
            }
            HandleSecondaryButtonBind(pressedButtonPath);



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
                isDoubleClick = false;
                isOneClick = false;
                isPrimaryPressed = false;
                isSecondaryPressed = false;
                timePressed = 0;
                GameObject.Find("Skip").GetComponent<BaseButton>().childrenPanel.SetActive(true);
                GameObject.Find("AnotherButton").GetComponent<BaseButton>().childrenPanel.SetActive(true);
                UpdateTutorialText();
                GameObject.Find("AnotherButton").GetComponent<BaseButton>().childrenPanel.GetComponent<ReadTutorial>().SetText();
                GameObject.Find("Skip").GetComponent<BaseButton>().childrenPanel.SetActive(false);
                GameObject.Find("AnotherButton").GetComponent<BaseButton>().childrenPanel.SetActive(false);
               
                GameObject.Find("Skip").GetComponent<Button>().onClick.Invoke();
                controls.DynamicControls.AdditionalAction.Enable();
                controls.DynamicControls.AdditionalAction.performed += OnAdditionalPressed;
                controls.DynamicControls.AdditionalAction.canceled += OnAdditionalReleased;
               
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
                isDoubleClick = false;
                isOneClick = false;
                isPrimaryPressed = false;
                isSecondaryPressed = false;
                timePressed = 0;
                GameObject.Find("Skip").GetComponent<BaseButton>().childrenPanel.SetActive(true);
                GameObject.Find("AnotherButton").GetComponent<BaseButton>().childrenPanel.SetActive(true);
                UpdateTutorialText();
                GameObject.Find("AnotherButton").GetComponent<BaseButton>().childrenPanel.GetComponent<ReadTutorial>().SetText();
                GameObject.Find("Skip").GetComponent<BaseButton>().childrenPanel.SetActive(false);
                GameObject.Find("AnotherButton").GetComponent<BaseButton>().childrenPanel.SetActive(false);
                GameObject.Find("AnotherButton").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
                controls.DynamicControls.AdditionalAction.Enable();
                controls.DynamicControls.AdditionalAction.performed += OnAdditionalPressed;
                controls.DynamicControls.AdditionalAction.canceled += OnAdditionalReleased;
            }
            isTutorialMove = true;

        }
        HandleSecondaryButtonReleased();

    }
    private void OnAdditionalPressed(InputAction.CallbackContext context) {
        if (context.control.path == rawPrimaryButtonPath || context.control.path == rawSecondaryButtonPath)
        {
            return;
        }
        else {
            Debug.Log("额外按键 按下" + context.control.path);
            if (context.control.path.Contains("dpad/right")) {
                Debug.Log("额外按键 按下" +"右");

            }
             else if (context.control.path.Contains("dpad/left"))
            {
                Debug.Log("额外按键 按下" + "左");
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
            Debug.Log("额外按键 抬起" + context.control.path);
            if (context.control.path.Contains("dpad/right"))
            {
                Debug.Log("额外按键 抬起" + "右");
                MoveNext();
                isOneClick = false;
                isDoubleClick = false;

            }
            else if (context.control.path.Contains("dpad/left"))
            {
                Debug.Log("额外按键 抬起" + "左");
                MoveLast();
                isOneClick = false;
                isDoubleClick = false;
            }
        }
    

    }
    private void HandlePrimaryButtonBind(string buttonPath)
    {

        controls.DynamicControls.PrimaryAction.Disable();
        controls.DynamicControls.PrimaryAction.RemoveAllBindingOverrides();
        controls.DynamicControls.PrimaryAction.ApplyBindingOverride(buttonPath);
        controls.DynamicControls.PrimaryAction.Enable();

        Debug.Log("Primary action binded: " + buttonPath);
        rawPrimaryButtonPath = buttonPath;
        primaryButtonPath = ProcessInputPath(buttonPath);
        primaryDevice = DetectDeviceType(buttonPath);
        Debug.Log("primary Device is " + primaryDevice);
        // primaryButtonPath = buttonPath;
    }
    private void HandleSecondaryButtonBind(string buttonPath)
    {
        rawSecondaryButtonPath = buttonPath;
        secondaryButtonPath = ProcessInputPath(buttonPath);
        secondaryDevice = DetectDeviceType(buttonPath);
        Debug.Log("secondary Device is " + primaryDevice);
        //secondaryButtonPath = buttonPath;
        controls.DynamicControls.SecondaryAction.RemoveAllBindingOverrides();
        controls.DynamicControls.SecondaryAction.ApplyBindingOverride(buttonPath);
        //Debug.Log(secondaryButtonPath+" VS " + primaryButtonPath);
        secondaryActionBound = true;


    }
    //----SingleButton----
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
                if (isDoubleClick)
                {
                    return;
                }
                if (!firstPress & timeReleased < tapDuration && !isQuickResponseMode)
                {
                    isDoubleClick = true;
                    isOneClick = false;
                }
                break;
            case InputMode.SingleButtonLite:


                if (isDoubleClick)
                {

                    return;
                }

                if (!firstPress & timeReleased < tapDuration & !isQuickResponseMode)
                {
                    GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonDown();
                    Debug.Log("双击按下" + timeReleased + "+" + tapDuration + "+" + firstPress);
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
        if (!isGameMode)
        {

        }
        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                // 不进行任何操作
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
                    isDoubleClick = false;
                    isOneClick = false;
                    timePressed = 0;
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
                    isDoubleClick = false;
                    isOneClick = false;
                    timePressed = 0;
                }

                break;
            case InputMode.DualButtonLite:
                // 双按键模式的输入处理逻辑

                break;

        }



    }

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

                if (isOneClick)
                {
                    MoveNext();
                    isOneClick = false;
                    isDoubleClick = false;

                }
                else if (isDoubleClick)
                {
                    MoveLast();//双击下一个
                    isDoubleClick = false;
                    isOneClick = false;
                }



            }
        }
        else
        {
            if (!isPrimaryPressed)
            {

                if (isOneClick)
                {
                    MoveNext();
                    isOneClick = false;
                    isDoubleClick = false;

                }
                else if (isDoubleClick)
                {
                    MoveLast();//双击下一个
                    isDoubleClick = false;
                    isOneClick = false;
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
                MoveNext();
                isOneClick = false;
                isDoubleClick = false;

            }
            else if (isDoubleClick && !isTutorialMove)
            {
                SelectButton();//双击确认
                isDoubleClick = false;
                isOneClick = false;
            }

        }



    }
    //----SingleButton----



    //----DualButton----


    private void HandleSecondaryButtonPressed()
    {

        isSecondaryPressed = true;
        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                // 不进行任何操作
                break;

            case InputMode.SingleButtonHolding:
                // 不进行任何操作

                break;
            case InputMode.SingleButtonLite:
                // 不进行任何操作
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
                // 不进行任何操作
                break;

            case InputMode.SingleButtonHolding:
                // 不进行任何操作

                break;
            case InputMode.SingleButtonLite:
                // 不进行任何操作
                break;
            case InputMode.DualButtonHolding:

                break;
            case InputMode.DualButtonLite:
                if (!isTutorialMove)
                    GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonUp();
                break;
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

            if (isOneClick)
            {
                MoveNext();
                isOneClick = false;
                isSecondaryOneClick = false;
            }
            else if (isSecondaryOneClick)
            {
                MoveLast();
                isSecondaryOneClick = false;
                isOneClick = false;
            }
        }
    }
    private void dualButtonLiteUpdate()
    {
        if (isPrimaryPressed)
        {
          
        }
        else
        {
            timeReleased += Time.deltaTime;
        }
        if (!isPrimaryPressed)
        {

            if (isOneClick)
            {
                MoveNext();
                isOneClick = false;
                isSecondaryOneClick = false;
            }
            else if (isSecondaryOneClick && !isSecondaryPressed && !isTutorialMove)
            {
                SelectButton();
                isSecondaryOneClick = false;
                isOneClick = false;
            }



        }
    }
    //----DualButton----

    public void MoveNext()
    {
        if (isGameMode)
        {

            GameManager.currentItem.GetComponent<GameItems>().GoNext();
            return;
        }
        else
        {
            if (currentSettingState == SettingState.SecondButtonOrHold||currentSettingState==SettingState.SecondButtonOrDoubleClick)
            {
               
                return;
            }
//            Debug.Log("从" + GameManager.currentButton + "进入下一个");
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
                Debug.Log(GameManager.currentButton.name);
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
                // 不进行任何操作
                break;

            case InputMode.SingleButtonHolding:
                if (moveNextFinished && moveLastFinished)
                {
                    isTutorialMove = false;
                }// 不进行任何操作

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
        }
    }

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
      
        if (string.IsNullOrEmpty(secondaryButtonPath))
        {
            return "Not Bound";
        }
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
    private void OnSceneUnloaded(Scene scene)
    {

      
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
        if (scene.buildIndex == 3)
        {
            isGameMode = true;

        }
        if (scene.buildIndex == 4)
        {
            isGameMode = true;

        }

        GameManager.ResetOrigin();
    }


    private void UpdateTutorialText()
    {

        switch (currentInputMode)
        {

            case InputMode.Uninitialized:
              
                break;

            case InputMode.SingleButtonHolding:

                tutorialText1.isPrimary = true;
                tutorialText1.NoIcon = false;
                tutorialText1.prefix = "Press";
                tutorialText1.suffix = "to go next";

                tutorialText2.isPrimary = true;
                tutorialText1.NoIcon = false;
                tutorialText2.prefix = "Double click";
                tutorialText2.suffix = "to go back";


                tutorialText3.isPrimary = true;
                tutorialText1.NoIcon = false;
                tutorialText3.prefix = "Hold";
                tutorialText3.suffix = "to confirm";

            
                break;
            case InputMode.SingleButtonLite:

                tutorialText1.isPrimary = true;
                tutorialText1.NoIcon = false;
                tutorialText1.prefix = "Press";
                tutorialText1.suffix = "to go next";

                tutorialText2.NoIcon = true;
                tutorialText2.prefix = "";
                tutorialText2.suffix = "";

                tutorialText3.isPrimary = true;
                tutorialText1.NoIcon = false;
                tutorialText3.prefix = "Double click";
                tutorialText3.suffix = "to confirm" + "\n";

              
                break;
            case InputMode.DualButtonHolding:
          
                tutorialText1.isPrimary = true;
                tutorialText1.NoIcon = false;
                tutorialText1.prefix = "Press";
                tutorialText1.suffix = "to go next";

                tutorialText2.isPrimary = false;
                tutorialText1.NoIcon = false;
                tutorialText2.prefix = "Press";
                tutorialText2.suffix = "to go back";


                tutorialText3.isPrimary = true;
                tutorialText1.NoIcon = false;
                tutorialText3.prefix = "Hold";
                tutorialText3.suffix = "to confirm" + "\n";

              
                break;
            case InputMode.DualButtonLite:
                tutorialText1.isPrimary = true;
                tutorialText1.NoIcon = false;
                tutorialText1.prefix = "Press";
                tutorialText1.suffix = "to go next";

                tutorialText2.NoIcon = true;
                tutorialText2.prefix = "";
                tutorialText2.suffix = "";

                tutorialText3.isPrimary = false;
                tutorialText1.NoIcon = false;
                tutorialText3.prefix = "Press ";
                tutorialText3.suffix = "to confirm" + "\n";
              
                break;
        }

    }

    private static string ProcessInputPath(string input)
    {
  
        if (string.IsNullOrEmpty(input))
        {
            return "";
        }

        bool isRightController = input.ToLower().Contains("oculustouchcontrolleropenxr1");
        bool isLeftController = input.ToLower().Contains("oculustouchcontrolleropenxr");

        
        int firstSlashIndex = input.IndexOf('/');

        if (firstSlashIndex == -1)
        {
            if (isRightController)
                return "RIGHT" + input.ToUpper();
            else if (isLeftController)
                return "LEFT" + input.ToUpper();
            else
                return input.ToUpper();
        }

     
        int secondSlashIndex = input.IndexOf('/', firstSlashIndex + 1);

       
        if (secondSlashIndex == -1)
        {
            secondSlashIndex = firstSlashIndex;
        }

    
        string processedString = input.Substring(secondSlashIndex + 1).ToUpper();

      
        if (isRightController)
            processedString = "RIGHT" + processedString;
        else if (isLeftController)
            processedString = "LEFT" + processedString;

        return processedString;
    }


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
        if (input.ToLower().Contains("oculustouchcontroller"))
        {
            return "Quest";
        }
        if (input.ToLower().Contains("switchpro"))
        {
            return "Switch";
        }
        if (input.ToLower().Contains("dualsense"))
        {
            return "PS5";
        }
        if (input.ToLower().Contains("playstation"))
        {
            return "PS5";
        }
       
  
        return "";
    }

}