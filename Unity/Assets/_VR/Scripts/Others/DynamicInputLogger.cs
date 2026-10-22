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
        // 遍历所有连接的设备
        foreach (InputDevice device in InputSystem.devices)
        {
            // 遍历设备上的所有控制（按钮、轴等）
            foreach (InputControl control in device.allControls)
            {
                // 检查该控制是否已触发（即当前值不为默认值）
                if (control is ButtonControl button && button.wasPressedThisFrame)
                {
                    Debug.Log($"Button Pressed: {control.path} on {device.displayName}");
                }
              
            }
        }
    }
}
