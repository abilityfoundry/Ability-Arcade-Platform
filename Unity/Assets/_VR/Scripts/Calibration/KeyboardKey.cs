using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class KeyboardKey : BaseButton
{
    public TextMeshProUGUI keyText;
    public TMP_InputField inputField; 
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
       
    }

    public override void DeHighlighted()
    {
       bgImage.color = normalBgColor;
       txt.color = normalTextColor;
       
    }
    public void SetInputField(TMP_InputField field)
    {
        inputField = field; 
    }

    public void OnKeyPress()
    {
        if (inputField == null) return;
        int caretPos = inputField.caretPosition; // Get the current caret position
        //inputField.interactable = false;
        // Insert the character at the caret
        inputField.shouldHideSoftKeyboard = true;
        inputField.text = inputField.text.Insert(caretPos, keyText.text);
        Debug.Log("Caret Position Old: " + inputField.caretPosition);
        // Move the caret after the inserted character
        inputField.caretPosition = caretPos + keyText.text.Length;
        Debug.Log("New Text Length: " + keyText.text.Length);
        // Keep the input focused so the caret remains visible
        Debug.Log("Caret Position New: " + inputField.caretPosition);
        inputField.Select();

    }

 

    private bool IsLetter(string text)
    {
        return !string.IsNullOrEmpty(text) && char.IsLetter(text[0]);
    }
}
