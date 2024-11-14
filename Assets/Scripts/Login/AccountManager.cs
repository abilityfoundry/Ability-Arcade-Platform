using UnityEngine;
using Firebase.Auth;
using Firebase;
using Firebase.Extensions;
using Firebase.Functions;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Networking;
using System.Collections;
using System.Threading.Tasks; // Added this line
using System; // For Exception

[ExecuteAlways] // Enables the dropdown to be shown in edit mode as well
public class AccountManager : MonoBehaviour
{
    private FirebaseAuth auth;
    private FirebaseFunctions functions;

    [SerializeField]
    public List<UserAccount> savedAccounts = new List<UserAccount>(); // Store logged-in accounts with tokens

    [SerializeField]
    private int selectedAccountIndex = 0; // Index to keep track of the selected account in the dropdown

    private int previousSelectedIndex = -1;

    private void Awake()
    {
        auth = FirebaseAuth.DefaultInstance;
        functions = FirebaseFunctions.DefaultInstance;
    }

    private void OnValidate()
    {
        if (selectedAccountIndex != previousSelectedIndex)
        {
            previousSelectedIndex = selectedAccountIndex;
            SwitchAccount(selectedAccountIndex);
        }
    }

    public void AddAccount(FirebaseUser user)
    {
        if (!savedAccounts.Any(account => account.userId == user.UserId))
        {
            var tokenInfo = new UserAccount
            {
                userId = user.UserId,
                email = user.Email
            };

            savedAccounts.Add(tokenInfo);
            Debug.Log("Account added: " + user.UserId);
        }
    }

    public void SwitchAccount(int index)
    {
        Debug.Log("Switching account: " + index);
        if (index < 0 || index >= savedAccounts.Count)
        {
            Debug.LogError("Selected account index is out of range.");
            return;
        }

        UserAccount account = savedAccounts[index];

        if (auth.CurrentUser != null && auth.CurrentUser.UserId == account.userId)
        {
            Debug.Log("Already signed in as this user: " + account.userId);
            return;
        }

        // Sign out the current user
        auth.SignOut();

        // Get a new custom token from the backend
        GetCustomTokenFromServer(account.userId).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError("Failed to get custom token: " + task.Exception);
                return;
            }

            string customToken = task.Result;
            SignInWithCustomToken(customToken);
        });
    }

    private Task<string> GetCustomTokenFromServer(string userId)
    {
        // Call your Firebase Function or backend endpoint to get the custom token
        var function = FirebaseFunctions.DefaultInstance.GetHttpsCallable("generateCustomToken");
        return function.CallAsync(new Dictionary<string, object> { { "userId", userId } })
            .ContinueWith(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    throw task.Exception;
                }

                var resultData = task.Result.Data as IDictionary;
                if (resultData != null && resultData.Contains("customToken"))
                {
                    return resultData["customToken"] as string;
                }
                else
                {
                    throw new Exception("Custom token not found in the function result.");
                }
            });
    }


    private void SignInWithCustomToken(string customToken)
    {
        auth.SignInWithCustomTokenAsync(customToken).ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled)
            {
                Debug.LogError("SignInWithCustomTokenAsync was canceled.");
                return;
            }
            if (task.IsFaulted)
            {
                Debug.LogError("SignInWithCustomTokenAsync encountered an error: " + task.Exception);
                return;
            }

            FirebaseUser newUser = task.Result.User;
            Debug.LogFormat("Switched to user: {0} ({1})", newUser.Email, newUser.UserId);

            // Update or add the account in savedAccounts if necessary
            AddAccount(newUser);
        });
    }
}

[System.Serializable]
public class UserAccount
{
    public string userId;
    public string email;
}
