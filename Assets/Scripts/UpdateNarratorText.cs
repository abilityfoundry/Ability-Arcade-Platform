using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UpdateSwitchText : MonoBehaviour
{

    public TextMeshProUGUI txt;

    private void Awake()
    {
        txt = this.GetComponent<TextMeshProUGUI>();
        if (GameManager.isTTSOn)
        {
            txt.text = "Narrator:"+ "\n" + " ON";

        }
        else
        {
            txt.text = "Narrator:" + "\n" + "OFF";

        }
    }
}
