using UnityEngine;
using TMPro;

/// <summary>
/// Button Icon Helper Utility Class
/// Provides convenient methods to display bound button icons elsewhere
/// </summary>
public static class ButtonIconHelper
{
    /// <summary>
    /// Get the sprite tag for the primary button
    /// </summary>
    /// <returns>Primary button sprite tag string</returns>
    public static string GetPrimaryButtonIcon()
    {
        return DynamicInputManager.GetPrimaryButtonSpriteTag();
    }
    
    /// <summary>
    /// Get the sprite tag for the secondary button
    /// </summary>
    /// <returns>Secondary button sprite tag string</returns>
    public static string GetSecondaryButtonIcon()
    {
        return DynamicInputManager.GetSecondaryButtonSpriteTag();
    }
    
    /// <summary>
    /// Get the corresponding button icon based on action type
    /// </summary>
    /// <param name="actionType">Action type: "primary", "secondary", "main", "second", "first"</param>
    /// <returns>Corresponding button sprite tag string</returns>
    public static string GetButtonIconForAction(string actionType)
    {
        return DynamicInputManager.GetButtonSpriteTagForAction(actionType);
    }
    
    /// <summary>
    /// Set TextMeshPro component to display text with button icons
    /// </summary>
    /// <param name="textComponent">TextMeshPro component</param>
    /// <param name="prefix">Prefix text</param>
    /// <param name="actionType">Button action type</param>
    /// <param name="suffix">Suffix text</param>
    public static void SetTextWithButtonIcon(TextMeshProUGUI textComponent, string prefix, string actionType, string suffix = "")
    {
        if (textComponent == null) return;
        
        string buttonIcon = GetButtonIconForAction(actionType);
        textComponent.text = prefix + buttonIcon + suffix;
    }
    
    /// <summary>
    /// Set TextMeshPro component to display primary button text
    /// </summary>
    /// <param name="textComponent">TextMeshPro component</param>
    /// <param name="prefix">Prefix text</param>
    /// <param name="suffix">Suffix text</param>
    public static void SetTextWithPrimaryButton(TextMeshProUGUI textComponent, string prefix, string suffix = "")
    {
        SetTextWithButtonIcon(textComponent, prefix, "primary", suffix);
    }
    
    /// <summary>
    /// Set TextMeshPro component to display secondary button text
    /// </summary>
    /// <param name="textComponent">TextMeshPro component</param>
    /// <param name="prefix">Prefix text</param>
    /// <param name="suffix">Suffix text</param>
    public static void SetTextWithSecondaryButton(TextMeshProUGUI textComponent, string prefix, string suffix = "")
    {
        SetTextWithButtonIcon(textComponent, prefix, "secondary", suffix);
    }
    
    /// <summary>
    /// Create complete text with button icons
    /// </summary>
    /// <param name="prefix">Prefix text</param>
    /// <param name="actionType">Button action type</param>
    /// <param name="suffix">Suffix text</param>
    /// <returns>Complete text with button icons</returns>
    public static string CreateTextWithButtonIcon(string prefix, string actionType, string suffix = "")
    {
        string buttonIcon = GetButtonIconForAction(actionType);
        return prefix + buttonIcon + suffix;
    }
    
    /// <summary>
    /// Check if button icons are bound
    /// </summary>
    /// <returns>True if buttons are bound, false otherwise</returns>
    public static bool IsButtonIconBound()
    {
        return !string.IsNullOrEmpty(GetPrimaryButtonIcon());
    }
    
    /// <summary>
    /// Get current input mode description
    /// </summary>
    /// <returns>Current input mode description text</returns>
    public static string GetCurrentInputModeDescription()
    {
        string mode = DynamicInputManager.instance.GetInputMode();
        string primaryIcon = GetPrimaryButtonIcon();
        string secondaryIcon = GetSecondaryButtonIcon();
        
        switch (mode)
        {
            case "SingleButtonHolding":
                return $"Single Button Holding Mode - Primary Button: {primaryIcon}";
            case "SingleButtonLite":
                return $"Single Button Lite Mode - Primary Button: {primaryIcon}";
            case "DualButtonHolding":
                return $"Dual Button Holding Mode - Primary Button: {primaryIcon}, Secondary Button: {secondaryIcon}";
            case "DualButtonLite":
                return $"Dual Button Lite Mode - Primary Button: {primaryIcon}, Secondary Button: {secondaryIcon}";
            default:
                return "Uninitialized Input Mode";
        }
    }
} 