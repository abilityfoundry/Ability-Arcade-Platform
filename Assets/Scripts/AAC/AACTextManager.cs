using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AACTextManager : MonoBehaviour
{
    public TextMeshProUGUI AACText;

    private List<string> currentSelection = new List<string>();

    public string category, detail, notes;
    public void AddToSelection(string selection)
    {
        Debug.Log("增加显示："+selection);
        currentSelection.Add(selection);
        UpdateAACText();
    }
    public void UpdateCategory(string selection) {
        category = selection;
    }
    public void UpdateOption(string selection)
    {
       detail = selection;
    }
    public void UpdateAddon(string selection) {
        notes = selection;

    }
    public void RemoveLastSelection()
    {
        if (currentSelection.Count > 0)
        {
            currentSelection.RemoveAt(currentSelection.Count - 1);
            UpdateAACText();
        }
    }
    public void ResetDetail()
    {
        detail = "";
        notes = "";

    }
    private void UpdateAACText()
    {
        AACText.text = string.Join(" > ", currentSelection);
    }

    public void ClearSelection()
    {
        currentSelection.Clear();
        UpdateAACText();
    }

    public void SendSelection()
    {
        string finalSelection = string.Join(" > ", currentSelection);
        // 发送最终选择的信息，例如通过网络或保存到文件
        Debug.Log("Final Selection: " + finalSelection);

        // 清空选择并更新UI
        ClearSelection();
    }

    // 新增方法：返回上一级时移除最后一个选择的内容
    public void OnBackButtonPressed()
    {
        RemoveLastSelection();
    }
}
