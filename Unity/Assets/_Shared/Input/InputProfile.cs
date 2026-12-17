using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Calibration result plus the small amount of session state every menu and game
/// needs. Static fields survive <c>SceneManager.LoadScene</c>, so neither shell
/// keeps a DontDestroyOnLoad input god-object.
/// </summary>
public static class InputProfile
{
    public enum GameInputMode
    {
        None,
        Regular,
        OneTap,
        MultiReact,
        Other
    }

    /// <summary>
    /// How the player drives the game. Switch is one or two calibrated buttons.
    /// Standard is a keyboard, controller or mouse with fixed keys and no calibration.
    /// </summary>
    public enum InputScheme
    {
        Switch,
        Standard
    }

    public static InputScheme Scheme { get; private set; } = InputScheme.Switch;

    public static bool IsStandard => Scheme == InputScheme.Standard;

    /// <summary>
    /// Device kind of the last standard input, e.g. "Keyboard" or "Xbox". Hints use
    /// it to name the keys the player is actually pressing.
    /// </summary>
    public static string LastStandardDevice
    {
        get => lastStandardDevice;
        set
        {
            if (lastStandardDevice == value)
            {
                return;
            }
            lastStandardDevice = value;
            Changed?.Invoke();
        }
    }

    private static string lastStandardDevice = "Keyboard";

    /// <summary>
    /// The buttons or the device to show changed. Labels that draw a button's icon
    /// redraw on this instead of every frame.
    /// </summary>
    public static event System.Action Changed;

    public static BindingCalibrator.InputMode Mode { get; private set; } =
        BindingCalibrator.InputMode.Uninitialized;

    /// <summary>Measured hold length used as the confirm duration. Should be easy to repeat, not a maximum.</summary>
    public static float HoldTime { get; private set; }

    /// <summary>The player's own gap between two taps, used as the double-tap window.</summary>
    public static float TapDuration { get; private set; }

    public static bool CanHold { get; private set; } = true;

    /// <summary>Input System control paths, e.g. "/Keyboard/space".</summary>
    public static string PrimaryPath { get; private set; } = "";
    public static string SecondaryPath { get; private set; } = "";

    /// <summary>Display names, e.g. "SPACE" or "RIGHTTRIGGER", used by glyph labels.</summary>
    public static string PrimaryButtonName { get; private set; } = "";
    public static string SecondaryButtonName { get; private set; } = "";

    /// <summary>Device kind driving the icon sheet, e.g. "Keyboard" or "PS5".</summary>
    public static string PrimaryDevice { get; private set; } = "";
    public static string SecondaryDevice { get; private set; } = "";

    /// <summary>True once the player has a working setup: a calibrated switch, or Standard.</summary>
    public static bool IsCalibrated =>
        Mode != BindingCalibrator.InputMode.Uninitialized || IsStandard;

    /// <summary>
    /// True when the Editor filled in Enter/Space because this Play session never
    /// ran calibration. Always false in player builds.
    /// </summary>
    public static bool IsEditorFallback { get; private set; }

    /// <summary>True once the player has bound a first button, before the flow ends.</summary>
    public static bool HasPrimary => !string.IsNullOrEmpty(PrimaryPath);

    /// <summary>Which interaction the current scene wants: items, UI, one-tap, or runner.</summary>
    public static GameInputMode currentGameInputMode = GameInputMode.None;

    /// <summary>0..hold seconds of the current confirm charge, for progress rings.</summary>
    public static float timePressed;

    /// <summary>True while a panel is tweening, so navigation does not steal the highlight.</summary>
    public static bool isAnimating;

    /// <summary>True while the calibration summary is waiting for a practice next/back.</summary>
    public static bool isTutorialMove;

    public static bool moveNextFinished;
    public static bool moveLastFinished;

