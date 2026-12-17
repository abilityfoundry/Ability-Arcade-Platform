using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The board's Send button. It uploads the request built at the top of the
/// board to the Player's task list, which the caretaker's app lists and is
/// notified of. <see cref="OpenBoardUIManager"/> makes it from the Back button
/// and shows it while there is something to send.
/// </summary>
public class OpenBoardSendButton : BaseButton
{
    public Color normalBg = Color.white;
    public Color highlightedBg = new Color(0.9f, 0.9f, 1f);

    // The words the AAC side panel has always used when sending a request.
    private const string SendLabel = "Send";
    private const string SendingLabel = "Sending…";
    private const string FailedLabel = "Could not send. Try again";
    private const string FailedSpeech = "Could not send request. Please try again.";

    private AACTextManager aacTextManager;
    private bool sending;
    // One id per request, so a retry after a lost reply is not a second task.
    private string taskId;
    private string taskSignature;
    private string failedSentence;

    public bool Sending => sending;

    protected override void Awake()
    {
        base.Awake();
        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
        Button uiBtn = GetComponent<Button>() ?? gameObject.AddComponent<Button>();
        // The Back button's clicks are not this button's.
        uiBtn.onClick = new Button.ButtonClickedEvent();
        uiBtn.onClick.AddListener(GoConfirm);
    }

    public override void Highlighted() => bgImage.color = highlightedBg;
    public override void DeHighlighted() => bgImage.color = normalBg;

    /// <summary>Puts the label back to Send once the request changes after a failure.</summary>
    public void Refresh()
    {
        if (!sending && txt != null && aacTextManager.Sentence != failedSentence)
        {
            failedSentence = null;
            txt.text = SendLabel;
        }
    }

    public override async void GoConfirm()
    {
        string sentence = aacTextManager.Sentence;
        if (sending || string.IsNullOrWhiteSpace(sentence)) return;
#if !UNITY_WEBGL || UNITY_EDITOR
        sending = true;
        string category = aacTextManager.category;
        string playerId = FirestoreService.Instance != null ? FirestoreService.Instance.GetClientId() : "";
        string signature = playerId + "\n" + category + "\n" + sentence;
        if (taskId == null || taskSignature != signature)
        {
            taskId = Guid.NewGuid().ToString("D");
            taskSignature = signature;
        }
        if (txt != null) txt.text = SendingLabel;
        try
        {
            if (FirestoreService.Instance == null)
                throw new InvalidOperationException("Player task service is unavailable.");
            await FirestoreService.Instance.AddTaskForClient(playerId, category, sentence, "", taskId);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AAC] Could not send Player task: " + e.Message);
            sending = false;
            if (this == null) return;
            failedSentence = sentence;
            if (txt != null) txt.text = FailedLabel;
            Narration.Speak(FailedSpeech);
            return;
        }
        sending = false;
        taskId = null;
        if (this == null) return;
        if (txt != null) txt.text = SendLabel;
        aacTextManager.KeepOnlyCategory();
        OpenBoardUIManager.instance.ShowCategoryRoot();
        Narration.SpeakCurrentButton();
#endif
    }
}
