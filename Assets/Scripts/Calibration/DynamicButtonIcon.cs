using UnityEngine;
using TMPro; // Include the TextMeshPro namespace

public class DynamicButtonIcon : MonoBehaviour
{
    public TextMeshProUGUI textMeshProComponent; // Reference to your TextMeshPro component
    public string buttonName; // This value should be dynamically set based on the actual situation
    public bool isPrimary;
    public bool NoIcon = false;
    public string prefix, suffix;
    public string formattedText;
    
  
    public bool useStoredIconInfo = true;
    
    void Awake()
    {
        if (!NoIcon)
        {
            if (isPrimary)
            {
                buttonName = DynamicInputManager.instance.GetPrimaryActionBindingPath();
            }
            else
            {
                buttonName = DynamicInputManager.instance.GetSecondActionBindingPath();
            }
        }
    }
    
    private void Update()
    {
        if (!NoIcon)
        {
            if (isPrimary)
            {
                buttonName = DynamicInputManager.instance.GetPrimaryActionBindingPath();
            }
            else
            {
                buttonName = DynamicInputManager.instance.GetSecondActionBindingPath();
            }
            UpdateButtonText();
        }
    }
    
    // Dynamically updates the button icon in TextMeshPro based on buttonName
    public void UpdateButtonText()
    {
        string middleValue;
        
        
        if (useStoredIconInfo)
        {
            if (isPrimary)
            {
                middleValue = DynamicInputManager.GetPrimaryButtonSpriteTag();
            }
            else
            {
                middleValue = DynamicInputManager.GetSecondaryButtonSpriteTag();
            }
        }
        else
        {
           
        string deviceType;
        if (isPrimary)
        {
            deviceType = DynamicInputManager.primaryDevice;
        }
        else
        {
            deviceType = DynamicInputManager.secondaryDevice;
        }

        switch (deviceType.ToLower())
        {
            case "mouse":
            case "keyboard":
                middleValue = $"<sprite=\"Keyboard and Mouse_Flat\" name=\"{buttonName}\">";
                break;
            case "xbox":
                middleValue = $"<sprite=\"XBOX\" name=\"{buttonName}\">";
                break;
            case "ps5":
                middleValue = $"<sprite=\"PS5\" name=\"{buttonName}\">";
                break;
            case "ps4":
                middleValue = $"<sprite=\"PS4\" name=\"{buttonName}\">";
                break;
            case "quest":
                middleValue = $"<sprite=\"QUEST\" name=\"{buttonName}\">";
                break;
            case "switch":
                middleValue = $"<sprite=\"Nintendo Switch\" name=\"{buttonName}\">";
                break;
            default:
                middleValue = $"<sprite=\"Default\" name=\"{buttonName}\">";
                break;
            }
        }
    
         formattedText = prefix + middleValue + suffix;
        textMeshProComponent.text = formattedText;
    }

    
    public void SetUseStoredIconInfo(bool useStored)
    {
        useStoredIconInfo = useStored;
        UpdateButtonText();
    }
    

    public void SetButtonForAction(string actionType)
    {
        string spriteTag = DynamicInputManager.GetButtonSpriteTagForAction(actionType);
        formattedText = prefix + spriteTag + suffix;
        textMeshProComponent.text = formattedText;
    }
}