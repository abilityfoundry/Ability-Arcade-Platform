using TMPro;
using UnityEngine;

public class UpdateSwitchText : MonoBehaviour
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
        if (txt == null)
        {
            return;
        }
        txt.text = XogoCopy.Get(
            GameManager.isTTSOn ? XogoCopy.Key.NarratorOn : XogoCopy.Key.NarratorOff);
    }
}
