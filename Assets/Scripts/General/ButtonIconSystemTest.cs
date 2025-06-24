using UnityEngine;
using TMPro;

/// <summary>
/// Button Icon System Test Script
/// Comprehensive testing for the button icon system
/// </summary>
public class ButtonIconSystemTest : MonoBehaviour
{
    [Header("Test UI Components")]
    public TextMeshProUGUI testText1;
    public TextMeshProUGUI testText2;
    public TextMeshProUGUI testText3;
    public TextMeshProUGUI statusText;
    
    [Header("Test Settings")]
    public float testInterval = 3f;
    
    private float lastTestTime;
    
    void Start()
    {
        RunButtonIconSystemTest();
    }
    
    void Update()
    {
        if (Time.time - lastTestTime > testInterval)
        {
            RunButtonIconSystemTest();
            lastTestTime = Time.time;
        }
    }
    
    /// <summary>
    /// Run button icon system test
    /// </summary>
    public void RunButtonIconSystemTest()
    {
        Debug.Log("=== Button Icon System Test Started ===");
        
        // Test 1: Check if button icons are bound
        TestButtonIconBinding();
        
        // Test 2: Test getting button icons
        TestGetButtonIcons();
        
        // Test 3: Test setting text
        TestSetTextWithIcons();
        
        // Test 4: Test different input modes
        TestInputModes();
        
        Debug.Log("=== Button Icon System Test Completed ===");
    }
    
    /// <summary>
    /// Test button icon binding status
    /// </summary>
    private void TestButtonIconBinding()
    {
        bool isBound = ButtonIconHelper.IsButtonIconBound();
        Debug.Log($"Button Icon Binding Status: {(isBound ? "Bound" : "Not Bound")}");
        
        if (statusText != null)
        {
            statusText.text = $"Button Icon Status: {(isBound ? "Bound" : "Not Bound")}";
        }
    }
    
    /// <summary>
    /// Test getting button icons
    /// </summary>
    private void TestGetButtonIcons()
    {
        string primaryIcon = ButtonIconHelper.GetPrimaryButtonIcon();
        string secondaryIcon = ButtonIconHelper.GetSecondaryButtonIcon();
        
        Debug.Log($"Primary Button Icon: {primaryIcon}");
        Debug.Log($"Secondary Button Icon: {secondaryIcon}");
        
        // Test getting icons by action type
        string primaryActionIcon = ButtonIconHelper.GetButtonIconForAction("primary");
        string secondaryActionIcon = ButtonIconHelper.GetButtonIconForAction("secondary");
        
        Debug.Log($"Primary Action Icon: {primaryActionIcon}");
        Debug.Log($"Secondary Action Icon: {secondaryActionIcon}");
    }
    
    /// <summary>
    /// Test setting text with icons
    /// </summary>
    private void TestSetTextWithIcons()
    {
        if (testText1 != null)
        {
            ButtonIconHelper.SetTextWithPrimaryButton(testText1, "Press ", " to jump");
            Debug.Log($"Test Text 1 Set: {testText1.text}");
        }
        
        if (testText2 != null)
        {
            ButtonIconHelper.SetTextWithSecondaryButton(testText2, "Press ", " to shoot");
            Debug.Log($"Test Text 2 Set: {testText2.text}");
        }
        
        if (testText3 != null)
        {
            ButtonIconHelper.SetTextWithButtonIcon(testText3, "Press ", "primary", " to confirm");
            Debug.Log($"Test Text 3 Set: {testText3.text}");
        }
    }
    
    /// <summary>
    /// Test different input modes
    /// </summary>
    private void TestInputModes()
    {
        string currentMode = DynamicInputManager.instance.GetInputMode();
        string modeDescription = ButtonIconHelper.GetCurrentInputModeDescription();
        
        Debug.Log($"Current Input Mode: {currentMode}");
        Debug.Log($"Mode Description: {modeDescription}");
        
        // Display different test information based on input mode
        switch (currentMode)
        {
            case "SingleButtonHolding":
                Debug.Log("Single Button Holding Mode Test - Supports holding and double-tap");
                break;
            case "SingleButtonLite":
                Debug.Log("Single Button Lite Mode Test - Only supports tap and double-tap");
                break;
            case "DualButtonHolding":
                Debug.Log("Dual Button Holding Mode Test - Supports two buttons and holding");
                break;
            case "DualButtonLite":
                Debug.Log("Dual Button Lite Mode Test - Supports two button taps");
                break;
            default:
                Debug.Log("Uninitialized Input Mode");
                break;
        }
    }
    
    /// <summary>
    /// Test creating complete text
    /// </summary>
    [ContextMenu("Test Create Complete Text")]
    public void TestCreateFullText()
    {
        string jumpText = ButtonIconHelper.CreateTextWithButtonIcon("Press ", "primary", " to jump");
        string shootText = ButtonIconHelper.CreateTextWithButtonIcon("Press ", "secondary", " to shoot");
        
        Debug.Log($"Jump Text: {jumpText}");
        Debug.Log($"Shoot Text: {shootText}");
        
        if (testText1 != null)
        {
            testText1.text = jumpText;
        }
        
        if (testText2 != null)
        {
            testText2.text = shootText;
        }
    }
    
    /// <summary>
    /// Test dynamic hints
    /// </summary>
    [ContextMenu("Test Dynamic Hints")]
    public void TestDynamicHints()
    {
        string jumpHint = CreateDynamicHint("jump");
        string shootHint = CreateDynamicHint("shoot");
        string confirmHint = CreateDynamicHint("confirm");
        
        Debug.Log($"Jump Hint: {jumpHint}");
        Debug.Log($"Shoot Hint: {shootHint}");
        Debug.Log($"Confirm Hint: {confirmHint}");
        
        if (testText1 != null) testText1.text = jumpHint;
        if (testText2 != null) testText2.text = shootHint;
        if (testText3 != null) testText3.text = confirmHint;
    }
    
    /// <summary>
    /// Create dynamic hint text
    /// </summary>
    private string CreateDynamicHint(string context)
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
    
    /// <summary>
    /// Manual test run
    /// </summary>
    [ContextMenu("Manual Test Run")]
    public void ManualTest()
    {
        RunButtonIconSystemTest();
    }
} 