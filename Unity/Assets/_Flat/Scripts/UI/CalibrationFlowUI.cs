using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drives the calibration panels. Every reference is assigned in the Inspector, so
/// the layout can be edited freely in the scene without touching this script.
/// Panel order and copy mirror the VR project's Calibration scene.
/// </summary>
public class CalibrationFlowUI : MonoBehaviour
{
    [Header("Calibrator")]
    [SerializeField] private BindingCalibrator calibrator;

    [Header("Step panels")]
    [SerializeField] private GameObject pressButtonPanel;
    [SerializeField] private GameObject holdPanel;
    [SerializeField] private GameObject doubleTapPanel;
    [SerializeField] private GameObject secondButtonPanel;
    [SerializeField] private GameObject donePanel;

    [Header("Step buttons")]
    [SerializeField] private CalibrationButton pressButton;
    [SerializeField] private CalibrationButton holdButton;
    [SerializeField] private CalibrationButton doubleTapButton;
    [SerializeField] private CalibrationButton anotherButton;
    [SerializeField] private CalibrationButton skipButton;

    [Header("Copy")]
    [SerializeField] private DynamicButtonLabel holdPrompt;
    [SerializeField] private TextMeshProUGUI pressPrompt;
    [SerializeField] private TextMeshProUGUI holdRetryLabel;
    [SerializeField] private TextMeshProUGUI releaseHintLabel;
    [SerializeField] private TextMeshProUGUI allSetLabel;
    [SerializeField] private DynamicButtonLabel doubleTapPrompt;
    [SerializeField] private DynamicButtonLabel secondButtonPrompt;
    [SerializeField] private DynamicButtonLabel skipPrompt;

    [Header("Summary lines shown once binding is done")]
    [SerializeField] private DynamicButtonLabel tutorialLine1;
    [SerializeField] private DynamicButtonLabel tutorialLine2;
    [SerializeField] private DynamicButtonLabel tutorialLine3;
    [SerializeField] private DynamicButtonLabel continuePrompt;

