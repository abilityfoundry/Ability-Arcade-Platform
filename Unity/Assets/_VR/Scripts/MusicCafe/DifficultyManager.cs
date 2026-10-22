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
        t.text = XogoCopy.Get(XogoCopy.Key.MashEasyOn);
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.TurnOnEasyMode();
        }
    }

    public void SwitchToNormalMode() {
        t.text = XogoCopy.Get(XogoCopy.Key.MashEasyOff);
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.TurnOffEasyMode();
        }

    }
}
