using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System;

public class AACSideOptionButton : BaseButton
{

  
    public Color normalBgColor, highlightedBgColor,normalTextColor, highlightedTextColor;
    public GameObject parentButton,thisPanel;
    public AACTextManager aacTextManager;
    private bool _sending;
    private string _taskId;
    private string _taskSignature;


    private void Start()
    {
        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
    }

    public override void Highlighted()
    {
        SetBgColor(highlightedBgColor);
        txt.color = highlightedTextColor;
    }

    public override void DeHighlighted()
    {
        SetBgColor(normalBgColor);
        txt.color = normalTextColor;
    }

    private void SetBgColor(Color color)
    {
        if (bgImage != null)
        {
            bgImage.color = color;
        }
        else
        {
            Debug.LogWarning("bgImage is not set or not an Image component.");
        }
    }
    public void GoSend() {
        parentButton.GetComponent<AACItemButton>().SpawnPrefabAsChild(this.gameObject);
    }
 

    public async void Send()
    {
        if (_sending) return;
        _sending = true;
#if !UNITY_WEBGL || UNITY_EDITOR
        string requestedText = aacTextManager.AACText.text;
        string playerId = FirestoreService.Instance != null ? FirestoreService.Instance.GetClientId() : "";
        string signature = playerId + "\n" + aacTextManager.category + "\n" +
            requestedText + "\n" + aacTextManager.detail + "\n" + aacTextManager.notes;
        if (_taskId == null || _taskSignature != signature)
        {
            _taskId = Guid.NewGuid().ToString("D");
            _taskSignature = signature;
        }
        if (txt != null) txt.text = "Sending…";
        try
        {
            if (FirestoreService.Instance == null)
                throw new InvalidOperationException("Player task service is unavailable.");
            string details = aacTextManager.detail +
                (string.IsNullOrEmpty(aacTextManager.notes) ? "" : "\n" + aacTextManager.notes);
            await FirestoreService.Instance.AddTaskForClient(playerId,
                aacTextManager.category, requestedText, details, _taskId);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AAC] Could not send Player task: " + e.Message);
            if (this != null && txt != null) txt.text = "Could not send. Try again";
            Narration.Speak("Could not send request. Please try again.");
            _sending = false;
            return;
        }
        if (this == null) return;
        TCPServer.Instance?.SendTodoListTask(requestedText);
#endif
        aacTextManager.ResetDetail();
        aacTextManager.OnBackButtonPressed();
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = parentButton;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();

        Narration.SpeakCurrentButton();
        Destroy(thisPanel);
    }

    public void Cancel()
    {
        aacTextManager.OnBackButtonPressed();
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = parentButton;
        parentButton.GetComponent<AACSideOptionButton>().parentButton.GetComponent<AACItemButton>().StopFocus();
        Debug.Log("Entered the corresponding panel; current button: " + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        
        Narration.SpeakCurrentButton();
        Destroy(thisPanel);
     
    }
}