    /// <summary>
    /// Live calibration step, or Finished once the calibrator has left the scene.
    /// </summary>
    public static BindingCalibrator.SettingState CurrentSettingState =>
        BindingCalibrator.Instance != null
            ? BindingCalibrator.Instance.CurrentSettingState
            : BindingCalibrator.SettingState.Finished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Clear();
    }

    public static void SetPrimary(string path, string buttonName, string device)
    {
        PrimaryPath = path;
        PrimaryButtonName = buttonName;
        PrimaryDevice = device;
        Changed?.Invoke();
    }

    public static void SetSecondary(string path, string buttonName, string device)
    {
        SecondaryPath = path;
        SecondaryButtonName = buttonName;
        SecondaryDevice = device;
        Changed?.Invoke();
    }

    public static void Complete(BindingCalibrator.InputMode mode, float holdTime,
                                float tapDuration, bool canHold)
    {
        Mode = mode;
        HoldTime = holdTime;
        TapDuration = tapDuration;
        CanHold = canHold;
        Changed?.Invoke();
    }

    /// <summary>
    /// The player chose keyboard, controller or mouse. Nothing is measured and no
    /// button is bound: the fixed keys in <see cref="MenuInputRouter"/> do the work.
    /// </summary>
    public static void CompleteStandard()
    {
        Clear();
        Scheme = InputScheme.Standard;
        Changed?.Invoke();
    }

    /// <summary>Restores a PlayerSave calibration blob into this session.</summary>
    public static void ApplySaved(PlayerSaveCalibration calibration)
    {
        if (calibration == null || !calibration.HasBinding)
        {
            return;
        }

        if (calibration.IsStandard)
        {
            CompleteStandard();
            return;
        }

        // Older calibrations could bind a Quest capacitive touch sensor before
        // the press-only filter existed. Do not restore an unusable binding.
        if (UniversalInput.IsNonPressSensorPath(calibration.primaryPath) ||
            UniversalInput.IsNonPressSensorPath(calibration.secondaryPath))
        {
            return;
        }

        if (!System.Enum.TryParse(calibration.mode, out BindingCalibrator.InputMode mode) ||
            mode == BindingCalibrator.InputMode.Uninitialized)
        {
            return;
        }

        SetPrimary(calibration.primaryPath, calibration.primaryButtonName, calibration.primaryDevice);
        SetSecondary(calibration.secondaryPath, calibration.secondaryButtonName, calibration.secondaryDevice);
        Complete(mode, calibration.holdTime, calibration.tapDuration, calibration.canHold);
        IsEditorFallback = false;
    }

    public static void CaptureTo(PlayerSaveCalibration calibration)
    {
        if (calibration == null)
        {
            return;
        }

        calibration.scheme = Scheme.ToString();
        calibration.mode = Mode.ToString();
        calibration.holdTime = HoldTime;
        calibration.tapDuration = TapDuration;
        calibration.canHold = CanHold;
        calibration.primaryPath = PrimaryPath ?? "";
        calibration.secondaryPath = SecondaryPath ?? "";
        calibration.primaryButtonName = PrimaryButtonName ?? "";
        calibration.secondaryButtonName = SecondaryButtonName ?? "";
        calibration.primaryDevice = PrimaryDevice ?? "";
        calibration.secondaryDevice = SecondaryDevice ?? "";
    }

    public static void Clear()
    {
        Scheme = InputScheme.Switch;
        lastStandardDevice = "Keyboard";
        Mode = BindingCalibrator.InputMode.Uninitialized;
        HoldTime = 0f;
        TapDuration = 0f;
        CanHold = true;
        PrimaryPath = "";
        SecondaryPath = "";
        PrimaryButtonName = "";
        SecondaryButtonName = "";
        PrimaryDevice = "";
        SecondaryDevice = "";
        IsEditorFallback = false;
        currentGameInputMode = GameInputMode.None;
        timePressed = 0f;
        isAnimating = false;
        isTutorialMove = false;
        moveNextFinished = false;
        moveLastFinished = false;
        Changed?.Invoke();
    }

    /// <summary>
    /// Editor Play Mode only: if this session never went through calibration,
    /// bind Enter (next / hold to confirm) and Space (previous) so a game or menu
    /// scene can be opened directly. Player builds and the calibration scene skip
    /// this — real players still bind their own controls.
    /// </summary>
    public static void ApplyEditorPlayDefaultsIfNeeded()
    {
#if UNITY_EDITOR
        if (IsCalibrated || HasPrimary)
        {
            return;
        }

        if (BindingCalibrator.Instance != null)
        {
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(scene.name) &&
            scene.name.IndexOf("Calibration", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return;
        }

        SetPrimary("<Keyboard>/enter", "ENTER", "Keyboard");
        SetSecondary("<Keyboard>/space", "SPACE", "Keyboard");
        Complete(
            BindingCalibrator.InputMode.DualButtonHolding,
            BindingCalibrator.HoldCalibrationReference,
            0.3f,
            canHold: true);
        IsEditorFallback = true;
#endif
    }

    /// <summary>
    /// True when the two bound controls are the same one, i.e. the player is on a
    /// single-button setup. Kept here so callers do not compare paths themselves.
    /// </summary>
    public static bool IsSingleButton =>
        Mode == BindingCalibrator.InputMode.SingleButtonHolding ||
        Mode == BindingCalibrator.InputMode.SingleButtonLite;

    /// <summary>Hold length to charge against, clamped so an uncalibrated run still works.</summary>
    public static float EffectiveHoldTime =>
        HoldTime > 0f
            ? Mathf.Clamp(HoldTime, BindingCalibrator.MinHoldTime, BindingCalibrator.MaxHoldTime)
            : BindingCalibrator.HoldCalibrationReference;

    /// <summary>
    /// Double-tap window. A floor is applied because a very fast measured tap would
    /// leave a window nobody can hit twice.
    /// </summary>
    public static float EffectiveTapWindow => Mathf.Max(TapDuration, 0.2f);
}