    [Header("Hand-off")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Progress")]
    [SerializeField] private TextMeshProUGUI stepCountLabel;
    [SerializeField] private Image progressBarFill;

    private readonly SchemeCardLayout schemeCards = new SchemeCardLayout();
    private Coroutine advanceRoutine;
    private CalibrationButton advancingButton;
    private BindingCalibrator.SettingState previousState = BindingCalibrator.SettingState.None;
    private const float CheckmarkHold = 0.45f;

    private void Awake()
    {
        LocalizationViewGate.Hide(this);
        if (calibrator == null)
        {
            calibrator = FindObjectOfType<BindingCalibrator>();
        }
        SetActive(holdPanel, false);
        SetActive(doubleTapPanel, false);
        SetActive(secondButtonPanel, false);
        SetActive(donePanel, false);
        SetActive(pressButtonPanel, true);
        if (progressBarFill != null)
        {
            progressBarFill.color = CalibrationPalette.ProgressFill;
            Transform hud = progressBarFill.transform.parent;
            if (hud != null)
            {
                hud.SetAsLastSibling();
            }
        }
        if (stepCountLabel != null)
        {
            stepCountLabel.transform.SetAsLastSibling();
        }
        if (XogoCopy.IsReady)
        {
            ApplyStaticCopy();
        }
    }

    private void OnEnable()
    {
        if (calibrator != null)
        {
            calibrator.StateChanged += HandleStateChanged;
            calibrator.HoldProgressChanged += HandleHoldProgress;
            calibrator.HoldAttemptTooShort += HandleHoldTooShort;
            calibrator.BindingCompleted += HandleBindingCompleted;
            calibrator.ContinueRequested += HandleContinueRequested;
            calibrator.PrimaryButtonBound += HandlePrimaryBound;
            calibrator.PointerOverStandardChoice = PointerOverStandardChoice;
            calibrator.PointerOverSwitchChoice = PointerOverSwitchChoice;
        }
        XogoLocale.Changed += OnLocaleChanged;
        StartCoroutine(ApplyCopyWhenReady());
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= OnLocaleChanged;
        if (advanceRoutine != null)
        {
            StopCoroutine(advanceRoutine);
            advanceRoutine = null;
        }
        advancingButton = null;
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.SetReadPrompt("", "");
#endif
        pressButton?.ResetIndicator();
        holdButton?.ResetIndicator();
        doubleTapButton?.ResetIndicator();
        anotherButton?.ResetIndicator();
        skipButton?.ResetIndicator();
        if (calibrator == null)
        {
            return;
        }
        calibrator.StateChanged -= HandleStateChanged;
        calibrator.HoldProgressChanged -= HandleHoldProgress;
        calibrator.HoldAttemptTooShort -= HandleHoldTooShort;
        calibrator.BindingCompleted -= HandleBindingCompleted;
        calibrator.ContinueRequested -= HandleContinueRequested;
        calibrator.PrimaryButtonBound -= HandlePrimaryBound;
        calibrator.PointerOverStandardChoice = null;
        calibrator.PointerOverSwitchChoice = null;
    }

    /// <summary>
    /// The scheme choice reuses the two-button panel as two cards: the top one is
    /// button setup (switch), the bottom one keyboard and mouse (Standard). A click
    /// on a card picks it, whatever the first press was.
    /// </summary>
    private bool PointerOverStandardChoice() => PointerOver(skipButton);

    private bool PointerOverSwitchChoice() => PointerOver(anotherButton);

    private static bool PointerOver(CalibrationButton button)
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null || button == null || !button.gameObject.activeInHierarchy)
        {
            return false;
        }
        var rect = button.transform as RectTransform;
        Canvas canvas = button.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return rect != null &&
               RectTransformUtility.RectangleContainsScreenPoint(rect, mouse.position.ReadValue(), cam);
    }

    private System.Collections.IEnumerator ApplyCopyWhenReady()
    {
        yield return XogoCopy.WhenReady();
        try
        {
            ApplyStaticCopy();
            if (calibrator != null)
            {
                ApplyStepCopy(calibrator.CurrentSettingState);
                ShowOnly(calibrator.CurrentSettingState);
                UpdateProgress();
                PublishStepInstruction(calibrator.CurrentSettingState);
            }
            else
            {
                ShowOnly(BindingCalibrator.SettingState.None);
                PublishStepInstruction(BindingCalibrator.SettingState.None);
            }
        }
        finally
        {
            LocalizationViewGate.Show(this);
        }
    }

    private void HandlePrimaryBound()
    {
        pressButton?.PlayHoldFinish();
    }

    private void HandleStateChanged(BindingCalibrator.SettingState state)
    {
        BindingCalibrator.SettingState from = previousState;
        previousState = state;
        UpdateProgress();
        if (advanceRoutine != null)
        {
            StopCoroutine(advanceRoutine);
            advanceRoutine = null;
            advancingButton?.ResetIndicator();
            advancingButton = null;
        }
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy)
        {
            ApplyStepVisuals(state);
            return;
        }
        advanceRoutine = StartCoroutine(AdvanceTo(from, state));
    }

    private IEnumerator AdvanceTo(BindingCalibrator.SettingState from, BindingCalibrator.SettingState state)
    {
        CalibrationButton finishing = ButtonFinishedByEntering(from, state);
        if (finishing != null)
        {
            advancingButton = finishing;
            finishing.PlayHoldFinish();
            yield return new WaitForSecondsRealtime(CheckmarkHold);
            finishing.ResetIndicator();
            advancingButton = null;
        }
        ApplyStepVisuals(state);
        advanceRoutine = null;
    }

    private void ApplyStepVisuals(BindingCalibrator.SettingState state)
    {
        // Standard goes straight to the menu; there is no summary to show.
        if (state == BindingCalibrator.SettingState.Finished && InputProfile.IsStandard)
        {
            return;
        }
        ShowOnly(state);
        ApplyStepCopy(state);
        PublishStepInstruction(state);
        if (state == BindingCalibrator.SettingState.Finished && calibrator != null)
        {
            WriteSummary(calibrator.CurrentInputMode);
            continuePrompt?.Configure(
                XogoCopy.Get(XogoCopy.Key.ContinuePrefix), true, false,
                XogoCopy.Get(XogoCopy.Key.ContinueSuffix));
        }
    }

    private CalibrationButton ButtonFinishedByEntering(BindingCalibrator.SettingState from,
                                                       BindingCalibrator.SettingState state)
    {
        if (from == BindingCalibrator.SettingState.ChoosingScheme)
        {
            return state == BindingCalibrator.SettingState.SettingHoldingTime ? anotherButton : skipButton;
        }
        switch (state)
        {
            case BindingCalibrator.SettingState.ChoosingScheme:
            case BindingCalibrator.SettingState.SettingHoldingTime:
                return pressButton;
            case BindingCalibrator.SettingState.SettingTapDuration:
                return holdButton;
            case BindingCalibrator.SettingState.SecondButtonOrHold:
            case BindingCalibrator.SettingState.SecondButtonOrDoubleClick:
                return doubleTapButton;
            case BindingCalibrator.SettingState.Finished:
                if (calibrator != null &&
                    (calibrator.CurrentInputMode == BindingCalibrator.InputMode.DualButtonHolding ||
                     calibrator.CurrentInputMode == BindingCalibrator.InputMode.DualButtonLite))
                {
                    return anotherButton;
                }
                return skipButton;
            default:
                return null;
        }
    }

    private void ApplyStepCopy(BindingCalibrator.SettingState state)
    {
        schemeCards.Show(state == BindingCalibrator.SettingState.ChoosingScheme,
            anotherButton, secondButtonPrompt, skipButton, skipPrompt);
        switch (state)
        {
            case BindingCalibrator.SettingState.None:
                SetLabel(pressPrompt, XogoCopy.Key.PressAny);
                SetButtonLabel(pressButton, XogoCopy.Key.Done);
                break;

            case BindingCalibrator.SettingState.ChoosingScheme:
                secondButtonPrompt?.Configure(
                    XogoCopy.Get(XogoCopy.Key.SchemeSwitchPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.SchemeSwitchSuffix));
                skipPrompt?.Configure(XogoCopy.Get(XogoCopy.Key.SchemeStandard), true, true, "");
                // The cards' titles name the modes; the lines under them say how to pick.
                SetButtonLabel(anotherButton, XogoCopy.Key.SchemeSwitchLabel);
                SetButtonLabel(skipButton, XogoCopy.Key.SchemeStandardLabel);
                FitOnOneLine(anotherButton);
                FitOnOneLine(skipButton);
                skipButton?.SetIndicatorVisible(false);
                break;
            case BindingCalibrator.SettingState.SettingHoldingTime:
                SetButtonLabel(anotherButton, XogoCopy.Key.Another);
                SetButtonLabel(skipButton, XogoCopy.Key.Skip);
                holdButton?.SetIndicatorVisible(true);
                holdButton?.ClearRetryFlag();
                SetHoldRetryVisible(false);
                holdPrompt?.Configure(
                    XogoCopy.Get(XogoCopy.Key.HoldPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.HoldSuffix));
                break;

            case BindingCalibrator.SettingState.SettingTapDuration:
                doubleTapButton?.SetIndicatorVisible(true);
                doubleTapPrompt?.Configure(XogoCopy.Get(XogoCopy.Key.DoubleTapPrefix), true, false, "");
                break;

            case BindingCalibrator.SettingState.SecondButtonOrHold:
                secondButtonPrompt?.Configure(XogoCopy.Get(XogoCopy.Key.AnotherButton), true, true, "");
                skipPrompt?.Configure(
                    XogoCopy.Get(XogoCopy.Key.SkipHoldPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.SkipHoldSuffix));
                skipButton?.SetIndicatorVisible(true);
                break;

            case BindingCalibrator.SettingState.SecondButtonOrDoubleClick:
                secondButtonPrompt?.Configure(XogoCopy.Get(XogoCopy.Key.AnotherButton), true, true, "");
                skipPrompt?.Configure(
                    XogoCopy.Get(XogoCopy.Key.SkipDoublePrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.SkipHoldSuffix));
                break;
        }
    }

    private void HandleHoldProgress(float progress)
    {
        switch (calibrator.CurrentSettingState)
        {
            case BindingCalibrator.SettingState.SettingHoldingTime:
                holdButton?.SetChargeProgress(progress);
                if (calibrator.ShouldShowReleaseHint)
                {
                    holdButton?.ShowBonusElement(true);
                }
                break;

            case BindingCalibrator.SettingState.SecondButtonOrHold:
                skipButton?.SetChargeProgress(progress);
                break;
        }
    }

    private void HandleHoldTooShort()
    {
        holdButton?.FlagRetry();
        SetHoldRetryVisible(true);
#if UNITY_WEBGL && !UNITY_EDITOR
        string retry = XogoCopy.Get(XogoCopy.Key.HoldRetry);
        WebGLAccessibilityBridge.SetReadPrompt(retry, XogoCopy.Get(XogoCopy.Key.ReadInstructions));
        Narration.Speak(retry);
#endif
    }

    private void HandleBindingCompleted(BindingCalibrator.InputMode mode)
    {
        bool dual = mode == BindingCalibrator.InputMode.DualButtonHolding ||
                    mode == BindingCalibrator.InputMode.DualButtonLite;
        if (dual)
        {
            anotherButton?.ShowSuccess();
        }
        else
        {
            skipButton?.ShowSuccess();
        }
        WriteSummary(mode);
        continuePrompt?.Configure(
            XogoCopy.Get(XogoCopy.Key.ContinuePrefix), true, false,
            XogoCopy.Get(XogoCopy.Key.ContinueSuffix));
        UpdateProgress();
    }

    private void HandleContinueRequested()
    {
        string menuScene = XogoShell.ResolveSceneName(mainMenuSceneName);
        if (!SceneLookup.IsInBuild(menuScene))
        {
            Debug.LogError($"{nameof(CalibrationFlowUI)}: scene '{menuScene}' is not " +
                           "in the build settings, so the menu cannot be loaded.", this);
            return;
        }
        SceneTransationManager.Ensure().LoadSceneByName(menuScene);
    }

    /// <summary>Mirrors the VR calibration summary lines driven by BindingCalibrator.</summary>
    private void WriteSummary(BindingCalibrator.InputMode mode)
    {
        switch (mode)
        {
            case BindingCalibrator.InputMode.SingleButtonHolding:
                tutorialLine1?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialNextPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialNextSuffix));
                tutorialLine2?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialBackDoublePrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialBackDoubleSuffix));
                tutorialLine3?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmHoldPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmHoldSuffix));
                break;

            case BindingCalibrator.InputMode.SingleButtonLite:
                tutorialLine1?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialNextPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialNextSuffix));
                tutorialLine2?.Configure("", true, true, "");
                tutorialLine3?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmDoublePrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmDoubleSuffix));
                break;

            case BindingCalibrator.InputMode.DualButtonHolding:
                tutorialLine1?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialNextPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialNextSuffix));
                tutorialLine2?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialBackPressPrefix), false, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialBackPressSuffix));
                tutorialLine3?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmHoldPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmHoldSuffix));
                break;

            case BindingCalibrator.InputMode.DualButtonLite:
                tutorialLine1?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialNextPrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialNextSuffix));
                tutorialLine2?.Configure("", true, true, "");
                tutorialLine3?.Configure(
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmPressPrefix), false, false,
                    XogoCopy.Get(XogoCopy.Key.TutorialConfirmPressSuffix));
                break;
        }
    }

    private void ShowOnly(BindingCalibrator.SettingState state)
    {
        SetActive(pressButtonPanel, state == BindingCalibrator.SettingState.None);
        SetActive(holdPanel, state == BindingCalibrator.SettingState.SettingHoldingTime);
        SetActive(doubleTapPanel, state == BindingCalibrator.SettingState.SettingTapDuration);
        SetActive(secondButtonPanel,
            state == BindingCalibrator.SettingState.ChoosingScheme ||
            state == BindingCalibrator.SettingState.SecondButtonOrHold ||
            state == BindingCalibrator.SettingState.SecondButtonOrDoubleClick);
        SetActive(donePanel, state == BindingCalibrator.SettingState.Finished);

        if (state == BindingCalibrator.SettingState.SettingHoldingTime ||
            state == BindingCalibrator.SettingState.SecondButtonOrHold)
        {
            EditorGameViewFocus.FocusIfNeeded();
        }
    }

    private void UpdateProgress()
    {
        if (calibrator == null)
        {
            return;
        }
        int step = calibrator.CurrentStepNumber;
        if (stepCountLabel != null)
        {
            stepCountLabel.text = XogoCopy.Format(
                XogoCopy.Key.Step, step, BindingCalibrator.TotalSteps);
        }
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = (float)step / BindingCalibrator.TotalSteps;
        }
    }

    private void SetHoldRetryVisible(bool visible)
    {
        if (holdRetryLabel == null)
        {
            return;
        }
        holdRetryLabel.gameObject.SetActive(visible);
        if (visible)
        {
            CalibrationButton.OverlayInFront(holdRetryLabel, 450);
        }
    }

    private static void SetActive(GameObject go, bool active)
    {
        if (go != null && go.activeSelf != active)
        {
            go.SetActive(active);
        }
    }

    /// <summary>Hook this up to a Restart button if you need to re-run calibration.</summary>
    public void RestartCalibration()
    {
        if (calibrator == null)
        {
            return;
        }
        holdButton?.ResetIndicator();
        holdButton?.ClearRetryFlag();
        holdButton?.ShowBonusElement(false);
        doubleTapButton?.ResetIndicator();
        skipButton?.ResetIndicator();
        anotherButton?.ResetIndicator();
        pressButton?.ResetIndicator();
        SetHoldRetryVisible(false);
        previousState = BindingCalibrator.SettingState.None;
        calibrator.Restart();
    }

    private void OnLocaleChanged()
    {
        ApplyStaticCopy();
        if (calibrator != null)
        {
            ApplyStepCopy(calibrator.CurrentSettingState);
            if (calibrator.CurrentSettingState == BindingCalibrator.SettingState.Finished)
            {
                WriteSummary(calibrator.CurrentInputMode);
                continuePrompt?.Configure(
                    XogoCopy.Get(XogoCopy.Key.ContinuePrefix), true, false,
                    XogoCopy.Get(XogoCopy.Key.ContinueSuffix));
            }
            PublishStepInstruction(calibrator.CurrentSettingState);
        }
    }

    private static void PublishStepInstruction(BindingCalibrator.SettingState state)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        string primary = InputGlyphResolver.SpokenName(InputProfile.PrimaryButtonName, InputProfile.PrimaryDevice);
        if (string.IsNullOrWhiteSpace(primary)) primary = XogoCopy.Get(XogoCopy.Key.PrimaryButton);
        string instruction;
        switch (state)
        {
            case BindingCalibrator.SettingState.ChoosingScheme:
                instruction = XogoCopy.Get(XogoCopy.Key.SchemeSwitchLabel) + ": " +
                    XogoCopy.Get(XogoCopy.Key.SchemeSwitchPrefix) + primary +
                    XogoCopy.Get(XogoCopy.Key.SchemeSwitchSuffix) + ". " +
                    XogoCopy.Get(XogoCopy.Key.SchemeStandardLabel) + ": " +
                    XogoCopy.Get(XogoCopy.Key.SchemeStandard);
                break;
            case BindingCalibrator.SettingState.SettingHoldingTime:
                instruction = XogoCopy.Get(XogoCopy.Key.HoldPrefix) + primary + XogoCopy.Get(XogoCopy.Key.HoldSuffix);
                break;
            case BindingCalibrator.SettingState.SettingTapDuration:
                instruction = XogoCopy.Get(XogoCopy.Key.DoubleTapPrefix) + primary;
                break;
            case BindingCalibrator.SettingState.SecondButtonOrHold:
                instruction = XogoCopy.Get(XogoCopy.Key.AnotherButton) + ". " +
                    XogoCopy.Get(XogoCopy.Key.SkipHoldPrefix) + primary + XogoCopy.Get(XogoCopy.Key.SkipHoldSuffix);
                break;
            case BindingCalibrator.SettingState.SecondButtonOrDoubleClick:
                instruction = XogoCopy.Get(XogoCopy.Key.AnotherButton) + ". " +
                    XogoCopy.Get(XogoCopy.Key.SkipDoublePrefix) + primary + XogoCopy.Get(XogoCopy.Key.SkipHoldSuffix);
                break;
            case BindingCalibrator.SettingState.Finished:
                instruction = XogoCopy.Get(XogoCopy.Key.AllSet) + " " +
                    XogoCopy.Get(XogoCopy.Key.ContinuePrefix) + primary + XogoCopy.Get(XogoCopy.Key.ContinueSuffix);
                break;
            default:
                instruction = XogoCopy.Get(XogoCopy.Key.PressAny);
                break;
        }
        WebGLAccessibilityBridge.SetReadPrompt(instruction, XogoCopy.Get(XogoCopy.Key.ReadInstructions));
        Narration.Speak(instruction);
