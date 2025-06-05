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

    /* ---------- When the user confirms the button (VR “click”) ---------- */
    public override void GoConfirm()
    {
        // Keep the static panel visible (already shown in Highlighted)
        // Hand focus to the first interactive element *inside* that panel
        Transform first = GetFirstActiveChild(staticPanelRoot);
        if (first != null)
        {
            GameManager.currentButton = first.gameObject;
            EventSystem.current.SetSelectedGameObject(first.gameObject);
            first.GetComponent<BaseButton>().Highlighted();
        }
    }
}
