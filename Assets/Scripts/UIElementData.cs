using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIElementData
{
    public Graphic graphic;
    public float originalAlpha;

    public UIElementData(Graphic graphic, float originalAlpha)
    {
        this.graphic = graphic;
        this.originalAlpha = originalAlpha;
    }
}