using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UpdateNarratorText : MonoBehaviour
{

    public TextMeshProUGUI txt;
    private void Awake()
    {
        txt = this.GetComponent<TextMeshProUGUI>();
        if (GameManager.isTTSOn)
        {
            txt.text = "Narrator: ON";

        }
        else
        {
            txt.text = "Narrator: OFF";

        }
    }
}
