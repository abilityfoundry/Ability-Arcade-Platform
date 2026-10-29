using TMPro;
using UnityEngine;

public class UpdateFocusText : MonoBehaviour
{
    public TextMeshProUGUI txt;

    private void Awake()
    {
        txt = this.GetComponent<TextMeshProUGUI>();
        Refresh();
    }

    private void OnEnable()
    {
        XogoLocale.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (txt == null)
        {
            txt = GetComponent<TextMeshProUGUI>();
        }
        if (txt == null || GameManager.instance == null)
        {
            return;
        }
        txt.text = XogoCopy.Get(
            GameManager.instance.IsDesaturated ? XogoCopy.Key.FocusOn : XogoCopy.Key.FocusOff);
        // Narration reads the button's tag, so it must follow the label.
        var button = GetComponentInParent<BaseButton>();
        if (button != null) button.tag = txt.text;
    }
}
