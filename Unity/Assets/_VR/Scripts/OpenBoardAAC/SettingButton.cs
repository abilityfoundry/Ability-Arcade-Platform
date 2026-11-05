using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A left-sidebar button that shows a prefab-based static panel
/// instead of an .obf board when highlighted,
/// and enters that panel on Confirm.
/// </summary>
public class SettingButton : BaseButton
{
    public Color normalBgColor = Color.white;

    [Tooltip("Background color when highlighted.")]
    public Color highlightedBgColor = Color.yellow;

    [Tooltip("Text color when not highlighted.")]
    public Color normalTextColor = Color.black;

    [Tooltip("Text color when highlighted.")]
    public Color highlightedTextColor = Color.black;
    [Header("Static panel this button controls")]
    public GameObject staticPanelRoot;        // drag your purple Grid-Setting panel here

    private OpenBoardUIManager ui => OpenBoardUIManager.instance;
    /* ---------- When the user merely hovers / navigates to the button ---------- */
    public override void Highlighted()
    {
          if (bgImage != null)
            bgImage.color = highlightedBgColor;

        if (txt != null)
            txt.color = highlightedTextColor;
        ui.PreviewStaticPanel(staticPanelRoot);
    }

    public override void DeHighlighted()
    {
         if (bgImage != null)
            bgImage.color = normalBgColor;

        if (txt != null)
            txt.color = normalTextColor;
        ui.HideStaticPanel();
    }

  
    public override void GoConfirm()
    {
        // Call OpenBoardUIManager.EnterStaticPanel to configure navigation links
        ui.EnterStaticPanel(staticPanelRoot);
    }
}
