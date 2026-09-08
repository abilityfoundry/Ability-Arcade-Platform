using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class KeyboardBackspaceButton : BaseButton
{
    public TMP_InputField inputField;

  
    public Color normalBgColor, highlightedBgColor, normalTextColor, highlightedTextColor;


    public void OnBackspacePress()
    {
        int pos = inputField.caretPosition;

        if (pos > 0)
        {
            inputField.text = inputField.text.Remove(pos - 1, 1);  // 删除光标前的一个字符
            inputField.caretPosition = pos - 1;  // 光标位置向前移动一格
        }
    
    }
    public override void Highlighted()
    {

        bgImage.color = highlightedBgColor;
        txt.color = highlightedTextColor;
        Debug.Log("高亮当前选项");
    }

    public override void DeHighlighted()
    {
        bgImage.color = normalBgColor;
        txt.color = normalTextColor;
        Debug.Log("取消高亮当前选项");
    }

}
