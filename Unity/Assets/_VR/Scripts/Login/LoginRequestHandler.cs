#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Existing calibration login UI, now displaying a website pairing code.</summary>
public class LoginRequestHandler : MonoBehaviour
{
    public static LoginRequestHandler Instance;
    public TMP_InputField emailInputField;
    public Button sendLoginRequestButton;
    public Button HideKeyboardButton;
    public TextMeshProUGUI feedbackText;
    public GameObject ErrorBoader;
    public TextMeshProUGUI ErrorText;
    public Animator FeedbackAnim;
    public Image feedbackIcon;
    public Sprite check, error;
    public GameObject GuestModeButton;
    public Animator anim;
    public GameObject keyboardPanel;
    public LoginManager loginManager;

    private bool _waitingForLink;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        if (loginManager == null && FirebaseAuthHandler.Instance != null)
            loginManager = FirebaseAuthHandler.Instance.loginManager;
        if (loginManager == null)
            loginManager = FindObjectOfType<LoginManager>(true);
        if (sendLoginRequestButton != null) sendLoginRequestButton.onClick.AddListener(BeginPairing);
        if (HideKeyboardButton != null) HideKeyboardButton.onClick.AddListener(OnHideKeyboardButtonClick);
        Button guest = GuestModeButton != null ? GuestModeButton.GetComponent<Button>() : null;
        if (guest != null) guest.onClick.AddListener(ChooseGuest);
        if (DeviceAuthClient.Instance != null)
        {
            DeviceAuthClient.Instance.StatusChanged += ShowStatus;
            DeviceAuthClient.Instance.Paired += OnPaired;
        }
    }

    private void OnDestroy()
    {
        if (sendLoginRequestButton != null) sendLoginRequestButton.onClick.RemoveListener(BeginPairing);
        if (HideKeyboardButton != null) HideKeyboardButton.onClick.RemoveListener(OnHideKeyboardButtonClick);
        Button guest = GuestModeButton != null ? GuestModeButton.GetComponent<Button>() : null;
        if (guest != null) guest.onClick.RemoveListener(ChooseGuest);
        if (DeviceAuthClient.Instance != null)
        {
            DeviceAuthClient.Instance.StatusChanged -= ShowStatus;
            DeviceAuthClient.Instance.Paired -= OnPaired;
        }
        if (Instance == this) Instance = null;
    }

    public void OnXogoKeyboardSendEmail() { BeginPairing(); }
    public void InputFieldValueChange() { }

    public void BeginPairing()
    {
        if (DeviceAuthClient.Instance == null)
        {
            ShowStatus("Headset sign-in is not ready yet.");
            return;
        }
        _waitingForLink = true;
        if (emailInputField != null) emailInputField.gameObject.SetActive(false);
        if (keyboardPanel != null) keyboardPanel.SetActive(false);
        // Always a new code: a linked headset can add another account's link.
        DeviceAuthClient.Instance.BeginPairing();
    }

    private void OnPaired()
    {
        DeviceAuthClient client = DeviceAuthClient.Instance;
        if (!_waitingForLink || client == null) return;
        _waitingForLink = false;
        if (client.HasPendingPlayerChoice)
        {
            // A Caretaker approved: add only the Player(s) they choose, not all of them.
            AccountSelector chooser = FindObjectOfType<AccountSelector>(true);
            if (chooser != null)
            {
                ShowStatus("Headset linked. Choose the Player to add, or Add all.");
                if (keyboardPanel != null) keyboardPanel.SetActive(false);
                chooser.ShowPlayerChoice(client.PendingChoicePlayers, playerId =>
                {
                    bool added = playerId == null
                        ? client.AddAllPlayersFromPendingChoice()
                        : client.AddPlayerFromPendingChoice(playerId);
                    AccountManager.instance?.RefreshPlayers();
                    ShowStatus(added ? "Added to this headset. Choose a Player to continue."
                                     : "Could not add the Player. Get a new code to try again.");
                });
                return;
            }
            client.CancelPendingChoice();
            ShowStatus("Could not show the Players to add. Get a new code to try again.");
            return;
        }
        if (client.Players.Count == 0)
        {
            ShowStatus("Headset linked, but no Players are available yet. Link a Player on the website.");
            return;
        }
        AccountManager.instance?.RefreshPlayers();
        if (!string.IsNullOrEmpty(client.LastLinkedPlayerId))
        {
            // A Player approved: they are the one wearing the headset.
            ShowStatus("Headset linked. Loading your progress…");
            if (AccountManager.instance == null) return;
            AccountManager.instance.SelectLinkedPlayer(client.LastLinkedPlayerId, success =>
            {
                if (success) loginManager?.FinishLogin();
                else ShowStatus("Headset linked, but your progress could not load. Try again.");
            });
            return;
        }
        // A Caretaker approved: someone must choose which linked Player is playing.
        ShowStatus("Headset linked. Choose a Player to continue.");
        if (keyboardPanel != null) keyboardPanel.SetActive(false);
        AccountSelector selector = FindObjectOfType<AccountSelector>(true);
        if (selector != null) selector.ShowFromLoginPanel();
    }

    private void ShowStatus(string message)
    {
        if (feedbackText != null) feedbackText.text = message;
        if (feedbackIcon != null) feedbackIcon.gameObject.SetActive(false);
        if (FeedbackAnim != null)
        {
            FeedbackAnim.gameObject.SetActive(true);
            FeedbackAnim.Play("FeedbackPopUp");
        }
        // Keep the pairing code visible until approval or expiry. Do not use
        // the old 3-second toast timeout for a 10-minute device code.
    }

    private void ChooseGuest()
    {
        _waitingForLink = false;
        AccountManager.instance?.ChooseGuest();
    }

    public void ShowPopup(string content, int iconIndex) { ShowStatus(content); }

    private void OnHideKeyboardButtonClick()
    {
        _waitingForLink = false;
        if (emailInputField != null) emailInputField.gameObject.SetActive(false);
        if (keyboardPanel != null) keyboardPanel.SetActive(false);
        if (anim != null) anim.Play("HideKeyboard");
        if (GuestModeButton != null)
        {
            GameManager.currentButton = GuestModeButton;
            GuestModeButton.GetComponent<BaseButton>()?.Highlighted();
        }
    }
}
#endif
