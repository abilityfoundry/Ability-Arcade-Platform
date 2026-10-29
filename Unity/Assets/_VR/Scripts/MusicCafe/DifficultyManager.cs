using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
public class DifficultyManager : MonoBehaviour
{
    public TextMeshProUGUI t;
    private bool isEasy = false;
    public void SwitchMode() {
        if (isEasy)
        {
            SwitchToNormalMode();
            isEasy = false;
        }
        else {
            SwitchToEasyMode();
            isEasy = true;
        }
    }
    public void SwitchToEasyMode() {
        SetLabel(XogoCopy.Get(XogoCopy.Key.MashEasyOn));
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.TurnOnEasyMode();
        }
    }

    public void SwitchToNormalMode() {
        SetLabel(XogoCopy.Get(XogoCopy.Key.MashEasyOff));
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.TurnOffEasyMode();
        }

    }

    // Narration reads the button's tag, so it must follow the label.
    private void SetLabel(string label) {
        t.text = label;
        var button = GetComponent<BaseButton>();
        if (button != null) button.tag = label;
    }
}
