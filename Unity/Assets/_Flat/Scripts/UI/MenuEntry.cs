using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One row inside an expanded <see cref="MenuPanel"/>: a game card, a settings row,
/// or the row that closes the panel again.
///
/// The action is an enum rather than a UnityEvent so the whole menu is readable from
/// code and from the Inspector without chasing serialized call lists;
/// <see cref="MainMenuUI"/> is the only thing that performs it.
/// </summary>
public class MenuEntry : MonoBehaviour, IMenuFocusable
{
    public enum EntryAction
    {
        /// <summary>Load <see cref="sceneName"/>.</summary>
        PlayGame,

        /// <summary>Return to the calibration scene and bind again.</summary>
        Recalibrate,

        QuitGame,

        /// <summary>Collapse the owning panel and hand focus back to the panel row.</summary>
        ClosePanel,

        /// <summary>Advance to the next Unity Locale. The row label updates in place.</summary>
        CycleLocale,

        /// <summary>Toggle the shared PlayerSave text-to-speech setting.</summary>
        ToggleNarration
    }

    [Header("Behaviour")]
    public EntryAction action = EntryAction.PlayGame;

    [Tooltip("Scene to load when the action is PlayGame.")]
    public string sceneName = "";

    [Tooltip("Unity String Table key for this row's label. Leave empty to keep the Inspector text.")]
    public string copyKey = "";

    [Header("References")]
    [Tooltip("Supplies the highlight scaling and the radial hold indicator.")]
    public CalibrationButton button;

    public TextMeshProUGUI label;

    /// <summary>The same small artwork already shown on the game card.</summary>
    public Sprite LoadingIcon
    {
        get
        {
            Transform icon = transform.Find("Icon");
            Image image = icon != null ? icon.GetComponent<Image>() : null;
            return image != null ? image.sprite : null;
        }
    }

    private void OnEnable()
    {
        XogoLocale.Changed += OnLocaleChanged;
        ApplyCopy();
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= OnLocaleChanged;
    }

    private void OnLocaleChanged()
    {
        ApplyCopy();
    }

    private bool lastNarrationState;

    private void Update()
    {
        // Cloud hydration can arrive after the menu is shown.
        if (action == EntryAction.ToggleNarration && lastNarrationState != GameManager.isTTSOn)
            ApplyCopy();
    }

    public void ApplyCopy()
    {
        if (label == null)
        {
            return;
        }
        if (action == EntryAction.ToggleNarration)
        {
            lastNarrationState = GameManager.isTTSOn;
            label.text = XogoCopy.Get(lastNarrationState ? XogoCopy.Key.ReadTextOn : XogoCopy.Key.ReadTextOff);
            return;
        }
        if (action == EntryAction.CycleLocale)
        {
            label.text = XogoLocale.LanguageRowLabel();
            return;
        }
        if (!string.IsNullOrEmpty(copyKey))
        {
            label.text = XogoCopy.Get(copyKey);
        }
    }

    public void SetFocused(bool focused)
    {
        if (button == null)
        {
            return;
        }
        button.SetHighlighted(focused);
        if (!focused)
        {
            button.ResetIndicator();
        }
    }

    public void SetCharge(float progress)
    {
        if (button != null)
        {
            button.SetChargeProgress(progress);
        }
    }

    public void ShowSuccess()
    {
        if (button != null)
        {
            button.ShowSuccess();
        }
    }

    public void ClearCharge()
    {
        if (button != null)
        {
            button.ResetIndicator();
        }
    }
}
