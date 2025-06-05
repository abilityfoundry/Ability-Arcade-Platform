
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.IO;


[RequireComponent(typeof(Button))]          // make 100 % sure we have a Button
public class CategoryButton : BaseButton
{
    /* ------------------------------------------------------------------ */
    /*  Runtime-assigned data                                              */
    /* ------------------------------------------------------------------ */
    [Header("Populated by OpenBoardUIManager")]
    public string Label;                // visible text
    public string ImagePath;            // full image file path (optional)
    public string FolderPath;           // category’s folder on disk
    public string RootObfFullPath;      // absolute path to its root .obf

    /* ------------------------------------------------------------------ */
    /*  Colours                                                            */
    /* ------------------------------------------------------------------ */
    [Header("Colours")]
    public Color normalBgColor         = Color.white;
    public Color highlightedBgColor    = new Color32(255, 207,  64, 255);
    public Color normalTextColor       = Color.black;
    public Color highlightedTextColor  = Color.black;

    /* ------------------------------------------------------------------ */
    /*  Cached references                                                  */
    /* ------------------------------------------------------------------ */
    private OpenBoardUIManager uiMgr;
    private Button             uiButton;
    AACTextManager aacTextManager;

    /* ======================================================================
       Unity life-cycle
       =================================================================== */
    private void Awake()
    {
        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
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




        uiMgr = FindObjectOfType<OpenBoardUIManager>();
        uiButton = GetComponent<Button>();
        RefreshVisual();
    }

    /* ======================================================================
       BaseButton overrides
       =================================================================== */
    public override void Highlighted()
    {
        if (bgImage) bgImage.color = highlightedBgColor;
        if (txt)     txt.color     = highlightedTextColor;

        // Live preview on the right-hand grid while the user navigates
        if (uiMgr) uiMgr.PreviewCategory(this);
    }

    public override void DeHighlighted()
    {
        if (bgImage) bgImage.color = normalBgColor;
        if (txt)     txt.color     = normalTextColor;
    }

    // Navigation wrappers – keep existing behaviour intact
    public override void GoNext() { base.GoNext(); }
    public override void GoLast() { base.GoLast(); }

    /// <summary>
    /// Called by long-press (hold-indicator) *or* by a normal mouse click.
    /// </summary>
    public override void GoConfirm()
    {
        if (uiMgr == null) return;

        uiMgr.CommitPreview(this);
        aacTextManager.AddToSelection(Label);
        aacTextManager.UpdateCategory(Label);         
   
}


    /* ======================================================================
       Public helper – called by OpenBoardUIManager after it has filled in
       the data fields (Label, ImagePath …)
       =================================================================== */
    public void RefreshVisual()
    {
        // Text ------------------------------------------------------------
        if (txt) txt.text = Label;

        // Background ------------------------------------------------------
        if (bgImage) bgImage.color = normalBgColor;

        // Icon ------------------------------------------------------------
        if (img && !string.IsNullOrEmpty(ImagePath) && File.Exists(ImagePath))
        {
            byte[] bytes = File.ReadAllBytes(ImagePath);
            var tex = new Texture2D(2, 2);
            tex.LoadImage(bytes);
            img.sprite = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f));
            img.enabled = true;
        }
        else if (img)
        {
            img.enabled = false;
        }

        // Rename the GameObject in the hierarchy for easier debugging
        gameObject.name = Label;
    }
}
