using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
//using System.Drawing;
using UnityEngine.UI;

public class AACGridButton : BaseButton
{

    public Color normalBgColor, highlightedBgColor, normalTextColor, highlightedTextColor,normalIconColor,highLightedIconColor;
    public GameObject Icons;
    public AACPanelManager apm;
    public AACLoader aacLoader;

    public override void Highlighted()
    {
        Image[] childImages = Icons.GetComponentsInChildren<Image>();

        Debug.Log(this.name + " is being highlighted");
        foreach (Image img in childImages)
        {
            img.color = highLightedIconColor;
        }
        bgImage.color = highlightedBgColor;
        txt.color = highlightedTextColor;

    }

    public override void DeHighlighted()
    {
        Image[] childImages = Icons.GetComponentsInChildren<Image>();

        Debug.Log(this.name + " is being unhighlighted");
        foreach (Image img in childImages)
        {
            img.color = normalIconColor;
        }
        bgImage.color = normalBgColor;
        txt.color = normalTextColor;
    }

    public void SetGrid(int count) {


        aacLoader.maxItemsPerPage = count;
        aacLoader.ReloadUI();
      

    }

   
}
