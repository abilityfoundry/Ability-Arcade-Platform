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
   // public Transform playerOrigin;

    [SerializeField]
    public InputMode currentInputMode = InputMode.Uninitialized;
    [SerializeField]
    public SettingState currentSettingState = SettingState.None;


    public Animator FrogAnimator;

    private float buttonDownTimestamp;
    private float firstButtonUpTimestamp;
    private float secondButtonDownTimestamp;
    private bool firstTapRegistered = false;
    //  public Button PressButton, HoldButton, DoubleTapButton;



    bool isPrimaryPressed = false;
    bool isSecondaryPressed = false;
    //  bool isSecondPressed = false;
    public static bool firstPress = true;
    bool isOneClick = false;
    bool isDoubleClick = false;
    bool isSecondaryOneClick = false;



    public enum SettingState
    {
        None,
        SettingHoldingTime,
        SettingTapDuration,
        WaitingSecondButton,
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

            // Debug.Log("k k");
        }
        else if (instance != this)
        {
            Destroy(this.gameObject);
        }


        // 一开始只添加PrimaryAction的监听器
        //  controls.DynamicControls.PrimaryAction.performed += OnPrimaryPressed;
        // controls.DynamicControls.PrimaryAction.canceled += OnPrimaryReleased;

    }

    private void Start()
    {
        // xROrigin.MoveCameraToWorldLocation(playerOrigin.position);
        //   xROrigin.MatchOriginUpCameraForward(playerOrigin.up, playerOrigin.forward);
        GameManager.AddOffset();//

        GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();

    }
    private void OnEnable()
    {

        //controls.DynamicControls.PrimaryAction.Disable();
        controls.DynamicControls.PrimaryAction.Enable();
        controls.DynamicControls.SecondaryAction.Disable();
        /*  onAnyButtonPressSubscription = InputSystem.onAnyButtonPress
           .Call(ctrl => ButtonPressed(ctrl));
         */
    }

    private void ButtonPressed(InputControl ctrl)
    {


        //        Debug.Log($"Button {ctrl.path} was pressed");
        if (!primaryActionBound && currentSettingState == SettingState.None)
        {
            //要求玩家按下一个按键 绑定按键
            string pressedButtonPath = ctrl.path;
            Debug.Log("Primary action triggered by: " + pressedButtonPath);
            HandlePrimaryButtonBind(pressedButtonPath);
            primaryActionBound = true; // 设置一个标志，表示PrimaryAction已经被绑定
                                       //  onAnyButtonPressSubscription?.Dispose();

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
        //        Debug.Log(firstPress);
        // Debug.Log(firstTapRegistered);
        // Debug.Log(isPrimaryPressed);
        //        Debug.Log("持续更新当前按钮"+GameManager.currentButton);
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
                //                Debug.Log("设置按下时间" + Time.time + "" + buttonDownTimestamp);

            } // 不进行任何操作

        }


    }

    private void OnPrimaryPressed(InputAction.CallbackContext context)
    {
        if (isAnimating) return;
        if (!primaryActionBound && currentSettingState == SettingState.None)
        {
            //要求玩家按下一个按键 绑定按键
            string pressedButtonPath = context.control.path;
            Debug.Log("Primary action triggered by: " + pressedButtonPath);
            HandlePrimaryButtonBind(pressedButtonPath);
            primaryActionBound = true; // 设置一个标志，表示PrimaryAction已经被绑定
                                       //  onAnyButtonPressSubscription?.Dispose();

            return;
        }

        if (currentSettingState == SettingState.SettingHoldingTime)
        {

            buttonDownTimestamp = Time.time;
            GameObject.Find("HoldButton").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
            //需要显示已经完成。

//           Debug.Log("开始按下时间" + buttonDownTimestamp);
        }

        else if (currentSettingState == SettingState.SettingTapDuration)
        {
            if (!firstTapRegistered)
            {
                firstTapRegistered = true;
            }
            else
            {
                // 记录第二次按键按下的时间戳
                secondButtonDownTimestamp = Time.time;

                // 计算并设置tapDuration
                tapDuration = secondButtonDownTimestamp - firstButtonUpTimestamp;

                // 结束设置并开始绑定第二个按键
                currentSettingState = SettingState.WaitingSecondButton;
//               Debug.Log("等待输入第二按钮");
                //firstTapRegistered = false;
                GameObject.Find("DoubleTapButton").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
                // currentInputMode = InputMode.SingleButton;
                //  onAnyButtonPressSubscription = InputSystem.onAnyButtonPress
                // .Call(ctrl => ButtonPressed(ctrl));
                controls.DynamicControls.SecondaryAction.Enable();
                controls.DynamicControls.SecondaryAction.performed += OnSecondaryPressed;
                controls.DynamicControls.SecondaryAction.canceled += OnSecondaryReleased;
            //    Debug.Log("允许检测第二个输入");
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
        isPrimaryPressed = false;// Debug.Log("松开按键"+ currentSettingState);

        if (currentSettingState == SettingState.None)
        {

            GameObject.Find("PressButton").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
            FrogAnimator.Play("wave");
            currentSettingState = SettingState.SettingHoldingTime;
            return;
        }
        else if (currentSettingState == SettingState.SettingHoldingTime)
        {

            // 计算并设置hold time
            HoldTime = ((Time.time - buttonDownTimestamp) < 0.8f) ? (Time.time - buttonDownTimestamp) : 0.8f;
            GameObject.Find("HoldButton").GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().Play("ButtonChargeFinish");
            GameObject.Find("HoldButton").GetComponent<Button>().onClick.Invoke();
//            Debug.Log("结束时间" + Time.time + "按下时间" + buttonDownTimestamp);
            // 开始设置tapDuration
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
            // Debug.Log("现在开始等待");
            return;


        }
        else if (currentSettingState == SettingState.SettingTapDuration)
        {
            // 记录第一次按键松开的时间戳
            firstButtonUpTimestamp = Time.time;
            //Debug.Log("简单记录一下第一次的时间戳");
        }
        else if (currentSettingState == SettingState.WaitingSecondButton)
        {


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
        //        Debug.Log("已经检测到第二输入"+testTimes);

        HandleSecondaryButtonPressed();

    }

    private void OnSecondaryReleased(InputAction.CallbackContext context)
    {
        if (isAnimating) return;
        string pressedButtonPath = context.control.path;
        if (!secondaryActionBound && currentSettingState == SettingState.WaitingSecondButton)
        {


            HandleSecondaryButtonBind(pressedButtonPath);
            secondaryActionBound = true; // 设置一个标志，表示SecondaryAction已经被绑定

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
                GameObject.Find("Skip").GetComponent<BaseButton>().HoldIndicator.SetActive(true);
                Debug.Log("开始检测额外设备");
                controls.DynamicControls.AdditionalAction.Enable();
                controls.DynamicControls.AdditionalAction.performed += OnAdditionalPressed;
                controls.DynamicControls.AdditionalAction.canceled += OnAdditionalReleased;
                Debug.Log("切换场景之前的状态为：" + currentSettingState);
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
//                Debug.Log("开始检测额外设备");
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
            //            Debug.Log("单一按键操作");
            return;
        }

        switch (currentInputMode)
        {
            case InputMode.Uninitialized:
                // 不进行任何操作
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
            //    GameManager.currentButton.GetComponent<BaseButton>().AnimateButtonUp();// 单按键模式的输入处理逻辑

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
                MoveLast();//双击下一个
                isSecondaryOneClick = false;
                isOneClick = false;
            }



        }
    }
    private void dualButtonLiteUpdate()
    {
        if (isPrimaryPressed)
        {
            // timePressed += Time.deltaTime;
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
            if (currentSettingState == SettingState.WaitingSecondButton)
            {
                currentSettingState = SettingState.Finished;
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
//        Debug.Log("选择");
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
//            Debug.Log("选择");
            isPrimaryPressed = false;
            if (GameManager.currentButton.GetComponent<BaseButton>())
            {
                Debug.Log(GameManager.currentButton.name);
                GameManager.currentButton.GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().enabled = true;
                GameManager.currentButton.GetComponent<BaseButton>().HoldIndicator.GetComponent<Animator>().Play("ButtonSelected");
                //  GameManager.currentButton.GetComponent<Button>().onClick.Invoke();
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
//            Debug.Log("测试移动完成");
        }
    }

    public string GetPrimaryActionBindingPath()
    {
        // 如果primaryButtonPath为空，返回"Not Bound"
        if (string.IsNullOrEmpty(primaryButtonPath))
        {
            return "Not Bound";
        }
        return primaryButtonPath;
    }
    public string GetSecondActionBindingPath()
    {
        // 如果secondButtonPath为空，返回"Not Bound"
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


        // controls.DynamicControls.PrimaryAction.performed -= OnPrimaryPressed;
        // controls.DynamicControls.PrimaryAction.canceled -= OnPrimaryReleased;

        controls.DynamicControls.SecondaryAction.performed -= OnSecondaryPressed;
        controls.DynamicControls.SecondaryAction.canceled -= OnSecondaryReleased;
        controls.DynamicControls.PrimaryAction.Disable();

        // 清除所有绑定重写
        controls.DynamicControls.PrimaryAction.RemoveAllBindingOverrides();

        controls.DynamicControls.PrimaryAction.Enable();
        // 清除所有绑定重写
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
    }
    private void OnSceneUnloaded(Scene scene)
    {

        // 移除其他事件监听器...
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {

        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        // 检查是否是你的绑定场景
        if (scene.name == "Calibration") // 替换为你的绑定场景的名称
        {
            Debug.Log("重置绑定按键");
            ResetToDefaultBindings();
            FrogAnimator = GameObject.Find("Frog").GetComponent<Animator>();
            // controls.DynamicControls.PrimaryAction.performed += OnPrimaryPressed;
            // controls.DynamicControls.PrimaryAction.canceled += OnPrimaryReleased;
        }
        if (scene.buildIndex == 3)
        {
            isGameMode = true;

        }
        if (scene.buildIndex == 4)
        {
            isGameMode = true;

        }
      //  Debug.Log("加载新场景");
        GameManager.ResetOrigin();
    }


    private void UpdateTutorialText()
    {
//        Debug.Log("开始更新" + tutorialText1.prefix);
      //  Debug.Log("开始更新2" + tutorialText2.prefix);
//Debug.Log("开始更新3" + tutorialText3.prefix);
        switch (currentInputMode)
        {

            case InputMode.Uninitialized:
                // 不进行任何操作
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
                //                tutorialText2.tag = tutorialText2.prefix + DynamicInputManager.instance.primaryButtonPath + tutorialText2.suffix;


                tutorialText3.isPrimary = true;
                tutorialText1.NoIcon = false;
                tutorialText3.prefix = "Hold";
                tutorialText3.suffix = "to confirm";

                TutorialTag(tutorialText1);
                TutorialTag(tutorialText2);
                TutorialTag(tutorialText3);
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

                TutorialTag(tutorialText1);
                TutorialTag(tutorialText2);
                TutorialTag(tutorialText3);
                break;
            case InputMode.DualButtonHolding:
                // 双按键模式的输入处理逻辑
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

                TutorialTag(tutorialText1);
                TutorialTag(tutorialText2);
                TutorialTag(tutorialText3);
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
                TutorialTag(tutorialText1);
                TutorialTag(tutorialText2);
                TutorialTag(tutorialText3);
                break;
        }

    }
    public static void TutorialTag(DynamicButtonIcon BaseButton)
    {
        if (BaseButton.isPrimary)
        {
            //  BaseButton.transform.parent.GetComponent<BaseButton>().tag = BaseButton.prefix + DynamicInputManager.instance.primaryButtonPath + " "+BaseButton.suffix;

        }
        else
        {
            //  BaseButton.transform.parent.GetComponent<BaseButton>().tag = BaseButton.prefix + DynamicInputManager.instance.secondaryButtonPath + " "+BaseButton.suffix;

        }

    }
    public static string ProcessInputPath(string input)
    {
        // 检查输入字符串是否为空
        if (string.IsNullOrEmpty(input))
        {
            return "";
        }

        // 检测特殊字符串，不区分大小写
        bool isRightController = input.ToLower().Contains("oculustouchcontrolleropenxr1");
        bool isLeftController = input.ToLower().Contains("oculustouchcontrolleropenxr");

        // 查找第一个“/”的位置
        int firstSlashIndex = input.IndexOf('/');

        // 如果第一个斜杠不存在，直接返回
        if (firstSlashIndex == -1)
        {
            if (isRightController)
                return "RIGHT" + input.ToUpper();
            else if (isLeftController)
                return "LEFT" + input.ToUpper();
            else
                return input.ToUpper();
        }

        // 查找第二个“/”的位置
        int secondSlashIndex = input.IndexOf('/', firstSlashIndex + 1);

        // 如果第二个斜杠不存在，处理第一个斜杠之后的内容
        if (secondSlashIndex == -1)
        {
            secondSlashIndex = firstSlashIndex;
        }

        // 提取第二个“/”之后的子字符串，并转换为大写
        string processedString = input.Substring(secondSlashIndex + 1).ToUpper();

        // 根据检测结果添加前缀的大写形式
        if (isRightController)
            processedString = "RIGHT" + processedString;
        else if (isLeftController)
            processedString = "LEFT" + processedString;

        return processedString;
    }


    public static string DetectDeviceType(string input)
    {
        // 检查输入字符串是否为空
        if (string.IsNullOrEmpty(input))
        {
            return "";
        }

        // 检测特定关键字，不区分大小写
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
       
        // 如果未检测到任何关键字，默认返回空字符串
        return "";
    }

}