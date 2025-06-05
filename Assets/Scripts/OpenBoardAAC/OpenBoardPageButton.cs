using UnityEngine;
using UnityEngine.UI;

/// Generic Prev / Next page button.
/// Place it in the inspector and tick `isNext = true` for “Next”, false for “Prev”.
public class OpenBoardPageButton : BaseButton
{
    public bool isNext = true;

    [Header("Colours")]
    public Color normalBg = Color.white;
    public Color highlightedBg = new Color(0.9f, 0.9f, 1f);
    public Color normalTextColor      = Color.white;
    public Color highlightedTextColor = Color.black;
    private Image _bg;

    private void Awake()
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
        _bg = GetComponent<Image>();
        if (GetComponent<Button>() == null)
            gameObject.AddComponent<Button>();
        GetComponent<Button>().onClick.AddListener(GoConfirm);
    }

    public override void Highlighted()
    {
        if (bgImage) bgImage.color = highlightedBg;
        if (txt)     txt.color     = highlightedTextColor;
    }

    public override void DeHighlighted()
    {
        if (bgImage) bgImage.color = normalBg;
        if (txt)     txt.color     = normalTextColor;
    }

    public override void GoConfirm()
    {
        if (isNext)
            OpenBoardUIManager.instance.NextPage();
        else
            OpenBoardUIManager.instance.PrevPage();
    }
}
