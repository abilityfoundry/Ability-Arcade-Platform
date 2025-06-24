using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Button in the GridSettingsPanel. 
/// When confirmed, calls OpenBoardUIManager.SetGrid(...) to switch layout.
/// </summary>
public class GridSettingButton : BaseButton
{
    [Header("Grid Dimensions")]
    [Tooltip("Number of rows to set when this button is confirmed")]
    public int rows = 3;
    [Tooltip("Number of columns to set when this button is confirmed")]
    public int columns = 3;
public Color normalBgColor        = new Color32(100,  80, 200, 255);
    public Color highlightedBgColor   = new Color32( 80, 230, 255, 255);
    public Color normalTextColor      = Color.white;
    public Color highlightedTextColor = Color.white;
  

     public override void Highlighted()
    {
        if (bgImage) bgImage.color = highlightedBgColor;
        if (txt)     txt.color     = highlightedTextColor;
    }
    void Awake()
    {
             if (this.transform.Find("HoldIndicator"))
        {
            HoldIndicator = this.transform.Find("HoldIndicator").gameObject;
        }

        if (HoldIndicator)
        {
            progressCircle = HoldIndicator.GetComponent<Image>();
        }

        // Assign parent and initial positions
        if (ButtonParent == null)
        {
            ButtonParent = this.transform.parent.gameObject;
        }
    }
    public override void DeHighlighted()
    {
        if (bgImage) bgImage.color = normalBgColor;
        if (txt)     txt.color     = normalTextColor;
    }


    /// <summary>
    /// Called by DynamicInputManager when the hold‐to‐confirm animation finishes.
    /// </summary>
    public override void GoConfirm()
    {
      
        
        OpenBoardUIManager.instance.SetGrid(rows, columns);
    }

   
}