#endif
    }

    private void ApplyStaticCopy()
    {
        SetLabel(pressPrompt, XogoCopy.Key.PressAny);
        SetLabel(holdRetryLabel, XogoCopy.Key.HoldRetry);
        SetLabel(releaseHintLabel, XogoCopy.Key.ReleaseHint);
        SetLabel(allSetLabel, XogoCopy.Key.AllSet);
        SetButtonLabel(pressButton, XogoCopy.Key.Done);
        SetButtonLabel(holdButton, XogoCopy.Key.Done);
        SetButtonLabel(doubleTapButton, XogoCopy.Key.Done);
        SetButtonLabel(anotherButton, XogoCopy.Key.Another);
        SetButtonLabel(skipButton, XogoCopy.Key.Skip);
    }

    private static void SetLabel(TextMeshProUGUI label, string key)
    {
        if (label != null)
        {
            label.text = XogoCopy.Get(key);
        }
    }

    /// <summary>
    /// "Keyboard" and its translations are longer than the labels these buttons were
    /// sized for. Shrink to fit on one line instead of breaking mid-word.
    /// </summary>
    private static void FitOnOneLine(CalibrationButton button)
    {
        TextMeshProUGUI label = button != null ? button.label : null;
        if (label == null || label.enableAutoSizing)
        {
            return;
        }
        float size = label.fontSize;
        label.enableWordWrapping = false;
        label.fontSizeMax = size;
        label.fontSizeMin = size * 0.5f;
        label.enableAutoSizing = true;
    }

    private static void SetButtonLabel(CalibrationButton button, string key)
    {
        if (button != null && button.label != null)
        {
            button.label.text = XogoCopy.Get(key);
        }
    }
}

