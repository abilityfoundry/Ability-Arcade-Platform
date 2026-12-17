using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Turns the one or two controls the player calibrated into the three menu
/// intents: move to the next item, move to the previous one, and confirm.
///
/// The mapping per <see cref="BindingCalibrator.InputMode"/>:
///
/// <list type="table">
/// <item><term>SingleButtonHolding</term><description>tap = next, double tap = previous, hold = confirm</description></item>
/// <item><term>SingleButtonLite</term><description>tap = next, double tap = confirm</description></item>
/// <item><term>DualButtonHolding</term><description>primary tap = next, secondary = previous, hold = confirm</description></item>
/// <item><term>DualButtonLite</term><description>primary tap = next, secondary = confirm</description></item>
/// </list>
///
/// The two Lite modes have no "previous", which is why every menu list has to be a
/// cycle with its own way out.
///
/// On top of that sits a fixed layer for players without a switch. It maps keys
/// that mean "cycle", not a direction, onto the same intents, so it is correct in
/// every scene without knowing how that scene is laid out:
///
/// <list type="table">
/// <item><term>Next</term><description>Right or Down arrow, D-pad right or down</description></item>
/// <item><term>Previous</term><description>Left or Up arrow, D-pad left or up</description></item>
/// <item><term>Confirm</term><description>Enter, Space, A (immediate, no hold)</description></item>
/// <item><term>Back</term><description>Escape, B</description></item>
/// </list>
///
/// A control the player calibrated as their switch keeps its switch meaning; the
/// fixed layer ignores it. The arrows are only another way to send next and
/// previous: where those lead is still each screen's own links. Tab is left to
/// the browser. WASD and the sticks are not mapped.
/// </summary>
public class MenuInputRouter : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("Optional. Scene references may still assign PlayerControls; the router " +
             "listens to every connected button device on its own.")]
    [SerializeField] private InputActionAsset actionsAsset;

    [SerializeField] private string actionMapName = "DynamicControls";
    [SerializeField] private string primaryActionName = "PrimaryAction";
    [SerializeField] private string secondaryActionName = "SecondaryAction";

    public event Action MoveNext;
    public event Action MovePrevious;
    public event Action Confirm;

    /// <summary>Raw primary press, before the tap/hold mapping. Used by OneTap and MultiReact.</summary>
    public event Action PrimaryPressed;

    /// <summary>Raw primary release, before the tap/hold mapping.</summary>
    public event Action PrimaryReleased;

    /// <summary>Fires each frame the confirm hold is charging; the value is 0..1.</summary>
    public event Action<float> ChargeProgress;

    /// <summary>Fires when a charge stops, whether it completed or was abandoned.</summary>
    public event Action ChargeEnded;

    /// <summary>Escape or B. Only the fixed layer has it; switches use a "Back" row.</summary>
    public event Action Back;

    /// <summary>The player moved to a different kind of device, so hints should redraw.</summary>
    public event Action DeviceChanged;

    /// <summary>
    /// An arrow key, WASD, D-pad or stick was pressed. They do nothing yet, so the
    /// screen can say which keys do move.
    /// </summary>
    public event Action DirectionPressed;

    /// <summary>
    /// Standard only: the same control with no meaning was pressed three times in a
    /// row, which is what someone with a single switch would do. Carries its name.
    /// </summary>
    public event Action<string> RescueOffered;

    /// <summary>The player pressed that control once more: set it up as a switch.</summary>
    public event Action RescueAccepted;

    /// <summary>The player did something else instead, so the offer is withdrawn.</summary>
    public event Action RescueCancelled;

    private const int RescuePresses = 3;

    private InputAction primaryAction;
    private InputAction secondaryAction;

    private InputAction standardNext;
    private InputAction standardPrevious;
    private InputAction standardConfirm;
    private InputAction standardBack;
    private bool standardConfirmHeld;
    private IDisposable anyPress;
    private string rescuePath;
    private int rescueCount;

    private BindingCalibrator.InputMode mode;
    private float holdTime;
    private float tapWindow;

    private bool primaryHeld;
    private float pressTime;
    private bool holdFired;
    private bool tapPending;
    private float lastReleaseTime;
    private bool doubleTapHandled;

    /// <summary>Confirm is a sustained press rather than a second tap.</summary>
    private bool UsesHold =>
        mode == BindingCalibrator.InputMode.SingleButtonHolding ||
        mode == BindingCalibrator.InputMode.DualButtonHolding;

    /// <summary>A second quick tap means something, so a single tap has to wait.</summary>
    private bool UsesDoubleTap =>
        mode == BindingCalibrator.InputMode.SingleButtonHolding ||
        mode == BindingCalibrator.InputMode.SingleButtonLite;

    private bool UsesSecondary =>
        mode == BindingCalibrator.InputMode.DualButtonHolding ||
        mode == BindingCalibrator.InputMode.DualButtonLite;

    /// <summary>False in the two Lite modes, so the UI can hide a "go back" hint.</summary>
    public bool HasPreviousAction =>
        InputProfile.IsStandard ||
        mode == BindingCalibrator.InputMode.SingleButtonHolding ||
        mode == BindingCalibrator.InputMode.DualButtonHolding;

    public BindingCalibrator.InputMode Mode => mode;

    private void Awake()
    {
        BindActions(actionsAsset);
    }

    /// <summary>
    /// Assigns an optional actions asset and wires callbacks. Safe to call from
    /// another component's Awake after <c>AddComponent</c>. The asset is not
    /// required: uncalibrated play listens to every connected button device.
    /// </summary>
    public void BindActions(InputActionAsset asset)
    {
        actionsAsset = asset;
        RefreshFromProfile();
    }

    /// <summary>
    /// Reapplies the calibrated bindings and timings. The Editor injects Enter/Space
    /// when a game scene is Played with no calibration; player builds never do that.
    /// Uncalibrated players keep every connected button device.
    /// </summary>
    public void RefreshFromProfile()
    {
        InputProfile.ApplyEditorPlayDefaultsIfNeeded();

        mode = InputProfile.IsCalibrated
            ? InputProfile.Mode
            : BindingCalibrator.InputMode.SingleButtonHolding;

        holdTime = InputProfile.EffectiveHoldTime;
        tapWindow = InputProfile.EffectiveTapWindow;

        if (primaryAction != null)
        {
            primaryAction.performed -= OnPrimaryPressed;
            primaryAction.canceled -= OnPrimaryReleased;
        }
        if (secondaryAction != null)
        {
            secondaryAction.performed -= OnSecondaryPressed;
        }

        // An uncalibrated Switch session listens to every button. Standard has no
        // primary at all: only the fixed keys act.
        RebuildAction(ref primaryAction, "Primary",
            InputProfile.HasPrimary ? InputProfile.PrimaryPath : "",
            useAnyDevice: !InputProfile.HasPrimary && !InputProfile.IsStandard);
        RebuildAction(ref secondaryAction, "Secondary",
            InputProfile.SecondaryPath,
            useAnyDevice: false);

        if (primaryAction != null)
        {
            primaryAction.performed -= OnPrimaryPressed;
            primaryAction.canceled -= OnPrimaryReleased;
            primaryAction.performed += OnPrimaryPressed;
            primaryAction.canceled += OnPrimaryReleased;
            primaryAction.Enable();
        }

        if (UsesSecondary && !string.IsNullOrEmpty(InputProfile.SecondaryPath))
        {
            secondaryAction.performed -= OnSecondaryPressed;
            secondaryAction.performed += OnSecondaryPressed;
            secondaryAction.Enable();
        }
        else
        {
            secondaryAction?.Disable();
        }

        RebuildStandardLayer();
        ResetPressState();
    }

    #region Fixed keyboard and controller layer

    /// <summary>
    /// The fixed layer is on for Standard, and for a calibrated switch so a caretaker
    /// can help from the keyboard. It stays off while every button is still the
    /// uncalibrated "any button", where these keys would fire twice.
    /// </summary>
    private bool StandardLayerActive => InputProfile.IsStandard || InputProfile.HasPrimary;

    private void RebuildStandardLayer()
    {
        DisposeStandardLayer();
        if (!StandardLayerActive)
        {
            return;
        }

        standardNext = StandardAction("StandardNext", OnStandardNext, null,
            "<Keyboard>/rightArrow", "<Keyboard>/downArrow",
            "<Gamepad>/dpad/right", "<Gamepad>/dpad/down");
        standardPrevious = StandardAction("StandardPrevious", OnStandardPrevious, null,
            "<Keyboard>/leftArrow", "<Keyboard>/upArrow",
            "<Gamepad>/dpad/left", "<Gamepad>/dpad/up");
        standardConfirm = StandardAction("StandardConfirm", OnStandardConfirmDown, OnStandardConfirmUp,
            "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Keyboard>/space", "<Gamepad>/buttonSouth");
        standardBack = StandardAction("StandardBack", OnStandardBack, null,
            "<Keyboard>/escape", "<Gamepad>/buttonEast");

        if (InputProfile.IsStandard)
        {
            anyPress = UniversalInput.ListenAnyPress(OnAnyPressInStandard);
        }

        // Not isActiveAndEnabled: that is false until OnEnable has run, and Awake
        // calls this first. OnEnable enables the layer again, which is harmless.
        if (enabled && gameObject.activeInHierarchy)
        {
            EnableStandardLayer(true);
        }
    }

    private static InputAction StandardAction(string name,
        Action<InputAction.CallbackContext> pressed,
        Action<InputAction.CallbackContext> released,
        params string[] bindings)
    {
        var action = new InputAction(name, InputActionType.Button);
        foreach (string binding in bindings)
        {
            action.AddBinding(binding);
        }
        action.performed += pressed;
        if (released != null)
        {
            action.canceled += released;
        }
        return action;
    }

    private void EnableStandardLayer(bool enable)
    {
        foreach (InputAction action in new[] { standardNext, standardPrevious, standardConfirm, standardBack })
        {
            if (action == null)
            {
                continue;
            }
            if (enable)
            {
                action.Enable();
            }
            else
            {
                action.Disable();
            }
        }
    }

    private void DisposeStandardLayer()
    {
        anyPress?.Dispose();
        anyPress = null;
        foreach (InputAction action in new[] { standardNext, standardPrevious, standardConfirm, standardBack })
        {
            if (action != null)
            {
                action.Disable();
                action.Dispose();
            }
        }
        standardNext = standardPrevious = standardConfirm = standardBack = null;
        standardConfirmHeld = false;
        rescuePath = null;
        rescueCount = 0;
    }

    /// <summary>
    /// False for a control the player calibrated as a switch: that press already
    /// went through the tap / hold mapping and must not also act as a fixed key.
    /// </summary>
    private bool AcceptStandard(InputControl control)
    {
        if (control == null || IsAccessControl(control))
        {
            return false;
        }
        NoteDevice(control);
        CancelRescue();
        return true;
    }

    /// <summary>True when this control is one the player calibrated as their switch.</summary>
    public static bool IsAccessControl(InputControl control)
    {
        return control != null &&
               (Matches(control, InputProfile.PrimaryPath) ||
                Matches(control, InputProfile.SecondaryPath));
    }

    /// <summary>
    /// Calibration stores a control path ("/Keyboard/space"); the Editor fallback
    /// stores a binding ("&lt;Keyboard&gt;/enter"). Both have to match the same key.
    /// </summary>
    private static bool Matches(InputControl control, string stored)
    {
        if (string.IsNullOrEmpty(stored))
        {
            return false;
        }
        if (stored[0] == '/')
        {
            return string.Equals(control.path, stored, StringComparison.OrdinalIgnoreCase);
        }
        return InputControlPath.Matches(stored, control);
    }

    private void NoteDevice(InputControl control)
    {
        string device = BindingCalibrator.DetectDeviceType(control.path, control.device);
        if (string.IsNullOrEmpty(device) || device == InputProfile.LastStandardDevice)
        {
            return;
        }
        InputProfile.LastStandardDevice = device;
        DeviceChanged?.Invoke();
    }

    private void OnStandardNext(InputAction.CallbackContext context)
    {
        if (AcceptStandard(context.control))
        {
            MoveNext?.Invoke();
        }
    }

    private void OnStandardPrevious(InputAction.CallbackContext context)
    {
        if (AcceptStandard(context.control))
        {
            MovePrevious?.Invoke();
        }
    }

    private void OnStandardConfirmDown(InputAction.CallbackContext context)
    {
        if (!AcceptStandard(context.control))
        {
            return;
        }
        // One-tap games listen to the raw press; everything else to Confirm.
        standardConfirmHeld = true;
        PrimaryPressed?.Invoke();
        Confirm?.Invoke();
    }

    private void OnStandardConfirmUp(InputAction.CallbackContext context)
    {
        if (!standardConfirmHeld)
        {
            return;
        }
        standardConfirmHeld = false;
        PrimaryReleased?.Invoke();
    }

    private void OnStandardBack(InputAction.CallbackContext context)
    {
        if (AcceptStandard(context.control))
        {
            Back?.Invoke();
        }
    }

    /// <summary>
    /// Standard only. Someone who landed here with a single switch can only keep
    /// pressing it, and it means nothing. After three presses offer to set it up.
    /// </summary>
    private void OnAnyPressInStandard(InputControl control)
    {
        // Pointing is its own layer, and the fixed keys are handled by their actions.
        if (control == null || control.device is Pointer || IsStandardKey(control) || IsModifier(control))
        {
            return;
        }

        NoteDevice(control);
        string name = string.IsNullOrEmpty(control.displayName)
            ? control.name.ToUpperInvariant()
            : control.displayName.ToUpperInvariant();
        HandleUnmapped(control.path, name, IsDirection(control));
    }

    private void HandleUnmapped(string id, string displayName, bool direction)
    {
        if (direction)
        {
            CancelRescue();
            DirectionPressed?.Invoke();
            return;
        }

        if (id == rescuePath)
        {
            rescueCount++;
        }
        else
        {
            bool hadOffer = rescueCount >= RescuePresses;
            rescuePath = id;
            rescueCount = 1;
            if (hadOffer)
            {
                RescueCancelled?.Invoke();
            }
        }

        if (rescueCount == RescuePresses)
        {
            RescueOffered?.Invoke(displayName);
        }
        else if (rescueCount > RescuePresses)
        {
            rescuePath = null;
            rescueCount = 0;
            RescueAccepted?.Invoke();
        }
    }

    private void CancelRescue()
    {
        bool hadOffer = rescueCount >= RescuePresses;
        rescuePath = null;
        rescueCount = 0;
        if (hadOffer)
        {
            RescueCancelled?.Invoke();
        }
    }

    public static bool IsStandardKey(InputControl control)
    {
        string name = control.name;
        if (control.device is Keyboard)
        {
            return name == "enter" || name == "numpadEnter" || name == "space" || name == "escape" ||
                   name == "upArrow" || name == "downArrow" || name == "leftArrow" || name == "rightArrow";
        }
        if (control.device is Gamepad)
        {
            string parent = control.parent != null ? control.parent.name : "";
            return name == "buttonSouth" || name == "buttonEast" || parent == "dpad";
        }
        return false;
    }

    public static bool IsDirection(InputControl control)
    {
        string name = control.name;
        if (control.device is Keyboard)
        {
            return name == "w" || name == "a" || name == "s" || name == "d";
        }
        string parent = control.parent != null ? control.parent.name : "";
        return parent == "leftStick" || parent == "rightStick" || parent == "hat";
    }

    private static bool IsModifier(InputControl control)
    {
        if (!(control.device is Keyboard))
        {
            return false;
        }
        string name = control.name;
        return name.EndsWith("Shift") || name.EndsWith("Ctrl") || name.EndsWith("Alt") ||
               name.EndsWith("Meta") || name == "capsLock" || name == "contextMenu";
    }

    #endregion

    private static void RebuildAction(ref InputAction action, string name, string path, bool useAnyDevice)
    {
        if (action != null)
        {
            action.Disable();
            action.Dispose();
            action = null;
        }

        if (!useAnyDevice && string.IsNullOrEmpty(path))
        {
            return;
        }

        action = new InputAction(name, InputActionType.Button);
        if (useAnyDevice)
        {
            UniversalInput.AddAnyButtonBindings(action);
        }
        else
        {
            action.AddBinding(UniversalInput.ToBindingPath(path));
        }
    }

    private void OnEnable()
    {
        if (primaryAction == null)
        {
            RefreshFromProfile();
        }
        primaryAction?.Enable();
        if (UsesSecondary)
        {
            secondaryAction?.Enable();
        }
        EnableStandardLayer(true);
    }

    private void OnDisable()
    {
        primaryAction?.Disable();
        secondaryAction?.Disable();
        EnableStandardLayer(false);
        if (standardConfirmHeld)
        {
            standardConfirmHeld = false;
            PrimaryReleased?.Invoke();
        }
        ResetPressState();
    }

    private void OnDestroy()
    {
        DisposeStandardLayer();
        if (primaryAction != null)
        {
            primaryAction.performed -= OnPrimaryPressed;
            primaryAction.canceled -= OnPrimaryReleased;
            primaryAction.Dispose();
            primaryAction = null;
        }
        if (secondaryAction != null)
        {
            secondaryAction.performed -= OnSecondaryPressed;
            secondaryAction.Dispose();
            secondaryAction = null;
        }
    }

    private void Update()
    {
        if (primaryHeld && UsesHold && !holdFired && !doubleTapHandled)
        {
            float held = Time.unscaledTime - pressTime;
            ChargeProgress?.Invoke(holdTime > 0f ? held / holdTime : 0f);
            if (held >= holdTime)
            {
                holdFired = true;
                // Confirm before ChargeEnded so listeners can PlayHoldFinish /
                // ShowSuccess on the filled ring. ChargeEnded on success would
                // ClearCharge/CancelCharge and skip the checkmark feedback.
                Confirm?.Invoke();
            }
        }

        // A deferred tap: the double-tap window has passed without a second press.
        if (tapPending && !primaryHeld && Time.unscaledTime - lastReleaseTime >= tapWindow)
        {
            tapPending = false;
            MoveNext?.Invoke();
        }
    }

    private void OnPrimaryPressed(InputAction.CallbackContext context)
    {
        if (!UniversalInput.IsPressButton(context.control)) return;
        PrimaryPressed?.Invoke();

        primaryHeld = true;
        pressTime = Time.unscaledTime;
        holdFired = false;

        if (!UsesDoubleTap || !tapPending)
        {
            return;
        }

        if (Time.unscaledTime - lastReleaseTime > tapWindow)
        {
            return;
        }

        // Second tap inside the player's own window: this press is a double tap, so
        // it must not also charge a hold or queue another move.
        tapPending = false;
        doubleTapHandled = true;

        if (mode == BindingCalibrator.InputMode.SingleButtonHolding)
        {
            MovePrevious?.Invoke();
        }
        else
        {
            Confirm?.Invoke();
        }
    }

    private void OnPrimaryReleased(InputAction.CallbackContext context)
    {
        if (!UniversalInput.IsPressButton(context.control)) return;
        PrimaryReleased?.Invoke();

        primaryHeld = false;

        if (doubleTapHandled)
        {
            doubleTapHandled = false;
            ChargeEnded?.Invoke();
            return;
        }

        if (holdFired)
        {
            holdFired = false;
            // Successful hold already confirmed; do not ClearCharge here — the
            // UI keeps the ring for the checkmark, then clears after navigating.
            return;
        }

        ChargeEnded?.Invoke();

        if (UsesDoubleTap)
        {
            // Hold the move back: a second tap arriving shortly would mean something
            // else. The VR original moves immediately and then undoes it, which in a
            // Lite setup confirms whichever item the stray move landed on.
            tapPending = true;
            lastReleaseTime = Time.unscaledTime;
            return;
        }

        MoveNext?.Invoke();
    }

    private void OnSecondaryPressed(InputAction.CallbackContext context)
    {
        if (!UniversalInput.IsPressButton(context.control)) return;
        if (mode == BindingCalibrator.InputMode.DualButtonHolding)
        {
            MovePrevious?.Invoke();
        }
        else if (mode == BindingCalibrator.InputMode.DualButtonLite)
        {
            Confirm?.Invoke();
        }
    }

    private void ResetPressState()
    {
        primaryHeld = false;
        holdFired = false;
        tapPending = false;
        doubleTapHandled = false;
        pressTime = 0f;
        lastReleaseTime = 0f;
    }
}
