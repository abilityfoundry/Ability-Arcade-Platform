using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Unity.XR.CoreUtils;

/// <summary>
/// World-space calibration HUD: frog, hold rings and tutorial copy listen to
/// <see cref="BindingCalibrator"/> instead of owning the device state machine.
/// </summary>
public class CalibrationBindingAgent : MonoBehaviour
{
    public static CalibrationBindingAgent Instance { get; private set; }

    [Header("Scene Refs")]
    [SerializeField] private BindingCalibrator calibrator;
    [SerializeField] private XROrigin xrOrigin;
    [SerializeField] private Animator frogAnimator;
    [SerializeField] private DynamicButtonIcon confirmText;
    [SerializeField] public DynamicButtonIcon tutorialText1;
    [SerializeField] public DynamicButtonIcon tutorialText2;
    [SerializeField] public DynamicButtonIcon tutorialText3;

    private DynamicButtonIcon holdPrompt;
    private DynamicButtonIcon doubleTapPrompt;
    private DynamicButtonIcon anotherPrompt;
    private Coroutine panelAdvance;

    private void Awake()
    {
        Instance = this;
        if (calibrator == null)
        {
            calibrator = GetComponent<BindingCalibrator>() ?? FindObjectOfType<BindingCalibrator>();
        }
        if (xrOrigin != null)
        {
            GameManager.xrOriginTransform = xrOrigin.transform;
        }

        // Scene onClick is ChangePanel. A leftover press must not click the next
        // step button (DoubleTap → Another). Advancing is the checkmark coroutine.
        string[] visualButtons = { "PressButton", "HoldButton", "DoubleTapButton", "AnotherButton" };
        for (int i = 0; i < visualButtons.Length; i++)
        {
            Button uiButton = GetBaseButton(visualButtons[i])?.GetComponent<Button>();
            if (uiButton != null)
            {
                uiButton.onClick = new Button.ButtonClickedEvent();
            }
        }
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private System.Collections.IEnumerator Start()
    {
        yield return XogoCopy.WhenReady();
        ApplyCalibrationCopy();
        AnnounceFirstPrompt();
    }

    // The first panel gets focus from the EventSystem, not from ChangePanel, so
    // nothing announced it. Realtime speech only speaks on explicit requests.
    private void AnnounceFirstPrompt()
    {
        if (calibrator == null || calibrator.CurrentSettingState != BindingCalibrator.SettingState.None)
        {
            return;
        }
        BaseButton pressButton = GetBaseButton("PressButton");
        if (pressButton == null || !pressButton.gameObject.activeInHierarchy)
        {
            return;
        }
        GameManager.currentButton = pressButton.gameObject;
        Narration.SpeakCurrentButton();
    }

    private void OnEnable()
    {
        if (calibrator == null)
        {
            return;
        }
        calibrator.StateChanged += HandleStateChanged;
        calibrator.HoldProgressChanged += HandleHoldProgress;
        calibrator.HoldAttemptTooShort += HandleHoldTooShort;
        calibrator.BindingCompleted += HandleBindingCompleted;
        calibrator.PrimaryButtonBound += HandlePrimaryBound;
        XogoLocale.Changed += ApplyCalibrationCopy;
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= ApplyCalibrationCopy;
        if (panelAdvance != null)
        {
            StopCoroutine(panelAdvance);
            panelAdvance = null;
        }
        GetBaseButton("PressButton")?.CancelCharge();
        GetBaseButton("HoldButton")?.CancelCharge();
        GetBaseButton("DoubleTapButton")?.CancelCharge();
        GetBaseButton("Skip")?.CancelCharge();
        if (calibrator == null)
        {
            return;
        }
        calibrator.StateChanged -= HandleStateChanged;
        calibrator.HoldProgressChanged -= HandleHoldProgress;
        calibrator.HoldAttemptTooShort -= HandleHoldTooShort;
        calibrator.BindingCompleted -= HandleBindingCompleted;
        calibrator.PrimaryButtonBound -= HandlePrimaryBound;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void HandlePrimaryBound()
    {
        frogAnimator?.Play("wave");
    }

    private void HandleStateChanged(BindingCalibrator.SettingState state)
    {
        ApplyCalibrationCopy();
        switch (state)
        {
            case BindingCalibrator.SettingState.SettingHoldingTime:
                // Checkmark the finished step only. Do not turn on the next page's
                // HoldIndicator — that is the double-tap checkmark showing too early.
                GetBaseButton("PressButton")?.PlayHoldFinish();
                GoToNextPanel("PressButton");
                break;
            case BindingCalibrator.SettingState.SettingTapDuration:
                GetBaseButton("HoldButton")?.PlayHoldFinish();
                frogAnimator?.Play("backflip");
                GoToNextPanel("HoldButton");
                break;
            case BindingCalibrator.SettingState.SecondButtonOrHold:
            case BindingCalibrator.SettingState.SecondButtonOrDoubleClick:
                GetBaseButton("DoubleTapButton")?.PlayHoldFinish();
                frogAnimator?.Play("Dance");
                GoToNextPanel("DoubleTapButton");
                break;
        }
    }

    private void HandleHoldProgress(float progress)
    {
        InputProfile.timePressed = InputProfile.EffectiveHoldTime * Mathf.Clamp01(progress);
        var state = calibrator != null
            ? calibrator.CurrentSettingState
            : BindingCalibrator.SettingState.None;

        if (state == BindingCalibrator.SettingState.SettingHoldingTime)
        {
            GetBaseButton("HoldButton")?.SetChargeProgress(progress);
            if (calibrator != null && calibrator.ShouldShowReleaseHint)
            {
                GetBaseButton("HoldButton")?.BonusElement?.SetActive(true);
            }
            return;
        }

        if (state == BindingCalibrator.SettingState.SecondButtonOrHold)
        {
            GetBaseButton("Skip")?.SetChargeProgress(progress);
        }
    }

    private void HandleHoldTooShort()
    {
        var holdButton = GetBaseButton("HoldButton");
        holdButton?.CancelCharge();
        if (holdButton != null)
        {
            holdButton.tag = XogoCopy.Get(XogoCopy.Key.HoldRetry);
            if (holdButton.txt != null)
            {
                holdButton.txt.color = Color.red;
            }
        }
        InputProfile.timePressed = 0f;
    }

    private void HandleBindingCompleted(BindingCalibrator.InputMode mode)
    {
        InputProfile.timePressed = 0f;
        InputProfile.isTutorialMove = true;
        InputProfile.moveNextFinished = false;
        InputProfile.moveLastFinished = false;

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

        bool single = mode == BindingCalibrator.InputMode.SingleButtonHolding ||
                      mode == BindingCalibrator.InputMode.SingleButtonLite;
        if (single)
        {
            skipButton?.GetComponent<Button>()?.onClick.Invoke();
        }
        else
        {
            anotherButton?.PlayHoldFinish();
            GoToNextPanel("AnotherButton");
        }

        StartCoroutine(HandOffAfterRelease());
    }

    private System.Collections.IEnumerator HandOffAfterRelease()
    {
        string path = calibrator != null ? calibrator.PrimaryBindingPath : "";
        while ((!string.IsNullOrEmpty(path) && UniversalInput.IsControlPressed(path)) ||
               panelAdvance != null)
        {
            yield return null;
        }
        yield return null;
        calibrator?.HandOffToRouter();
        InputProfile.currentGameInputMode = InputProfile.GameInputMode.None;
        InputRuntime.Ensure()?.Router?.RefreshFromProfile();
    }

    private void ApplyCalibrationCopy()
    {
        ResolveCalibrationPrompts();
        var state = calibrator != null
            ? calibrator.CurrentSettingState
            : BindingCalibrator.SettingState.None;
        switch (state)
        {
            case BindingCalibrator.SettingState.None:
                ApplyButtonNarration("PressButton", XogoCopy.Key.PressAny);
                break;
            case BindingCalibrator.SettingState.SettingHoldingTime:
                ConfigureIcon(holdPrompt, XogoCopy.Get(XogoCopy.Key.HoldPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.HoldSuffix));
                break;
            case BindingCalibrator.SettingState.SettingTapDuration:
                ConfigureIcon(doubleTapPrompt, XogoCopy.Get(XogoCopy.Key.DoubleTapPrefix), true, false, "");
                break;
            case BindingCalibrator.SettingState.SecondButtonOrHold:
                ConfigureIcon(anotherPrompt, XogoCopy.Get(XogoCopy.Key.AnotherButton), true, true, "");
                ConfigureIcon(confirmText, XogoCopy.Get(XogoCopy.Key.SkipHoldPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.SkipHoldSuffix));
                ApplyButtonNarration("AnotherButton", "calibration.skip_or_another");
                break;
            case BindingCalibrator.SettingState.SecondButtonOrDoubleClick:
                ConfigureIcon(anotherPrompt, XogoCopy.Get(XogoCopy.Key.AnotherButton), true, true, "");
                ConfigureIcon(confirmText, XogoCopy.Get(XogoCopy.Key.SkipDoublePrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.SkipHoldSuffix));
                ApplyButtonNarration("AnotherButton", "calibration.skip_or_another");
                break;
            case BindingCalibrator.SettingState.Finished:
                UpdateTutorialText();
                break;
        }
    }

    private void UpdateTutorialText()
    {
        if (string.IsNullOrEmpty(InputProfile.PrimaryButtonName))
        {
            return;
        }
        switch (InputProfile.Mode)
        {
            case BindingCalibrator.InputMode.SingleButtonHolding:
                SetTutorial(tutorialText1, XogoCopy.Get(XogoCopy.Key.TutorialNextPrefix), true,
                    XogoCopy.Get(XogoCopy.Key.TutorialNextSuffix));
                SetTutorial(tutorialText2, XogoCopy.Get(XogoCopy.Key.TutorialBackDoublePrefix), true,
                    XogoCopy.Get(XogoCopy.Key.TutorialBackDoubleSuffix));
                SetTutorial(tutorialText3, XogoCopy.Get(XogoCopy.Key.TutorialConfirmHoldPrefix), true,
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmHoldSuffix));
                break;
            case BindingCalibrator.InputMode.SingleButtonLite:
                SetTutorial(tutorialText1, XogoCopy.Get(XogoCopy.Key.TutorialNextPrefix), true,
                    XogoCopy.Get(XogoCopy.Key.TutorialNextSuffix));
                SetTutorial(tutorialText2, "", true, "");
                SetTutorial(tutorialText3, XogoCopy.Get(XogoCopy.Key.TutorialConfirmDoublePrefix), true,
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmDoubleSuffix));
                break;
            case BindingCalibrator.InputMode.DualButtonHolding:
                SetTutorial(tutorialText1, XogoCopy.Get(XogoCopy.Key.TutorialNextPrefix), true,
                    XogoCopy.Get(XogoCopy.Key.TutorialNextSuffix));
                SetTutorial(tutorialText2, XogoCopy.Get(XogoCopy.Key.TutorialBackPressPrefix), false,
                    XogoCopy.Get(XogoCopy.Key.TutorialBackPressSuffix));
                SetTutorial(tutorialText3, XogoCopy.Get(XogoCopy.Key.TutorialConfirmHoldPrefix), true,
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmHoldSuffix));
                break;
            case BindingCalibrator.InputMode.DualButtonLite:
                SetTutorial(tutorialText1, XogoCopy.Get(XogoCopy.Key.TutorialNextPrefix), true,
                    XogoCopy.Get(XogoCopy.Key.TutorialNextSuffix));
                SetTutorial(tutorialText2, "", true, "");
                SetTutorial(tutorialText3, XogoCopy.Get(XogoCopy.Key.TutorialConfirmPressPrefix), false,
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmPressSuffix));
                break;
        }
    }

    private void ResolveCalibrationPrompts()
    {
        if (holdPrompt == null)
        {
            holdPrompt = FindIconUnder("HoldPanel") ?? FindIconUnder("HoldButton");
        }
        if (doubleTapPrompt == null)
        {
            doubleTapPrompt = FindIconUnder("DoubleTapPanel") ?? FindIconUnder("DoubleTapButton");
        }
        if (anotherPrompt == null)
        {
            anotherPrompt = IconOnButton("AnotherButton");
        }
        if (confirmText == null)
        {
            confirmText = IconOnButton("Skip") ?? FindIconUnder("Skip");
        }
    }

    private static DynamicButtonIcon IconOnButton(string objectName)
    {
        BaseButton button = GetBaseButton(objectName);
        if (button != null && button.txt != null)
        {
            DynamicButtonIcon onLabel = button.txt.GetComponent<DynamicButtonIcon>();
            if (onLabel != null)
            {
                return onLabel;
            }
        }
        return FindIconUnder(objectName);
    }

    private static DynamicButtonIcon FindIconUnder(string objectName)
    {
        Transform named = null;
        foreach (var transform in FindObjectsOfType<Transform>(true))
        {
            if (transform != null && transform.name == objectName)
            {
                named = transform;
                break;
            }
        }
        if (named == null)
        {
            return null;
        }
        return named.GetComponent<DynamicButtonIcon>()
               ?? named.GetComponentInChildren<DynamicButtonIcon>(true);
    }

    private static void SetTutorial(DynamicButtonIcon icon, string prefix, bool primary, string suffix)
    {
        ConfigureIcon(icon, prefix, primary, string.IsNullOrEmpty(prefix) && string.IsNullOrEmpty(suffix), suffix);
        if (icon != null)
        {
            icon.useStoredIconInfo = true;
        }
    }

    private static void ConfigureIcon(DynamicButtonIcon icon, string prefix, bool usePrimary, bool hideIcon, string suffix)
    {
        if (icon == null)
        {
            return;
        }
        icon.prefix = prefix ?? "";
        icon.suffix = suffix ?? "";
        icon.isPrimary = usePrimary;
        icon.NoIcon = hideIcon;
        icon.UpdateButtonText();
    }

    private static void ApplyButtonNarration(string buttonName, string key)
    {
        var button = GetBaseButton(buttonName);
        if (button != null)
        {
            button.tag = XogoCopy.Get(key);
        }
    }

    private static BaseButton GetBaseButton(string buttonName)
    {
        GameObject named = FindNamed(buttonName);
        return named != null ? named.GetComponent<BaseButton>() : null;
    }

    private void GoToNextPanel(string completedButtonName)
    {
        if (panelAdvance != null)
        {
            StopCoroutine(panelAdvance);
        }
        panelAdvance = StartCoroutine(GoToNextPanelRoutine(completedButtonName));
    }

    private System.Collections.IEnumerator GoToNextPanelRoutine(string completedButtonName)
    {
        yield return new WaitForSecondsRealtime(0.4f);
        BaseButton completedButton = GetBaseButton(completedButtonName);
        if (completedButton != null)
        {
            completedButton.CancelCharge();
            completedButton.GetComponent<UIButton>()?.ChangePanel();
        }
        panelAdvance = null;
    }

    private static GameObject FindNamed(string objectName)
    {
        foreach (var transform in Object.FindObjectsOfType<Transform>(true))
        {
            if (transform != null && transform.name == objectName)
            {
                return transform.gameObject;
            }
        }
        return null;
    }
}
