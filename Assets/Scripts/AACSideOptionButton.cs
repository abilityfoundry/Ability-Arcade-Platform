using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AACSideOptionButton : BaseButton
{

  
    public Color normalBgColor, highlightedBgColor,normalTextColor, highlightedTextColor;
    public GameObject parentButton;
  

    public override void Highlighted()
    {
        SetBgColor(highlightedBgColor);
        txt.color = highlightedTextColor;
    }

    public override void DeHighlighted()
    {
        SetBgColor(normalBgColor);
        txt.color = normalTextColor;
    }

    private void SetBgColor(Color color)
    {
        if (bgImage != null)
        {
            bgImage.color = color;
        }
        else
        {
            Debug.LogWarning("bgImage is not set or not an Image component.");
        }
    }

}
