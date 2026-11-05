using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class DynamicInputLogger : MonoBehaviour
{
    [SerializeField] private bool logButtonPresses;

    void Update()
    {
        if (!logButtonPresses)
        {
            return;
        }
        // Iterate over all connected devices
        foreach (InputDevice device in InputSystem.devices)
        {
            // Iterate over all device controls (buttons, axes, etc.)
            foreach (InputControl control in device.allControls)
            {
                // Check whether the control is actuated (its current value differs from the default)
                if (control is ButtonControl button && button.wasPressedThisFrame)
                {
                    Debug.Log($"Button Pressed: {control.path} on {device.displayName}");
                }
              
            }
        }
    }
}
