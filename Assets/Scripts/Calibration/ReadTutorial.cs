using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using LeastSquares.Overtone;
using System.Text;

public class ReadTutorial : MonoBehaviour
{
    public string tutorialText;
    public List<DynamicButtonIcon> textList = new List<DynamicButtonIcon>();
    
    private void Start()
    {
        SetText();
        startReading();
    }

    public void SetText() {
        StringBuilder stringBuilder = new StringBuilder();

        // 使用 foreach 循环遍历列表
        foreach (DynamicButtonIcon text in textList)
        {
            if (stringBuilder.Length > 0)
            {
                stringBuilder.Append(", ");  // 添加逗号分隔符
            }
            
            // 使用新的按钮图标系统
            if (text.useStoredIconInfo && !text.NoIcon)
            {
                // 对于TTS，使用按钮名称而不是sprite标签
                string buttonName = text.isPrimary ? 
                    DynamicInputManager.GetPrimaryButtonIcon()?.buttonName : 
                    DynamicInputManager.GetSecondaryButtonIcon()?.buttonName;
                
                // 如果按钮名称为空，使用默认文本
                if (string.IsNullOrEmpty(buttonName))
                {
                    buttonName = text.isPrimary ? "primary button" : "secondary button";
                }
                
                // 添加调试日志
                Debug.Log($"TTS Text Generation - isPrimary: {text.isPrimary}, buttonName: {buttonName}, prefix: {text.prefix}, suffix: {text.suffix}");
                
                stringBuilder.Append(text.prefix + " " + buttonName + " " + text.suffix);
            }
            else if (text.NoIcon)
            {
               
                stringBuilder.Append(text.prefix + text.suffix);
            }
            else
            {
                
                stringBuilder.Append(text.prefix + " " + text.buttonName + " " + text.suffix);
            }
        }

        tutorialText = stringBuilder.ToString();
        Debug.Log("Generated tutorial text: " + tutorialText);
    }

    public async void startReading() {
        if (GameManager.isTTSOn)
            await GameManager.TTCControler.GetComponent<OvertoneManager>().ttsPlayer.Speak(tutorialText);
    }
}
