using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UpdateFocusText : MonoBehaviour
{

    public TextMeshProUGUI txt;

    private void Awake()
    {
        txt = this.GetComponent<TextMeshProUGUI>();
        if (GameManager.instance.IsDesaturated)
        {
            txt.text = "Focus Mode:" + "\n" + " ON";

        }
        else
        {
            txt.text = "Focus Mode:" + "\n" + "OFF";

        }
    }
}
