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
           // UpdateButtonText();
        }
        //   UpdateButtonText();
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
        // 获取设备类型
        string deviceType;
        if (isPrimary)
        {
            deviceType = DynamicInputManager.primaryDevice;
        }
        else
        {
            deviceType = DynamicInputManager.secondaryDevice;
        }

        // 根据设备类型选择对应的中间值
        string middleValue;
        switch (deviceType.ToLower())
        {
            case "mouse":
            case "keyboard":
                middleValue = $"<sprite=\"Keyboard and Mouse_Grey\" name=\"{buttonName}\">";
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

        // 根据选择的中间值构建格式化文本字符串
         formattedText = prefix + middleValue + suffix;
//        Debug.Log("Device Name is " + deviceType+", input is "+ buttonName);
        // 更新按钮文本
        textMeshProComponent.text = formattedText;
    }


}