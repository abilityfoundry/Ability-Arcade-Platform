using TMPro;
using UnityEngine;

public class UpdateContrastText : MonoBehaviour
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
            GameManager.instance.isColorEnhencedMode ? XogoCopy.Key.ContrastOn : XogoCopy.Key.ContrastOff);
        // Narration reads the button's tag, so it must follow the label.
        var button = GetComponentInParent<BaseButton>();
        if (button != null) button.tag = txt.text;
    }
}
