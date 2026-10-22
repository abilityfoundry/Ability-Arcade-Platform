using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class KeyboardDeleteButton : BaseButton
{
    public TMP_InputField inputField;


    public Color normalBgColor, highlightedBgColor, normalTextColor, highlightedTextColor;


    public void OnDeleteButtonPressed()
    {
        inputField.text = string.Empty; 
        inputField.caretPosition = 0; 
    }

    public override void Highlighted()
    {

        bgImage.color = highlightedBgColor;
        txt.color = highlightedTextColor;
       
    }

    public override void DeHighlighted()
    {
        bgImage.color = normalBgColor;
        txt.color = normalTextColor;
       
    }

}
