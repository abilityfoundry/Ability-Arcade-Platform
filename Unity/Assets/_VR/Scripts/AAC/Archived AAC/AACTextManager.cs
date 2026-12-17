using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The line at the top of the AAC board. It lists the category, the boards the
/// player opened, and the words they picked, which together make the request
/// the Send button uploads.
/// </summary>
public class AACTextManager : MonoBehaviour
{
    public TextMeshProUGUI AACText;

    private List<string> currentSelection = new List<string>();
    // Parallel to currentSelection: true for a word picked on a board, false
    // for a category or a board that was opened. Back removes a word on its
    // own but leaves an opened board by going up a level.
    private List<bool> pickedWords = new List<bool>();

    public string category, detail, notes;

    public void AddToSelection(string selection)
    {
        Debug.Log("Adding to display: "+selection);
        currentSelection.Add(selection);
        pickedWords.Add(false);
        UpdateAACText();
    }

    /// <summary>A word picked on a board: it stays in the line until Back or Send.</summary>
    public void AddWord(string word)
    {
        currentSelection.Add(word);
        pickedWords.Add(true);
        UpdateAACText();
    }

    /// <summary>True when the last entry is a picked word rather than an opened board.</summary>
    public bool LastIsWord => pickedWords.Count > 0 && pickedWords[pickedWords.Count - 1];

    /// <summary>The request: everything after the category, as one line.</summary>
    public string Sentence => currentSelection.Count > 1
        ? string.Join(" ", currentSelection.GetRange(1, currentSelection.Count - 1))
        : "";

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
            pickedWords.RemoveAt(pickedWords.Count - 1);
            UpdateAACText();
        }
    }

    /// <summary>After a request is sent: back to just the category.</summary>
    public void KeepOnlyCategory()
    {
        while (currentSelection.Count > 1)
        {
            currentSelection.RemoveAt(currentSelection.Count - 1);
            pickedWords.RemoveAt(pickedWords.Count - 1);
        }
        detail = "";
        notes = "";
        UpdateAACText();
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
        pickedWords.Clear();
        UpdateAACText();
    }

    public void OnBackButtonPressed()
    {
        RemoveLastSelection();
    }
}
