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
        Debug.Log("Adding to display: "+selection);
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
       
        Debug.Log("Final Selection: " + finalSelection);
        RemoveLastSelection();

      
    }

  
    public void OnBackButtonPressed()
    {
        RemoveLastSelection();
    }
}
