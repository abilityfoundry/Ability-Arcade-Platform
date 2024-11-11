using UnityEngine;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using System.Collections.Generic;
using System.Linq;

[ExecuteAlways] // Enables the dropdown to be shown in edit mode as well
public class AccountManager : MonoBehaviour
{
    private FirebaseAuth auth;
    private FirebaseFirestore db;

    [SerializeField]
    private List<string> savedAccounts = new List<string>(); // Store logged-in account UIDs

    [SerializeField]
    private int selectedAccountIndex = 0; // Index to keep track of the selected account in the dropdown

    private void Awake()
    {
        auth = FirebaseAuth.DefaultInstance;
        db = FirebaseFirestore.DefaultInstance;

        if (auth.CurrentUser != null)
        {
            string currentUserId = auth.CurrentUser.UserId;
            AddAccount(currentUserId);
        }
    }

    // Add a logged-in account UID to the list if it's not already there
    public void AddAccount(string userId)
    {
        if (!savedAccounts.Contains(userId))
        {
            savedAccounts.Add(userId);
            Debug.Log("Account added: " + userId);
        }
    }

    // Display the dropdown in the Inspector and allow switching accounts
    private void OnValidate()
    {
        if (selectedAccountIndex >= 0 && selectedAccountIndex < savedAccounts.Count)
        {
            string selectedUserId = savedAccounts[selectedAccountIndex];
            SwitchAccount(selectedUserId);
        }
    }

    // Switch account based on the selected user ID
    public void SwitchAccount(string userId)
    {
        if (auth.CurrentUser != null && auth.CurrentUser.UserId == userId)
        {
            Debug.Log("Already signed in as this user: " + userId);
            return;
        }

        auth.SignOut();
        auth.SignInWithCustomTokenAsync(GetCustomTokenForUser(userId)).ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled)
            {
                Debug.LogError("Switching account was canceled.");
                return;
            }
            if (task.IsFaulted)
            {
                Debug.LogError("Switching account encountered an error: " + task.Exception);
                return;
            }

            FirebaseUser newUser = task.Result.User;
            Debug.LogFormat("Switched to user: {0} ({1})", newUser.Email, newUser.UserId);
        });
    }

    // Simulate obtaining a custom token for a user
    private string GetCustomTokenForUser(string userId)
    {
        // TODO: Replace this method with actual token retrieval logic for each user
        return "dummycustom_token_for" + userId;
    }
}