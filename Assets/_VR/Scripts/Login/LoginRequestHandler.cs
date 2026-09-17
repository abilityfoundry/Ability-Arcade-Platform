#if !UNITY_WEBGL || UNITY_EDITOR

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using TMPro;
using System.Collections.Generic;

using Firebase.Firestore; // Import Firebase Firestore
using Firebase.Extensions;

public class LoginRequestHandler : MonoBehaviour
{
    public static LoginRequestHandler Instance;
    public TMP_InputField emailInputField;  // Reference to the TMP InputField for email input
    public Button sendLoginRequestButton;   // Reference to the button
    public Button HideKeyboardButton;
    public TextMeshProUGUI feedbackText;    // Reference to display feedback to the user
    public GameObject ErrorBoader;
    public TextMeshProUGUI ErrorText;
    public Animator FeedbackAnim;
    public Image feedbackIcon;
    public Sprite check, error;
    private Coroutine hideCoroutine;

    public GameObject GuestModeButton;
    public Animator anim;
    public GameObject keyboardPanel;
    // Replace with your Firebase Cloud Function URL for login request
    private string loginRequestUrl = "https://loginrequest-pqqffneoia-uc.a.run.app"; // Replace with your URL
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // Add listener to the button
        sendLoginRequestButton.onClick.AddListener(OnSendLoginRequestButtonClick);
        HideKeyboardButton.onClick.AddListener(OnHideKeyboardButtonClick);
    }

    private void OnDestroy()
    {
        if (sendLoginRequestButton != null)
        {
            sendLoginRequestButton.onClick.RemoveListener(OnSendLoginRequestButtonClick);
        }
        if (HideKeyboardButton != null)
        {
            HideKeyboardButton.onClick.RemoveListener(OnHideKeyboardButtonClick);
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }
    public void OnXogoKeyboardSendEmail()
    {
        Debug.Log("Phone Send Email");
        OnSendLoginRequestButtonClick();
    }
    public void InputFieldValueChange()
    {

        ErrorBoader.SetActive(false);
        ErrorText.gameObject.SetActive(false);
    }
    private bool IsValidEmail(string email)
    {

        return System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    }
    // This method is called when the button is clicked
   

    // Method to check if the email exists in caretaker_accounts
    void CheckIfEmailIsInCaretakerAccounts(string email)
    {
        FirebaseFirestore db = FirebaseFirestore.DefaultInstance;

        // Query the 'caretaker_accounts' collection where 'email' equals the provided email
        Query query = db.Collection("caretaker_accounts").WhereEqualTo("email", email);

        // Execute the query
        query.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                // Handle the error
                ErrorBoader.SetActive(true);
                ErrorText.gameObject.SetActive(true);
                ErrorText.text = XogoCopy.Format(XogoCopy.Key.EmailError, task.Exception.Message);
                Debug.LogError("Error checking email in caretaker_accounts: " + task.Exception);
            }
            else if (task.IsCompleted)
            {
                QuerySnapshot snapshot = task.Result;

                if (snapshot.Count > 0)
                {
                    // The email exists in caretaker_accounts
                    ErrorBoader.SetActive(true);
                    ErrorText.gameObject.SetActive(true);
                    ErrorText.text = XogoCopy.Get(XogoCopy.Key.CaretakerEmail);
                    Debug.Log("Email found in caretaker_accounts.");
                }
                else
                {
                    FeedbackAnim.gameObject.SetActive(true);
                    feedbackIcon.gameObject.SetActive(false);
                    feedbackText.text = XogoCopy.Get(XogoCopy.Key.SendingEmail);
                    FeedbackAnim.Play("FeedbackPopUp");// The email does not exist in caretaker_accounts, proceed to send the login request
                    StartCoroutine(SendLoginRequest(email));
                }
            }
        });
    }

    // Coroutine to send HTTP POST request to Firebase Cloud Function

    public void ShowPopup(string newContent, int iconIndex)
    {
        switch (iconIndex)
        {
            case 0:
                feedbackIcon.gameObject.SetActive(false);
                break;
            case 1:
                feedbackIcon.gameObject.SetActive(true);
                feedbackIcon.sprite = check;
                break;
            case 2:
                feedbackIcon.gameObject.SetActive(true);
                feedbackIcon.sprite = error;
                break;
            default:
                feedbackIcon.gameObject.SetActive(false);
                break;


        }

        feedbackText.text = newContent;
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
        }

        // 确保弹窗可见
        FeedbackAnim.gameObject.SetActive(true);
        FeedbackAnim.Play("FeedbackPopUp");

        // 启动新的隐藏协程
        hideCoroutine = StartCoroutine(HideAfterDelay(3f)); // 3秒后隐藏
    }

    private IEnumerator HideAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay); // 等待指定时间
        FeedbackAnim.gameObject.SetActive(false); // 隐藏弹窗
    }

    void OnSendLoginRequestButtonClick()
    {
        string email = emailInputField.text.Trim();  // Get the email from the input field and trim whitespace

        // Check if the email is not empty
        if (!IsValidEmail(email))
        {
            ErrorBoader.SetActive(true);
            ErrorText.text = XogoCopy.Get(XogoCopy.Key.ValidEmail);
            ShowPopup(XogoCopy.Format(XogoCopy.Key.LoginErrorPrefix, XogoCopy.Get(XogoCopy.Key.ValidEmail)), 2);
            ErrorText.gameObject.SetActive(true);
            return;
        }

     
        CheckIfEmailIsInCaretakerAccounts(email);
      
    }
    void OnHideKeyboardButtonClick() {
        TCPServer.Instance.needKeyboard = false;
        emailInputField.gameObject.SetActive(false);
        keyboardPanel.SetActive(false);
        anim.Play("HideKeyboard");
        GameManager.currentButton = GuestModeButton;
        GuestModeButton.GetComponent<BaseButton>().Highlighted();

    }
    // Coroutine to send HTTP POST request to Firebase Cloud Function
    IEnumerator SendLoginRequest(string email)
    {
        // Create a form and add the email as a field
        WWWForm form = new WWWForm();
        form.AddField("email", email);

        // Send the POST request to the Cloud Function
        using (UnityWebRequest www = UnityWebRequest.Post(loginRequestUrl, form))
        {
            // Wait for the response
            yield return www.SendWebRequest();

            // Handle the response
            if (www.result == UnityWebRequest.Result.ConnectionError || www.result == UnityWebRequest.Result.ProtocolError)
            {
                // Show error message in feedback text
                ShowPopup(XogoCopy.Format(XogoCopy.Key.LoginErrorPrefix, www.error), 2);
                Debug.LogError("Error sending login request: " + www.error);
            }
            else
            {
                // Parse the response to get the loginToken
                string jsonResponse = www.downloadHandler.text;
                Debug.Log("Response from server: " + jsonResponse);

                LoginRequestResponse response = JsonUtility.FromJson<LoginRequestResponse>(jsonResponse);

                if (!string.IsNullOrEmpty(response.loginToken))
                {
                    // Start polling for approval using the loginToken
                    ShowPopup(XogoCopy.Get(XogoCopy.Key.LoginSent), 1);
                    Debug.Log("Login Token: " + response.loginToken);

                    // Start polling or listening for approval
                    FirebaseAuthHandler.Instance.StartPollingForApproval(response.loginToken);
                }
                else
                {
                    ShowPopup(XogoCopy.Get(XogoCopy.Key.LoginTokenMissing), 2);
                    Debug.LogError("Login token not received.");
                }
            }
        }
    }


}



// Class to parse the JSON response from loginRequest function
[System.Serializable]
public class LoginRequestResponse
{
    public string message;
    public string loginToken;
}
#endif
