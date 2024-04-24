using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UpdateContrastText : MonoBehaviour
{

    public TextMeshProUGUI txt;

    private void Awake()
    {
        txt = this.GetComponent<TextMeshProUGUI>();
        if (GameManager.instance.isColorEnhencedMode)
        {
            txt.text = "High Contrast:" + "\n" + " ON";

        }
        else
        {
            txt.text = "High Contrast:" + "\n" + "OFF";

        }
    }
}
