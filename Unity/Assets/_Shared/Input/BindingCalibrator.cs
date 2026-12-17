using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.Utilities;

/// <summary>
/// Learns which button the player can press, how long they can hold it and
/// whether they have a second button available, then writes the result into
/// <see cref="InputProfile"/>. The UI listens to the events below instead of
/// being driven from inside this class.
/// </summary>
public class BindingCalibrator : MonoBehaviour
{
    public static BindingCalibrator Instance { get; private set; }

    /// <summary>Longest hold the flow will ever ask for.</summary>
    public const float MaxHoldTime = 0.8f;

    /// <summary>Below this the hold is treated as a failed attempt.</summary>
    public const float MinHoldTime = 0.25f;

    /// <summary>Charge bar reference used while the hold is being measured.</summary>
    public const float HoldCalibrationReference = 0.5f;

    /// <summary>Delay before the "you can release now" hint appears.</summary>
    public const float ReleaseHintDelay = 1.5f;

    public enum SettingState
    {
        None,
        SettingHoldingTime,
        SettingTapDuration,
        SecondButtonOrHold,
        SecondButtonOrDoubleClick,
        Finished,

        /// <summary>
        /// Straight after the first press: the same button again continues into the
        /// switch steps, any other control picks Standard. Last in the enum so the
        /// values already serialized in scenes keep their meaning.
        /// </summary>
        ChoosingScheme
    }

    public enum InputMode
    {
        Uninitialized,
        SingleButtonHolding,
        SingleButtonLite,
        DualButtonHolding,
        DualButtonLite
    }

    [Header("Input")]
    [Tooltip("Optional. Kept so existing scene references stay valid. Listening is " +
             "device-agnostic and does not depend on this asset.")]
    [SerializeField] private InputActionAsset actionsAsset;

    [SerializeField] private string actionMapName = "DynamicControls";
    [SerializeField] private string primaryActionName = "PrimaryAction";
    [SerializeField] private string secondaryActionName = "SecondaryAction";

    [Header("State (read-only at runtime)")]
    [SerializeField] private SettingState currentSettingState = SettingState.None;
    [SerializeField] private InputMode currentInputMode = InputMode.Uninitialized;

    public SettingState CurrentSettingState => currentSettingState;
    public InputMode CurrentInputMode => currentInputMode;

    /// <summary>Measured hold duration; 0 until the hold step completes.</summary>
    public float HoldTime { get; private set; }

    /// <summary>Measured gap between two taps; 0 until the double-tap step completes.</summary>
    public float TapDuration { get; private set; }

    /// <summary>False once the player has failed the hold step twice.</summary>
    public bool CanPerformHoldAction { get; private set; } = true;

    public string PrimaryButtonName { get; private set; } = "";
    public string SecondaryButtonName { get; private set; } = "";
    public string PrimaryDevice { get; private set; } = "";
    public string SecondaryDevice { get; private set; } = "";

    /// <summary>Raw Input System control paths, e.g. "/Keyboard/space".</summary>
    public string PrimaryBindingPath { get; private set; } = "";
    public string SecondaryBindingPath { get; private set; } = "";

    public event Action<SettingState> StateChanged;
    public event Action<float> HoldProgressChanged;
    public event Action HoldAttemptTooShort;
    public event Action<InputMode> BindingCompleted;
    public event Action PrimaryButtonBound;

    /// <summary>
    /// The player pressed their bound button on the summary screen. The handoff to the
    /// menu is player-paced rather than on a timer, so nobody is rushed off the summary.
    /// </summary>
    public event Action ContinueRequested;

    /// <summary>
    /// Set by the screen that shows the choice. True while the pointer is over the
    /// Standard option, so a player whose first press was a mouse click can still
    /// pick Standard by clicking it. Without it every click is "the same button".
    /// </summary>
    public Func<bool> PointerOverStandardChoice;

    /// <summary>
    /// Set by the same screen. True while the pointer is over the button-setup
    /// option, so clicking it picks button setup even when the first press was a key.
    /// </summary>
    public Func<bool> PointerOverSwitchChoice;

