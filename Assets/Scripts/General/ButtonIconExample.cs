using UnityEngine;
using TMPro;

/// <summary>
/// Button Icon Example Script
/// Demonstrates how to use ButtonIconHelper in practice
/// </summary>
public class ButtonIconExample : MonoBehaviour
{
    [Header("UI Components")]
    public TextMeshProUGUI instructionText;
    public TextMeshProUGUI helpText;
    public TextMeshProUGUI statusText;
    
    [Header("Example Settings")]
    public float updateInterval = 2f;
    
    private float lastUpdateTime;
    
    void Start()
    {
        UpdateAllTexts();
    }
    
    void Update()
    {
        if (Time.time - lastUpdateTime > updateInterval)
        {
            UpdateAllTexts();
            lastUpdateTime = Time.time;
        }
    }
    
    /// <summary>
    /// Update all text displays
    /// </summary>
    public void UpdateAllTexts()
    {
        UpdateInstructionText();
        UpdateHelpText();
        UpdateStatusText();
    }
    
    /// <summary>
    /// Update instruction text - display specific button operations
    /// </summary>
    public void UpdateInstructionText()
    {
        if (instructionText == null) return;
        
        // Example: display jump instruction
        ButtonIconHelper.SetTextWithButtonIcon(instructionText, "Press ", "primary", " to jump");
        
        // Or use more specific method
        // ButtonIconHelper.SetTextWithPrimaryButton(instructionText, "Press ", " to jump");
    }
    
    /// <summary>
    /// Update help text - display multiple operation options
    /// </summary>
    public void UpdateHelpText()
    {
        if (helpText == null) return;
        
        string helpContent = "";
        
        // Display different help information based on current input mode
        string inputMode = DynamicInputManager.instance.GetInputMode();
        
        switch (inputMode)
        {
            case "SingleButtonHolding":
                helpContent = $"Operation Guide:\n" +
                             $"• Press {ButtonIconHelper.GetPrimaryButtonIcon()} to jump\n" +
                             $"• Hold {ButtonIconHelper.GetPrimaryButtonIcon()} to confirm\n" +
                             $"• Cannot switch lanes or shoot (requires secondary button)";
                break;
                
            case "SingleButtonLite":
                helpContent = $"Operation Guide:\n" +
                             $"• Press {ButtonIconHelper.GetPrimaryButtonIcon()} to jump\n" +
                             $"• Double-tap {ButtonIconHelper.GetPrimaryButtonIcon()} to confirm\n" +
                             $"• Cannot switch lanes or shoot (requires secondary button)";
                break;
                
            case "DualButtonHolding":
                helpContent = $"Operation Guide:\n" +
                             $"• Press {ButtonIconHelper.GetPrimaryButtonIcon()} to jump\n" +
                             $"• Press {ButtonIconHelper.GetSecondaryButtonIcon()} to switch lanes/shoot\n" +
                             $"• Hold {ButtonIconHelper.GetPrimaryButtonIcon()} to confirm";
                break;
                
            case "DualButtonLite":
                helpContent = $"Operation Guide:\n" +
                             $"• Press {ButtonIconHelper.GetPrimaryButtonIcon()} to jump\n" +
                             $"• Press {ButtonIconHelper.GetSecondaryButtonIcon()} to switch lanes/shoot\n" +
                             $"• Double-tap {ButtonIconHelper.GetPrimaryButtonIcon()} to confirm";
                break;
                
            default:
                helpContent = "Please complete input device calibration first";
                break;
        }
        
        helpText.text = helpContent;
    }
    
    /// <summary>
    /// Update status text - display current binding status
    /// </summary>
    public void UpdateStatusText()
    {
        if (statusText == null) return;
        
        if (ButtonIconHelper.IsButtonIconBound())
        {
            string status = $"Current Input Mode: {ButtonIconHelper.GetCurrentInputModeDescription()}";
            statusText.text = status;
        }
        else
        {
            statusText.text = "Buttons not bound, please complete calibration first";
        }
    }
    
    /// <summary>
    /// Manually update instruction text (for specific scenarios)
    /// </summary>
    /// <param name="action">Action description</param>
    /// <param name="buttonType">Button type: "primary" or "secondary"</param>
    public void SetCustomInstruction(string action, string buttonType = "primary")
    {
        if (instructionText == null) return;
        
        ButtonIconHelper.SetTextWithButtonIcon(instructionText, "Press ", buttonType, $" to {action}");
    }
    
    /// <summary>
    /// Display combined operation instructions
    /// </summary>
    /// <param name="primaryAction">Primary button action</param>
    /// <param name="secondaryAction">Secondary button action</param>
    public void ShowCombinedInstructions(string primaryAction, string secondaryAction)
    {
        if (helpText == null) return;
        
        string combinedText = $"Combined Operations:\n" +
                             $"• {ButtonIconHelper.GetPrimaryButtonIcon()} {primaryAction}\n" +
                             $"• {ButtonIconHelper.GetSecondaryButtonIcon()} {secondaryAction}";
        
        helpText.text = combinedText;
    }
    
    /// <summary>
    /// Create dynamic hint text
    /// </summary>
    /// <param name="context">Context information</param>
    /// <returns>Hint text with button icons</returns>
    public string CreateDynamicHint(string context)
    {
        string inputMode = DynamicInputManager.instance.GetInputMode();
        
        switch (context.ToLower())
        {
            case "jump":
                return $"Press {ButtonIconHelper.GetPrimaryButtonIcon()} to jump";
                
            case "shoot":
                if (inputMode.Contains("Dual"))
                {
                    return $"Press {ButtonIconHelper.GetSecondaryButtonIcon()} to shoot";
                }
                else
                {
                    return "Cannot shoot (requires secondary button)";
                }
                
            case "confirm":
                if (inputMode.Contains("Holding"))
                {
                    return $"Hold {ButtonIconHelper.GetPrimaryButtonIcon()} to confirm";
                }
                else
                {
                    return $"Double-tap {ButtonIconHelper.GetPrimaryButtonIcon()} to confirm";
                }
                
            default:
                return $"Press {ButtonIconHelper.GetPrimaryButtonIcon()} to perform action";
        }
    }
    
    // Example: use in game
    [ContextMenu("Show Jump Instruction")]
    public void ShowJumpInstruction()
    {
        SetCustomInstruction("jump", "primary");
    }
    
    [ContextMenu("Show Shoot Instruction")]
    public void ShowShootInstruction()
    {
        string inputMode = DynamicInputManager.instance.GetInputMode();
        if (inputMode.Contains("Dual"))
        {
            SetCustomInstruction("shoot", "secondary");
        }
        else
        {
            if (instructionText != null)
            {
                instructionText.text = "Cannot shoot (requires secondary button)";
            }
        }
    }
    
    [ContextMenu("Show Confirm Instruction")]
    public void ShowConfirmInstruction()
    {
        string inputMode = DynamicInputManager.instance.GetInputMode();
        if (inputMode.Contains("Holding"))
        {
            if (instructionText != null)
            {
                instructionText.text = $"Hold {ButtonIconHelper.GetPrimaryButtonIcon()} to confirm";
            }
        }
        else
        {
            if (instructionText != null)
            {
                instructionText.text = $"Double-tap {ButtonIconHelper.GetPrimaryButtonIcon()} to confirm";
            }
        }
    }
} 