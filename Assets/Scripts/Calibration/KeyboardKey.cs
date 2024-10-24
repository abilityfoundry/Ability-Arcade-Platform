using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class KeyboardKey : BaseButton
{
    public TextMeshProUGUI keyText;
    private TMP_InputField inputField; // 私有的 InputField 引用

    public Color normalBgColor, highlightedBgColor, normalTextColor, highlightedTextColor;

    private void Start()
    {
        keyText = gameObject.transform.GetChild(0).GetComponent<TextMeshProUGUI>();

        txt = keyText;
        bgImage = this.GetComponent<Image>();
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
    public void SetInputField(TMP_InputField field)
    {
        inputField = field; // 通过 VirtualKeyboardController 设置 InputField 引用
    }

    public void OnKeyPress()
    {
        if (inputField == null) return;
        int caretPos = inputField.caretPosition; // 获取光标当前位置
        //inputField.interactable = false;
        // 将字符插入到光标位置
        inputField.shouldHideSoftKeyboard = true;
        inputField.text = inputField.text.Insert(caretPos, keyText.text);
        Debug.Log("Caret Position Old: " + inputField.caretPosition);
        // 更新光标位置到新插入字符的后面
        inputField.caretPosition = caretPos + keyText.text.Length;
        Debug.Log("New Text Length: " + keyText.text.Length);
        // 保持输入框焦点，确保光标不会消失
        Debug.Log("Caret Position New: " + inputField.caretPosition);
        inputField.Select();

    }

 

    private bool IsLetter(string text)
    {
        return !string.IsNullOrEmpty(text) && char.IsLetter(text[0]);
    }
}
