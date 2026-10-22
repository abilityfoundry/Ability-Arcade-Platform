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

    private InputAction primaryAction;
    private InputAction secondaryAction;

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

        RebuildAction(ref primaryAction, "Primary",
            InputProfile.HasPrimary ? InputProfile.PrimaryPath : "",
            useAnyDevice: !InputProfile.HasPrimary);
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

        ResetPressState();
    }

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
    }

    private void OnDisable()
    {
        primaryAction?.Disable();
        secondaryAction?.Disable();
        ResetPressState();
    }

    private void OnDestroy()
    {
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
