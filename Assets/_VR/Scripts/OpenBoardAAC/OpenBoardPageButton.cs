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

    protected override void Awake()
    {
        base.Awake();

        _bg = GetComponent<Image>();
        var button = GetComponent<Button>() ?? gameObject.AddComponent<Button>();
        button.onClick.AddListener(GoConfirm);
    }

    private void OnDestroy()
    {
        var button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveListener(GoConfirm);
        }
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
