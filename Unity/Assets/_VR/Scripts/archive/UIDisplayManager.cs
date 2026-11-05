using UnityEngine;
using TMPro; // Use TextMeshPro

public class UIDisplayManager : MonoBehaviour
{
    public TextMeshProUGUI infoText;

	private string latestLogLine = string.Empty;

	private void OnEnable()
	{
		Application.logMessageReceived += HandleLogMessage;
	}

	private void OnDisable()
	{
		Application.logMessageReceived -= HandleLogMessage;
	}

    private void Update()
    {
        string primaryActionBinding = InputProfile.PrimaryPath;
        string secondaryActionBinding = InputProfile.SecondaryPath;
        string currentInputMode = InputProfile.Mode.ToString();
        string currentSettingState = InputProfile.CurrentSettingState.ToString();
        string holdCapabilityStatus = InputProfile.CanHold ? "Enabled" : "Disabled";

        infoText.text = $"<color=#A8DADC>Hold Threshold:</color> <color=#E9C46A>{InputProfile.HoldTime:F2}s</color>\n" +
                            $"<color=#A8DADC>Tap Duration:</color> <color=#E9C46A>{InputProfile.TapDuration:F2}s</color>\n" +
                            $"<color=#A8DADC>Hold Capability:</color> <color=#E9C46A>{holdCapabilityStatus}</color>\n" +
                            $"<color=#A8DADC>Time Pressed:</color> <color=#E9C46A>{InputProfile.timePressed:F2}s</color>\n" +
                            $"<color=#A8DADC>Primary Action Bound To:</color> <color=#E9C46A>{primaryActionBinding}</color>\n" +
                             $"<color=#A8DADC>Second Action Bound To:</color> <color=#E9C46A>{secondaryActionBinding}</color>\n" +
                             $"<color=#A8DADC>InputMode:</color> <color=#E9C46A>{currentInputMode}</color>\n"+
                             $"<color=#A8DADC>SettingState:</color> <color=#E9C46A>{currentSettingState}</color>";

		if (!string.IsNullOrEmpty(latestLogLine))
		{
			infoText.text += $"\n<color=#A8DADC>Debug:</color> {latestLogLine}";
		}
    }

	private void HandleLogMessage(string condition, string stackTrace, LogType type)
	{
		string colorTag;
		switch (type)
		{
			case LogType.Warning:
				colorTag = "#E9C46A"; // Yellow
				break;
			case LogType.Error:
			case LogType.Assert:
			case LogType.Exception:
				colorTag = "#E76F51"; // Red
				break;
			default:
				colorTag = "#A8DADC"; // Cyan
				break;
		}

		string line = $"<color={colorTag}>[{type}]</color> {condition}";
		latestLogLine = line;
	}
}