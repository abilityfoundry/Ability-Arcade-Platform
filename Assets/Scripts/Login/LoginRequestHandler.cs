using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using TMPro;
using System.Collections.Generic;

public class LoginRequestHandler : MonoBehaviour
{
    public TMP_InputField emailInputField;  // Reference to the TMP InputField for email input
    public Button sendLoginRequestButton;   // Reference to the button
    public TextMeshProUGUI feedbackText;    // Reference to display feedback to the user
    public static LoginRequestHandler Instance;
    // Replace with your Firebase Cloud Function URL for login request
    private string loginRequestUrl = "https://loginrequest-pqqffneoia-uc.a.run.app"; // Replace with your URL
    private void Awake()
    {
        if (Instance == null) {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void OnXogoKeyboardSendEmail() {

        OnSendLoginRequestButtonClick();
    }
    void Start()
    {
        // Add listener to the button
        sendLoginRequestButton.onClick.AddListener(OnSendLoginRequestButtonClick);
    }

    // This method is called when the button is clicked
    void OnSendLoginRequestButtonClick()
    {
        string email = emailInputField.text;  // Get the email from the input field

        // Check if the email is not empty
        if (string.IsNullOrEmpty(email))
        {
            feedbackText.text = "Please enter a valid email.";
            return;
        }

        // Call the coroutine to send the request
        StartCoroutine(SendLoginRequest(email));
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
                feedbackText.text = "Error: " + www.error;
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
                    feedbackText.text = "Login request sent! Check your email.";
                    Debug.Log("Login Token: " + response.loginToken);

                    // Start polling or listening for approval
                    FirebaseAuthHandler.Instance.StartPollingForApproval(response.loginToken);
                }
                else
                {
                    feedbackText.text = "Error: Login token not received.";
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
