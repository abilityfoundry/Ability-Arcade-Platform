using TMPro;
using UnityEngine;

public class UpdateSwitchText : MonoBehaviour
{
    public TextMeshProUGUI txt;
    private bool lastNarrationState;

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

    private void Update()
    {
        if (lastNarrationState != GameManager.isTTSOn) Refresh();
    }

    public void Refresh()
    {
        if (txt == null)
        {
            txt = GetComponent<TextMeshProUGUI>();
        }
        if (txt == null)
        {
            return;
        }
        txt.text = XogoCopy.Get(
            GameManager.isTTSOn ? XogoCopy.Key.NarratorOn : XogoCopy.Key.NarratorOff);
        // Narration reads the button's tag, so it must follow the label.
        var button = GetComponentInParent<BaseButton>();
        if (button != null) button.tag = txt.text;
        lastNarrationState = GameManager.isTTSOn;
    }
}
