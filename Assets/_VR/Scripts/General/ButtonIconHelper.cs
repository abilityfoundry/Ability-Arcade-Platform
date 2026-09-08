using UnityEngine;
using TMPro;

/// <summary>
/// Turns the calibrated control names in <see cref="InputProfile"/> into TMP sprite tags.
/// </summary>
public static class ButtonIconHelper
{
    public static string GetPrimaryButtonIcon()
    {
        return SpriteTag(InputProfile.PrimaryButtonName, InputProfile.PrimaryDevice);
    }

    public static string GetSecondaryButtonIcon()
    {
        return SpriteTag(InputProfile.SecondaryButtonName, InputProfile.SecondaryDevice);
    }

    public static string GetButtonIconForAction(string actionType)
    {
        switch ((actionType ?? "").ToLowerInvariant())
        {
            case "secondary":
            case "second":
                return GetSecondaryButtonIcon();
            default:
                return GetPrimaryButtonIcon();
        }
    }

    public static void SetTextWithButtonIcon(TextMeshProUGUI textComponent, string prefix, string actionType, string suffix = "")
    {
        if (textComponent == null)
        {
            return;
        }
        textComponent.text = prefix + GetButtonIconForAction(actionType) + suffix;
    }

    public static void SetTextWithPrimaryButton(TextMeshProUGUI textComponent, string prefix, string suffix = "")
    {
        SetTextWithButtonIcon(textComponent, prefix, "primary", suffix);
    }

    public static void SetTextWithSecondaryButton(TextMeshProUGUI textComponent, string prefix, string suffix = "")
    {
        SetTextWithButtonIcon(textComponent, prefix, "secondary", suffix);
    }

    public static string CreateTextWithButtonIcon(string prefix, string actionType, string suffix = "")
    {
        return prefix + GetButtonIconForAction(actionType) + suffix;
    }

    public static bool IsButtonIconBound()
    {
        return !string.IsNullOrEmpty(GetPrimaryButtonIcon());
    }

    public static string GetCurrentInputModeDescription()
    {
        string primaryIcon = GetPrimaryButtonIcon();
        string secondaryIcon = GetSecondaryButtonIcon();
        switch (InputProfile.Mode)
        {
            case BindingCalibrator.InputMode.SingleButtonHolding:
                return $"Single Button Holding Mode - Primary Button: {primaryIcon}";
            case BindingCalibrator.InputMode.SingleButtonLite:
                return $"Single Button Lite Mode - Primary Button: {primaryIcon}";
            case BindingCalibrator.InputMode.DualButtonHolding:
                return $"Dual Button Holding Mode - Primary Button: {primaryIcon}, Secondary Button: {secondaryIcon}";
            case BindingCalibrator.InputMode.DualButtonLite:
                return $"Dual Button Lite Mode - Primary Button: {primaryIcon}, Secondary Button: {secondaryIcon}";
            default:
                return "Uninitialized Input Mode";
        }
    }

    private static string SpriteTag(string buttonName, string device)
    {
        if (string.IsNullOrEmpty(buttonName))
        {
            return "";
        }
        return InputGlyphResolver.BuildSpriteTag(buttonName, device);
    }
}
