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
                stringBuilder.Append(",");  // 添加逗号分隔符
            }
           
        stringBuilder.Append(text.prefix + " " + text.buttonName + " " + text.suffix) ;  // 添加 formattedText 属性的值

            
        }

        tutorialText= stringBuilder.ToString();
////        Debug.Log(tutorialText);
      
    }

    public async void startReading() {
        if (GameManager.isTTSOn)
            await GameManager.TTCControler.GetComponent<OvertoneManager>().ttsPlayer.Speak(tutorialText);
    }
}
