using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class KeyboardBackspaceButton : BaseButton
{
    public TMP_InputField inputField;

  
    public Color normalBgColor, highlightedBgColor, normalTextColor, highlightedTextColor;


    public void OnBackspacePress()
    {
        int pos = inputField.caretPosition;

        if (pos > 0)
        {
            inputField.text = inputField.text.Remove(pos - 1, 1);  // Delete the character before the caret
            inputField.caretPosition = pos - 1;  // Move the caret back one position
        }
    
    }
    public override void Highlighted()
    {

        bgImage.color = highlightedBgColor;
        txt.color = highlightedTextColor;
        Debug.Log("Highlight the current option");
    }

    public override void DeHighlighted()
    {
        bgImage.color = normalBgColor;
        txt.color = normalTextColor;
        Debug.Log("Remove highlight from the current option");
    }

}