/// <summary>
/// Lays the two-button panel out as two stacked cards for the scheme choice: each
/// card's title names a mode and the line under it says how to pick it. Leaving
/// the choice puts every element back where the scene has it, since the same
/// panel serves the second-button step next.
/// </summary>
public sealed class SchemeCardLayout
{
    private static readonly Vector2 CardSize = new Vector2(1248f, 264f);
    private const float TopCardY = 150f;
    private const float BottomCardY = -190f;
    private const float TitleRise = 48f;
    private const float HintDrop = 66f;
    private const float HintFontScale = 0.72f;

    private struct Saved
    {
        public RectTransform Rect;
        public Vector2 Position;
        public Vector2 Size;
        public int Sibling;
        public float FontSize;
        public TMPro.TextAlignmentOptions Alignment;
    }

    private Saved[] saved;

    public void Show(bool cards, CalibrationButton top, DynamicButtonLabel topHint,
                     CalibrationButton bottom, DynamicButtonLabel bottomHint)
    {
        if (!cards)
        {
            Restore();
            return;
        }
        if (saved != null || top == null || bottom == null || topHint == null || bottomHint == null)
        {
            return;
        }
        saved = new[]
        {
            Save(top.transform), Save(top.label != null ? top.label.transform : null),
            Save(bottom.transform), Save(bottom.label != null ? bottom.label.transform : null),
            Save(topHint.transform), Save(bottomHint.transform),
        };
        Card(top, topHint, TopCardY);
        Card(bottom, bottomHint, BottomCardY);
    }

