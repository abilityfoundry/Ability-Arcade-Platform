using UnityEngine;
using TMPro; // 使用TextMeshPro

public class UIDisplayManager : MonoBehaviour
{
    public TextMeshProUGUI infoText;


    private void Update()
    {
        string primaryActionBinding = DynamicInputManager.instance.GetPrimaryActionBindingPath();
        string secondaryActionBinding = DynamicInputManager.instance.GetSecondActionBindingPath();
        string currentInputMode = DynamicInputManager.instance.GetInputMode();
        string currentSettingState = DynamicInputManager.instance.GetSettingState();
        string holdCapabilityStatus = DynamicInputManager.CanPerformHoldAction ? "Enabled" : "Disabled";


        infoText.text = $"<color=#A8DADC>Hold Threshold:</color> <color=#E9C46A>{DynamicInputManager.HoldTime:F2}s</color>\n" +
                            $"<color=#A8DADC>Tap Duration:</color> <color=#E9C46A>{DynamicInputManager.tapDuration:F2}s</color>\n" +
                            $"<color=#A8DADC>Hold Capability:</color> <color=#E9C46A>{holdCapabilityStatus}</color>\n" +
                            $"<color=#A8DADC>Time Pressed:</color> <color=#E9C46A>{DynamicInputManager.timePressed:F2}s</color>\n" +
                            $"<color=#A8DADC>Time Released:</color> <color=#E9C46A>{DynamicInputManager.timeReleased:F2}s</color>\n" +
                            $"<color=#A8DADC>Primary Action Bound To:</color> <color=#E9C46A>{primaryActionBinding}</color>\n" +
                             $"<color=#A8DADC>Second Action Bound To:</color> <color=#E9C46A>{secondaryActionBinding}</color>\n" +
                             $"<color=#A8DADC>InputMode:</color> <color=#E9C46A>{currentInputMode}</color>\n"+
                             $"<color=#A8DADC>SettingState:</color> <color=#E9C46A>{currentSettingState}</color>";
    }

}