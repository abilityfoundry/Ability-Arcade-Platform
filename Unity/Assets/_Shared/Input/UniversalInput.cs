using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.InputSystem.XR;

/// <summary>
/// Device-agnostic button helpers shared by VR and Flat. Calibration and menus
/// adapt to whatever is actually plugged in: XR controllers, keyboard, mouse,
/// gamepad, joystick, or HID. Neither shell filters the other out.
/// </summary>
public static class UniversalInput
{
    /// <summary>
    /// Adds bindings that cover every common button-bearing device. Bindings whose
    /// device is absent simply do not resolve; they do not block the ones that are.
    /// </summary>
    public static void AddAnyButtonBindings(InputAction action)
    {
        if (action == null)
        {
            return;
        }

        action.AddBinding("<Keyboard>/anyKey");
        action.AddBinding("<Mouse>/leftButton");
        action.AddBinding("<Mouse>/rightButton");
        action.AddBinding("<Mouse>/middleButton");
        action.AddBinding("<Mouse>/backButton");
        action.AddBinding("<Mouse>/forwardButton");
        action.AddBinding("<Gamepad>/{Button}");
        action.AddBinding("<Joystick>/{Button}");
        action.AddBinding("<XRController>/{Button}");
        action.AddBinding("<XRController>{LeftHand}/{Button}");
        action.AddBinding("<XRController>{RightHand}/{Button}");
        action.AddBinding("<HID>/{Button}");
    }

    public static InputAction CreateAnyButtonAction(string name)
    {
        var action = new InputAction(name, InputActionType.Button);
        AddAnyButtonBindings(action);
        return action;
    }

    /// <summary>
    /// Fires for the first physical button in each input event, on any connected
    /// device. Keyboard reports the synthetic <c>anyKey</c> first; that is resolved
    /// to the real key so calibration is not silently dropped.
    /// </summary>
    public static IDisposable ListenAnyPress(Action<InputControl> onPress)
    {
        return InputSystem.onAnyButtonPress.Call(control =>
        {
            InputControl resolved = ResolvePhysicalButton(control);
            if (resolved != null)
            {
                onPress(resolved);
            }
        });
    }

    /// <summary>
    /// Fallback for frames where <see cref="InputSystem.onAnyButtonPress"/> does not
    /// fire (UI Submit, editor focus quirks). Returns the first button that went
    /// down this frame, or null.
    /// </summary>
    public static InputControl PollAnyButtonDown()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
        {
            KeyControl key = FirstPressedKey(keyboard);
            if (key != null)
            {
                return key;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame) return mouse.leftButton;
            if (mouse.rightButton.wasPressedThisFrame) return mouse.rightButton;
            if (mouse.middleButton.wasPressedThisFrame) return mouse.middleButton;
            if (mouse.forwardButton.wasPressedThisFrame) return mouse.forwardButton;
            if (mouse.backButton.wasPressedThisFrame) return mouse.backButton;
        }

        foreach (InputDevice device in InputSystem.devices)
        {
            if (device == null || !device.added || device is Keyboard || device is Mouse)
            {
                continue;
            }

            ButtonControl pressed = FirstPressedButton(device);
            if (pressed != null)
            {
                return pressed;
            }
        }

        return null;
    }

    /// <summary>
    /// Replaces every binding with a single path so one physical press cannot
    /// fire performed once per listed key (the shared asset enumerates them all).
    /// </summary>
    public static void BindActionToPath(InputAction action, string path)
    {
        if (action == null)
        {
            return;
        }

        bool wasEnabled = action.enabled;
        action.Disable();
        action.RemoveAllBindingOverrides();
        for (int i = action.bindings.Count - 1; i >= 0; i--)
        {
            action.ChangeBinding(i).Erase();
        }

        if (!string.IsNullOrEmpty(path))
        {
            action.AddBinding(ToBindingPath(path));
        }

        if (wasEnabled && !string.IsNullOrEmpty(path))
        {
            action.Enable();
        }
    }

    public static string ToBindingPath(string path)
    {
        if (string.IsNullOrEmpty(path) || path[0] != '/')
        {
            return path;
        }

        int slash = path.IndexOf('/', 1);
        if (slash <= 1)
        {
            return path;
        }

        InputControl control = InputSystem.FindControl(path);
        if (control == null)
        {
            // The exact device path is safer than treating a device name as a
            // layout name (Quest's two names are different).
            return path;
        }

        string usage = "";
        foreach (var deviceUsage in control.device.usages)
        {
            string hand = deviceUsage.ToString();
            if (hand == "LeftHand" || hand == "RightHand")
            {
                usage = "{" + hand + "}";
                break;
            }
        }
        return "<" + control.device.layout + ">" + usage + "/" +
               path.Substring(slash + 1);
    }

    public static bool IsControlPressed(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        InputControl control = InputSystem.FindControl(path) ??
                               InputSystem.FindControl(ToBindingPath(path));
        return control is ButtonControl button && IsPressButton(button) && button.isPressed;
    }

    /// <summary>
    /// Tab is the browser's key for moving focus through the page and out of the
    /// game, so it can never be a player's button: no "any button" listener reports
    /// it, which keeps it out of calibration and everything else.
    /// </summary>
    public static bool IsReservedForBrowser(InputControl control)
    {
        return control is KeyControl key && key.keyCode == Key.Tab;
    }

    private static InputControl ResolvePhysicalButton(InputControl control)
    {
        if (control == null)
        {
            return null;
        }

        if (control.name == "anyKey")
        {
            return FirstPressedKey(control.device as Keyboard);
        }

        if (IsReservedForBrowser(control))
        {
            return null;
        }

        return control is ButtonControl button && IsPressButton(button) ? button : null;
    }

    private static KeyControl FirstPressedKey(Keyboard keyboard)
    {
        if (keyboard == null)
        {
            return null;
        }

        foreach (KeyControl key in keyboard.allKeys)
        {
            if (key != null && key.wasPressedThisFrame && !IsReservedForBrowser(key))
            {
                return key;
            }
        }

        return null;
    }

    private static ButtonControl FirstPressedButton(InputDevice device)
    {
        foreach (InputControl control in device.allControls)
        {
            if (control is ButtonControl button &&
                IsPressButton(button) &&
                button.wasPressedThisFrame)
            {
                return button;
            }
        }

        return null;
    }

    public static bool IsPressButton(InputControl control)
    {
        if (!(control is ButtonControl button) || button.name == "anyKey" ||
            IsNonPressName(button.name))
        {
            return false;
        }

        if (!(button.device is XRController))
        {
            return true;
        }

        // OpenXR exposes pose/isTracked, proximity and touch sensors as buttons.
        // Only direct physical click/press controls can be calibrated.
        if (button.parent != button.device)
        {
            return false;
        }
        string name = button.name;
        return name.EndsWith("button", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith("pressed", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith("clicked", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("button", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsNonPressSensorPath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }
        int slash = path.LastIndexOf('/');
        return path.IndexOf("/devicepose/", StringComparison.OrdinalIgnoreCase) >= 0 ||
               path.IndexOf("/pointer/", StringComparison.OrdinalIgnoreCase) >= 0 ||
               IsNonPressName(path.Substring(slash + 1));
    }

    private static bool IsNonPressName(string name)
    {
        return name.EndsWith("touched", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith("touch", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith("proximity", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith("tracked", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("menu", StringComparison.OrdinalIgnoreCase) ||
               name.IndexOf("systembutton", StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("settingsbutton", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