    private static void Card(CalibrationButton button, DynamicButtonLabel hint, float y)
    {
        var card = (RectTransform)button.transform;
        card.anchoredPosition = new Vector2(0f, y);
        card.sizeDelta = CardSize;
        if (button.label != null)
        {
            var title = button.label.rectTransform;
            title.anchoredPosition = new Vector2(0f, TitleRise);
            title.sizeDelta = new Vector2(CardSize.x - 96f, CardSize.y * 0.45f);
        }
        var line = (RectTransform)hint.transform;
        line.anchoredPosition = new Vector2(0f, y - HintDrop);
        line.sizeDelta = new Vector2(CardSize.x - 96f, CardSize.y * 0.4f);
        // Drawn over the card, not under it.
        line.SetAsLastSibling();
        if (hint.TryGetComponent(out TMPro.TMP_Text text))
        {
            text.fontSize *= HintFontScale;
            text.alignment = TMPro.TextAlignmentOptions.Center;
        }
    }

    private void Restore()
    {
        if (saved == null)
        {
            return;
        }
        foreach (Saved s in saved)
        {
            if (s.Rect == null)
            {
                continue;
            }
            s.Rect.anchoredPosition = s.Position;
            s.Rect.sizeDelta = s.Size;
            s.Rect.SetSiblingIndex(s.Sibling);
            if (s.Rect.TryGetComponent(out TMPro.TMP_Text text))
            {
                text.fontSize = s.FontSize;
                text.alignment = s.Alignment;
            }
        }
        saved = null;
    }

    private static Saved Save(Transform t)
    {
        var rect = t as RectTransform;
        return new Saved
        {
            Rect = rect,
            Position = rect != null ? rect.anchoredPosition : default,
            Size = rect != null ? rect.sizeDelta : default,
            Sibling = rect != null ? rect.GetSiblingIndex() : 0,
            FontSize = rect != null && rect.TryGetComponent(out TMPro.TMP_Text text) ? text.fontSize : 0f,
            Alignment = rect != null && rect.TryGetComponent(out TMPro.TMP_Text aligned)
                ? aligned.alignment
                : TMPro.TextAlignmentOptions.Center,
        };
    }
}
