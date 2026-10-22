using UnityEngine;
using TMPro;

/// <summary>
/// Composes prefix + bound-button glyph + suffix into a TMP label.
/// Copy is not owned here: callers pass already-localized strings via
/// <see cref="Configure"/>, matching NonVR <c>DynamicButtonLabel</c>.
/// </summary>
public class DynamicButtonIcon : MonoBehaviour
{
    public TextMeshProUGUI textMeshProComponent;
    public string buttonName;
    public bool isPrimary;
    public bool NoIcon = false;
    public string prefix, suffix;
    public string formattedText;
    public bool useStoredIconInfo = true;

    private string lastRendered;

    void Awake()
    {
        RefreshBindingPath();
        UpdateButtonText();
    }

    private void OnEnable()
    {
        UpdateButtonText();
    }

    private void Update()
    {
        RefreshBindingPath();
        UpdateButtonText();
    }

    /// <summary>Sets prefix/suffix and which binding to show, then redraws immediately.</summary>
    public void Configure(string newPrefix, bool usePrimary, bool hideIcon, string newSuffix)
    {
        prefix = newPrefix ?? "";
        suffix = newSuffix ?? "";
        isPrimary = usePrimary;
        NoIcon = hideIcon;
        lastRendered = null;
        UpdateButtonText();
    }

    private void RefreshBindingPath()
    {
        if (NoIcon || !InputProfile.HasPrimary)
        {
            return;
        }
        buttonName = isPrimary
            ? InputProfile.PrimaryButtonName
            : InputProfile.SecondaryButtonName;
    }

    public void UpdateButtonText()
    {
        if (textMeshProComponent == null)
        {
            return;
        }

        string middleValue = "";
        if (!NoIcon)
        {
            if (useStoredIconInfo)
            {
                middleValue = isPrimary
                    ? ButtonIconHelper.GetPrimaryButtonIcon()
                    : ButtonIconHelper.GetSecondaryButtonIcon();
            }
            else
            {
                string deviceType = isPrimary
                    ? InputProfile.PrimaryDevice
                    : InputProfile.SecondaryDevice;

                middleValue = InputGlyphResolver.BuildSpriteTag(
                    buttonName, deviceType, InputGlyphResolver.KeyboardSheetFlat);
            }
        }

        string composed = (prefix ?? "") + middleValue + (suffix ?? "");
        if (composed == lastRendered)
        {
            return;
        }
        lastRendered = composed;
        formattedText = composed;
        textMeshProComponent.text = composed;
    }

    public void SetUseStoredIconInfo(bool useStored)
    {
        useStoredIconInfo = useStored;
        lastRendered = null;
        UpdateButtonText();
    }

    public void SetButtonForAction(string actionType)
    {
        string spriteTag = ButtonIconHelper.GetButtonIconForAction(actionType);
        formattedText = (prefix ?? "") + spriteTag + (suffix ?? "");
        lastRendered = formattedText;
        if (textMeshProComponent != null)
        {
            textMeshProComponent.text = formattedText;
        }
    }
}