    /// <summary>
    /// Only the 2D shell offers Standard so far. The headset flow has no screen for
    /// the choice yet, so there the first press goes straight on to the hold step.
    /// </summary>
    private static bool OffersStandard => XogoShell.IsFlat;

    private bool choseStandard;

    private InputAction boundPrimary;
    private IDisposable anyPress;
    private InputControl trackedPress;

    private bool primaryActionBound;
    private bool secondaryActionBound;

    private float buttonDownTimestamp;
    private float firstButtonUpTimestamp;
    private bool firstTapRegistered;
    private bool isSecondHoldAttempt;
    private bool oneButtonConfirm;
    private bool releaseHintShown;
    private bool pollWaitingRelease;
    private float releaseQuietTime;
    private float holdReleaseQuietTime;
    private bool ignorePrimaryUntilRelease;
    private const float ReleaseDebounce = 0.12f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        InputProfile.Clear();
    }

    private void OnEnable()
    {
        anyPress?.Dispose();
        anyPress = UniversalInput.ListenAnyPress(OnAnyButtonPress);
        boundPrimary?.Enable();
    }

    private void OnDisable()
    {
        anyPress?.Dispose();
        anyPress = null;
        boundPrimary?.Disable();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        anyPress?.Dispose();
        anyPress = null;
        DestroyBoundPrimary();
    }

    private void Update()
    {
        if (ignorePrimaryUntilRelease && !PrimaryIsHeld())
        {
            ignorePrimaryUntilRelease = false;
        }

        if (IsSecondButtonStep() &&
            trackedPress != null &&
            IsPrimaryControl(trackedPress) &&
            !oneButtonConfirm)
        {
            InputControl other = UniversalInput.PollAnyButtonDown();
            if (other != null && !IsPrimaryControl(other))
            {
                buttonDownTimestamp = 0f;
                oneButtonConfirm = false;
                HoldProgressChanged?.Invoke(0f);
                trackedPress = other;
                pollWaitingRelease = true;
                releaseQuietTime = 0f;
                OnSecondaryPressedControl(other);
            }
        }

        if (pollWaitingRelease || trackedPress != null)
        {
            InputControl watching = trackedPress;
            bool stillDown = watching is ButtonControl button
                ? button.isPressed
                : UniversalInput.IsControlPressed(PrimaryBindingPath);
            if (stillDown)
            {
                releaseQuietTime = 0f;
            }
            else
            {
                releaseQuietTime += Time.unscaledDeltaTime;
                // A double tap needs the first release immediately. Waiting for
                // the normal debounce can swallow the second press entirely.
                if (currentSettingState == SettingState.SettingTapDuration ||
                    releaseQuietTime >= ReleaseDebounce)
                {
                    InputControl released = trackedPress;
                    trackedPress = null;
                    pollWaitingRelease = false;
                    releaseQuietTime = 0f;
                    HandleUniversalRelease(released);
                }
            }
        }
        else
        {
            InputControl polled = UniversalInput.PollAnyButtonDown();
            if (polled != null)
            {
                OnAnyButtonPress(polled);
            }
        }

        bool down = PrimaryIsHeld();
        if (currentSettingState == SettingState.SettingHoldingTime)
        {
            if (down)
            {
                holdReleaseQuietTime = 0f;
                if (buttonDownTimestamp <= 0f)
                {
                    buttonDownTimestamp = Time.time;
                    releaseHintShown = false;
                }
                float held = Time.time - buttonDownTimestamp;
                if (held > ReleaseHintDelay)
                {
                    releaseHintShown = true;
                }
                HoldProgressChanged?.Invoke(Mathf.Clamp01(held / HoldCalibrationReference));
            }
            else if (buttonDownTimestamp > 0f)
            {
                holdReleaseQuietTime += Time.unscaledDeltaTime;
                if (holdReleaseQuietTime >= ReleaseDebounce)
                {
                    CompleteHoldMeasurement();
                }
            }
        }
        else if (currentSettingState == SettingState.SecondButtonOrHold &&
                 buttonDownTimestamp > 0f &&
                 !ignorePrimaryUntilRelease)
        {
            float held = Time.time - buttonDownTimestamp;
            HoldProgressChanged?.Invoke(HoldTime > 0f ? held / HoldTime : 0f);
            if (held > HoldTime)
            {
                oneButtonConfirm = true;
            }
        }
    }

    /// <summary>True while the hold step is waiting for the release hint to be shown.</summary>
    public bool ShouldShowReleaseHint => releaseHintShown;

    #region Primary button

    private void OnAnyButtonPress(InputControl control)
    {
        if (IsSecondButtonStep() &&
            trackedPress != null &&
            IsPrimaryControl(trackedPress) &&
            !IsPrimaryControl(control) &&
            !oneButtonConfirm)
        {
            buttonDownTimestamp = 0f;
            oneButtonConfirm = false;
            HoldProgressChanged?.Invoke(0f);
            trackedPress = control;
            pollWaitingRelease = true;
            OnSecondaryPressedControl(control);
            return;
        }

        if (trackedPress != null || pollWaitingRelease)
        {
            return;
        }

        if (!primaryActionBound && currentSettingState == SettingState.None)
        {
            BindPrimary(control.path, control.device);
            primaryActionBound = true;
            trackedPress = control;
            pollWaitingRelease = true;
            return;
        }

        if (currentSettingState == SettingState.ChoosingScheme)
        {
            if (ignorePrimaryUntilRelease && IsPrimaryControl(control))
            {
                return;
            }
            // Decided on the press, acted on at the release, like the other steps.
            choseStandard = ChoosesStandard(control);
            trackedPress = control;
            pollWaitingRelease = true;
            return;
        }

        if (currentSettingState == SettingState.Finished && IsPrimaryControl(control))
        {
            trackedPress = control;
            pollWaitingRelease = true;
            OnPrimaryPressed();
            return;
        }

        if (currentSettingState == SettingState.SettingTapDuration &&
            !ignorePrimaryUntilRelease && IsPrimaryControl(control))
        {
            trackedPress = control;
            pollWaitingRelease = true;
            OnPrimaryPressed();
            return;
        }

        if (IsSecondButtonStep())
        {
            if (secondaryActionBound)
            {
                return;
            }
            if (ignorePrimaryUntilRelease && IsPrimaryControl(control))
            {
                return;
            }
            trackedPress = control;
            pollWaitingRelease = true;
            OnSecondaryPressedControl(control);
        }
    }

    private void HandleUniversalRelease(InputControl control)
    {
        if (!primaryActionBound)
        {
            return;
        }

        if (currentSettingState == SettingState.None)
        {
            ignorePrimaryUntilRelease = PrimaryIsHeld();
            SetState(OffersStandard ? SettingState.ChoosingScheme : SettingState.SettingHoldingTime);
            return;
        }

        if (currentSettingState == SettingState.ChoosingScheme)
        {
            // A click can arrive before the pointer's new position does; by the
            // release the position is current, so a click decides here.
            if (control != null && control.device is Mouse)
            {
                choseStandard = ChoosesStandard(control);
            }
            if (choseStandard)
            {
                FinishAsStandard();
            }
            else
            {
                SetState(SettingState.SettingHoldingTime);
            }
            return;
        }

        if (currentSettingState == SettingState.SettingTapDuration && IsPrimaryControl(control))
        {
            OnPrimaryReleased();
            return;
        }

        if (currentSettingState == SettingState.SecondButtonOrHold ||
            currentSettingState == SettingState.SecondButtonOrDoubleClick)
        {
            OnSecondaryReleasedControl(control);
        }
    }

    private void OnPrimaryPressed()
    {
        if (currentSettingState == SettingState.Finished)
        {
            if (ContinueRequested != null)
            {
                ContinueRequested.Invoke();
            }
            return;
        }

        switch (currentSettingState)
        {
            case SettingState.SettingHoldingTime:
                buttonDownTimestamp = Time.time;
                releaseHintShown = false;
                break;

            case SettingState.SettingTapDuration:
                if (ignorePrimaryUntilRelease)
                {
                    break;
                }
                if (!firstTapRegistered)
                {
                    firstTapRegistered = true;
                    firstButtonUpTimestamp = 0f;
                    break;
                }
                // A second performed with no release in between is key-repeat or
                // an analog/XR press-point, not a double tap.
                if (firstButtonUpTimestamp <= 0f)
                {
                    break;
                }
                TapDuration = Mathf.Max(0.05f, Time.time - firstButtonUpTimestamp);
                firstTapRegistered = false;
                firstButtonUpTimestamp = 0f;
                EnterSecondButtonStep();
                break;
        }
    }

    private void OnPrimaryReleased()
    {
        switch (currentSettingState)
        {
            case SettingState.None:
                // Wait for a real release (Update debounce). Keyboard key-repeat
                // fires canceled while the key is still down.
                break;

            case SettingState.SettingHoldingTime:
                break;

            case SettingState.SettingTapDuration:
                if (firstTapRegistered)
                {
                    firstButtonUpTimestamp = Time.time;
                }
                break;
        }
    }

    /// <summary>
    /// Keyboard, controller or mouse: nothing to measure. Drops the button that was
    /// bound by the first press and goes straight on, with no summary screen.
    /// </summary>
    private void FinishAsStandard()
    {
        DestroyBoundPrimary();
        PrimaryBindingPath = "";
        PrimaryButtonName = "";
        PrimaryDevice = "";
        primaryActionBound = false;
        currentInputMode = InputMode.Uninitialized;
        InputProfile.CompleteStandard();
        SetState(SettingState.Finished);
        ContinueRequested?.Invoke();
    }

    private void BindPrimary(string path, InputDevice device)
    {
        DestroyBoundPrimary();
        boundPrimary = new InputAction("CalibratedPrimary", InputActionType.Button);
        boundPrimary.AddBinding(UniversalInput.ToBindingPath(path));
        boundPrimary.Enable();

        PrimaryBindingPath = path;
        PrimaryButtonName = FormatButtonName(path, device);
        PrimaryDevice = DetectDeviceType(path, device);
        InputProfile.SetPrimary(PrimaryBindingPath, PrimaryButtonName, PrimaryDevice);
        PrimaryButtonBound?.Invoke();
    }

    private void CompleteHoldMeasurement()
    {
        float held = Time.time - buttonDownTimestamp;
        HoldTime = Mathf.Min(held, MaxHoldTime);
        buttonDownTimestamp = 0f;
        holdReleaseQuietTime = 0f;
        releaseHintShown = false;

        // Bar must fill before a release counts. Short holds get a retry.
        if (HoldTime < HoldCalibrationReference)
        {
            if (!isSecondHoldAttempt)
            {
                isSecondHoldAttempt = true;
                HoldProgressChanged?.Invoke(0f);
                HoldAttemptTooShort?.Invoke();
                return;
            }
            CanPerformHoldAction = false;
        }

        HoldProgressChanged?.Invoke(1f);
        firstTapRegistered = false;
        firstButtonUpTimestamp = 0f;
        ignorePrimaryUntilRelease = PrimaryIsHeld();
        SetState(SettingState.SettingTapDuration);
    }

    #endregion

    #region Secondary button

    private void EnterSecondButtonStep()
    {
        trackedPress = null;
        pollWaitingRelease = false;
        releaseQuietTime = 0f;
        buttonDownTimestamp = 0f;
        oneButtonConfirm = false;
        ignorePrimaryUntilRelease = PrimaryIsHeld();
        firstTapRegistered = false;
        SetState(CanPerformHoldAction
            ? SettingState.SecondButtonOrHold
            : SettingState.SecondButtonOrDoubleClick);
    }

    private void OnSecondaryPressedControl(InputControl control)
    {
        bool samePath = FormatButtonName(control.path, control.device) == PrimaryButtonName;
        if (currentSettingState == SettingState.SecondButtonOrHold && samePath)
        {
            buttonDownTimestamp = Time.time;
        }
    }

    private void OnSecondaryReleasedControl(InputControl control)
    {
        if (secondaryActionBound || control == null)
        {
            return;
        }

        string path = control.path;
        bool samePath = FormatButtonName(path, control.device) == PrimaryButtonName;

        if (samePath)
        {
            if (currentSettingState == SettingState.SecondButtonOrDoubleClick)
            {
                if (!firstTapRegistered)
                {
                    firstTapRegistered = true;
                    return;
                }
                oneButtonConfirm = true;
            }
            else if (currentSettingState == SettingState.SecondButtonOrHold && !oneButtonConfirm)
            {
                buttonDownTimestamp = 0f;
                HoldProgressChanged?.Invoke(0f);
                return;
            }
        }

        BindSecondary(path, control.device);
        Finalize(SecondaryButtonName == PrimaryButtonName);
    }

    private void BindSecondary(string path, InputDevice device)
    {
        SecondaryBindingPath = path;
        SecondaryButtonName = FormatButtonName(path, device);
        SecondaryDevice = DetectDeviceType(path, device);
        InputProfile.SetSecondary(SecondaryBindingPath, SecondaryButtonName, SecondaryDevice);
        secondaryActionBound = true;
    }

    private void Finalize(bool isSingleButton)
    {
        if (isSingleButton)
        {
            currentInputMode = CanPerformHoldAction
                ? InputMode.SingleButtonHolding
                : InputMode.SingleButtonLite;
        }
        else
        {
            currentInputMode = CanPerformHoldAction
                ? InputMode.DualButtonHolding
                : InputMode.DualButtonLite;
        }

        buttonDownTimestamp = 0f;
        InputProfile.Complete(currentInputMode, HoldTime, TapDuration, CanPerformHoldAction);
        SetState(SettingState.Finished);
        BindingCompleted?.Invoke(currentInputMode);
    }

    #endregion

    #region Public API

    public void Restart()
    {
        DestroyBoundPrimary();
        trackedPress = null;
        pollWaitingRelease = false;
        releaseQuietTime = 0f;
        holdReleaseQuietTime = 0f;

        PrimaryBindingPath = "";
        SecondaryBindingPath = "";
        PrimaryButtonName = "";
        SecondaryButtonName = "";
        PrimaryDevice = "";
        SecondaryDevice = "";

        HoldTime = 0f;
        TapDuration = 0f;
        CanPerformHoldAction = true;
        primaryActionBound = false;
        secondaryActionBound = false;
        firstTapRegistered = false;
        isSecondHoldAttempt = false;
        oneButtonConfirm = false;
        ignorePrimaryUntilRelease = false;
        choseStandard = false;
        releaseHintShown = false;
        buttonDownTimestamp = 0f;
        currentInputMode = InputMode.Uninitialized;
        InputProfile.Clear();
        SetState(SettingState.None);
    }

    /// <summary>
    /// Stops reading devices so a <see cref="MenuInputRouter"/> can take over
    /// after calibration. The VR summary tutorial needs next/previous/confirm;
    /// the Flat flow keeps this object alive and uses <see cref="ContinueRequested"/>
    /// instead, so it must not call this.
    /// </summary>
    public void HandOffToRouter()
    {
        anyPress?.Dispose();
        anyPress = null;
        boundPrimary?.Disable();
        trackedPress = null;
        pollWaitingRelease = false;
        releaseQuietTime = 0f;
        holdReleaseQuietTime = 0f;
        ignorePrimaryUntilRelease = false;
    }

    /// <summary>
    /// Total panels in the flow (press → hold → double-tap → second/skip → done).
    /// </summary>
    public const int TotalSteps = 5;

    public int CurrentStepNumber
    {
        get
        {
            switch (currentSettingState)
            {
                case SettingState.None:
                case SettingState.ChoosingScheme: return 1;
                case SettingState.SettingHoldingTime: return 2;
                case SettingState.SettingTapDuration: return 3;
                case SettingState.SecondButtonOrHold:
                case SettingState.SecondButtonOrDoubleClick: return 4;
                case SettingState.Finished: return 5;
                default: return TotalSteps;
            }
        }
    }

    #endregion

    #region Helpers

    private void SetState(SettingState state)
    {
        currentSettingState = state;
        // Editor Game view must be focused or keyboard/mouse holds are ignored.
        // Re-focus when entering the hold step so players are not stuck until they
        // click the game panel by hand.
        if (state == SettingState.SettingHoldingTime ||
            state == SettingState.SecondButtonOrHold)
        {
            EditorGameViewFocus.FocusIfNeeded();
        }

        StateChanged?.Invoke(state);
    }

    private bool IsSecondButtonStep()
    {
        return currentSettingState == SettingState.SecondButtonOrHold ||
               currentSettingState == SettingState.SecondButtonOrDoubleClick;
    }

    private bool PrimaryIsHeld()
    {
        if (boundPrimary != null && boundPrimary.IsPressed())
        {
            return true;
        }
        return UniversalInput.IsControlPressed(PrimaryBindingPath);
    }

    /// <summary>A card under the pointer decides; otherwise the primary button means button setup.</summary>
    private bool ChoosesStandard(InputControl control)
    {
        bool overStandard = PointerOverStandardChoice != null && PointerOverStandardChoice();
        bool overSwitch = PointerOverSwitchChoice != null && PointerOverSwitchChoice();
        return overStandard || (!IsPrimaryControl(control) && !overSwitch);
    }

    private bool IsPrimaryControl(InputControl control)
    {
        if (control == null)
        {
            return false;
        }
        if (!string.IsNullOrEmpty(PrimaryBindingPath) &&
            (control.path == PrimaryBindingPath ||
             UniversalInput.ToBindingPath(control.path) ==
             UniversalInput.ToBindingPath(PrimaryBindingPath)))
        {
            return true;
        }
        return FormatButtonName(control.path, control.device) == PrimaryButtonName;
    }

    private void DestroyBoundPrimary()
    {
        if (boundPrimary == null)
        {
            return;
        }
        boundPrimary.Disable();
        boundPrimary.Dispose();
        boundPrimary = null;
    }

    /// <summary>
    /// Turns "/Keyboard/enter" into "ENTER". XR controllers also get a LEFT/RIGHT
    /// prefix from the device usages so the glyph sheet can pick a handed icon.
    /// </summary>
    private static string FormatButtonName(string path, InputDevice device = null)
    {
        if (string.IsNullOrEmpty(path))
        {
            return "";
        }
        int firstSlash = path.IndexOf('/');
        string name;
        if (firstSlash == -1)
        {
            name = path.ToUpperInvariant();
        }
        else
        {
            int secondSlash = path.IndexOf('/', firstSlash + 1);
            if (secondSlash == -1)
            {
                secondSlash = firstSlash;
            }
            name = path.Substring(secondSlash + 1).ToUpperInvariant();
        }

        if (name.StartsWith("LEFT") || name.StartsWith("RIGHT"))
        {
            return name;
        }
        string hand = HandPrefix(device);
        return string.IsNullOrEmpty(hand) ? name : hand + name;
    }

    private static string HandPrefix(InputDevice device)
    {
        if (device == null)
        {
            return "";
        }
        foreach (var usage in device.usages)
        {
            var u = usage.ToString();
            if (string.Equals(u, "RightHand", StringComparison.OrdinalIgnoreCase))
            {
                return "RIGHT";
            }
            if (string.Equals(u, "LeftHand", StringComparison.OrdinalIgnoreCase))
            {
                return "LEFT";
            }
        }
        return "";
    }

    /// <summary>
    /// Decides which icon sheet a bound control belongs to.
    ///
    /// Layout inheritance is the signal that survives platform differences: the same
    /// Xbox pad is <c>XInputControllerWindows</c> on Windows and <c>XboxGamepadMacOS</c>
    /// on macOS, so neither the device name nor the control path reliably contains
    /// "xbox". Vendor device *types* cannot be used for this - DualSenseGamepadHID,
    /// DualShock4GamepadHID and SwitchProControllerHID sit behind
    /// UNITY_STANDALONE_WIN/OSX/WSA guards and do not exist in WebGL or mobile
    /// builds - but layout *names* are plain strings that simply fail to match when
    /// the layout is not registered on the current platform.
    ///
    /// WebGL is the case that forces the second half of this method: the browser
    /// Gamepad API collapses every standard-mapping pad to <c>WebGLGamepad</c>, so
    /// there is nothing between it and <c>Gamepad</c> to inspect. What survives is
    /// the browser's gamepad id, which Unity passes through as the device
    /// description and which carries the USB vendor id.
    /// </summary>
    public static string DetectDeviceType(string path, InputDevice device)
    {
        if (device == null)
        {
            return GuessDeviceFromPath(path);
        }

        if (device is Keyboard) return "Keyboard";
        if (device is Mouse) return "Mouse";
        if (device is Touchscreen) return "Touch";

        string layout = device.layout;
        if (IsLayoutBasedOn(layout, "XRController")) return "Quest";
        if (IsLayoutBasedOn(layout, "DualSenseGamepadHID")) return "PS5";
        if (IsLayoutBasedOn(layout, "DualShock4GamepadHID")) return "PS4";
        if (IsLayoutBasedOn(layout, "SwitchProControllerHID")) return "Switch";
        if (IsLayoutBasedOn(layout, "XInputController")) return "Xbox";
        if (IsLayoutBasedOn(layout, "DualShockGamepad")) return "PS4";

        string described = DetectFromDescription(device.description);
        if (!string.IsNullOrEmpty(described))
        {
            return described;
        }

        // A pad we cannot place still gets pad glyphs rather than a text chip.
        if (device is Gamepad) return "Gamepad";

        return GuessDeviceFromPath(path);
    }

    private static bool IsLayoutBasedOn(string layout, string baseLayout)
    {
        // Returns false for layouts this platform never registered, which is what we
        // want; it only throws on a null or empty argument.
        return !string.IsNullOrEmpty(layout) &&
               InputSystem.IsFirstLayoutBasedOnSecond(layout, baseLayout);
    }

    /// <summary>
    /// Last usable signal when the layout is generic: the product string. On WebGL
    /// this is the browser's gamepad id, which embeds the USB vendor and product ids.
    /// </summary>
    private static string DetectFromDescription(InputDeviceDescription description)
    {
        string blob = ((description.manufacturer ?? "") + " " +
                       (description.product ?? "")).Trim().ToLowerInvariant();
        if (blob.Length == 0)
        {
            return "";
        }

        if (blob.Contains("dualsense")) return "PS5";
        if (blob.Contains("dualshock") || blob.Contains("ps4")) return "PS4";
        if (blob.Contains("pro controller") || blob.Contains("switch")) return "Switch";
        if (blob.Contains("xbox")) return "Xbox";
        if (blob.Contains("oculus") || blob.Contains("quest")) return "Quest";

        // Vendor ids. Sony reuses "Wireless Controller" for both pads, so the
        // DualSense product ids are checked before falling back to PS4 glyphs.
        if (blob.Contains("054c"))
        {
            return blob.Contains("0ce6") || blob.Contains("0df2") ? "PS5" : "PS4";
        }
        if (blob.Contains("045e")) return "Xbox";
        if (blob.Contains("057e")) return "Switch";

        return "";
    }

    private static string GuessDeviceFromPath(string path)
    {
        string s = (path ?? "").ToLowerInvariant();
        if (s.Contains("mouse")) return "Mouse";
        if (s.Contains("keyboard")) return "Keyboard";
        if (s.Contains("touch") && !s.Contains("touchcontroller")) return "Touch";
        if (s.Contains("openxr") || s.Contains("xrcontroller") ||
            s.Contains("touchcontroller") || s.Contains("quest")) return "Quest";
        if (s.Contains("xbox")) return "Xbox";
        if (s.Contains("dualsense")) return "PS5";
        if (s.Contains("dualshock") || s.Contains("ps4")) return "PS4";
        if (s.Contains("switchpro")) return "Switch";
        if (s.Contains("gamepad")) return "Gamepad";
        return "";
    }

    #endregion
}
