#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Firestore;
using Firebase.Functions;
using Firebase.Storage;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AccountManager : MonoBehaviour
{
    public static AccountManager instance;
    private FirebaseAuth auth;
    private FirebaseFunctions functions;
    public UserAccount currentAccount;
    [SerializeField]
    public List<UserAccount> savedAccounts = new List<UserAccount>(); // Store logged-in accounts with tokens

    [SerializeField]
    private int selectedAccountIndex = 0; // Index to keep track of the selected account in the dropdown

    private string saveFilePath; // Path for savedAccounts JSON file

    private void Awake()
    {
        auth = FirebaseAuth.DefaultInstance;
        functions = FirebaseFunctions.DefaultInstance;
        saveFilePath = Path.Combine(Application.persistentDataPath, "savedAccounts.json");
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        LoadAccounts();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        TrySetupAccountSelector();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TrySetupAccountSelector();
    }

    /// <summary>
    /// Build account slots while SelectAccountPanel is still inactive so
    /// UIContainer.Awake can fade them with the rest of the page.
    /// </summary>
    private static void TrySetupAccountSelector()
    {
        AccountSelector selector = null;
        AccountSelector[] found = FindObjectsOfType<AccountSelector>(true);
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] != null && found[i].gameObject.scene.IsValid() &&
                found[i].gameObject.scene.isLoaded)
            {
                selector = found[i];
                break;
            }
        }
        if (selector == null)
        {
            return;
        }
        if (ClientAvatarDisplay.instance != null)
        {
            ClientAvatarDisplay.instance.accountSelector = selector;
        }
        selector.SetupUI();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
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
            Debug.Log("Account added: " + user.UserId+"current count:"+savedAccounts.Count);
            currentAccount = GetCurrentAccount();
            SaveAccounts();
        }
    }
    public UserAccount GetCurrentAccount() {
    return new UserAccount { email = auth.CurrentUser.Email, userId = auth.CurrentUser.UserId };
    }
    private void SaveAccounts()
    {


        try
        {
            // Convert the list to JSON
            string json = JsonUtility.ToJson(new UserAccountListWrapper { accounts = savedAccounts }, true);

            // Save to file
            File.WriteAllText(saveFilePath, json);

            Debug.Log("Accounts saved successfully to " + saveFilePath);
        }
        catch (Exception ex)
        {
            Debug.LogError("Failed to save accounts: " + ex.Message);
        }
    }

    private void LoadAccounts()
    {
        try
        {
            // Check if the file exists
            if (File.Exists(saveFilePath))
            {
                // Read JSON from file
                string json = File.ReadAllText(saveFilePath);

                // Deserialize JSON to savedAccounts
                UserAccountListWrapper wrapper = JsonUtility.FromJson<UserAccountListWrapper>(json);
                if (wrapper != null && wrapper.accounts != null)
                {
                    savedAccounts = wrapper.accounts;
                }

                Debug.Log("Accounts loaded successfully. SavedAccounts count"+ savedAccounts.Count);
            }
            else
            {
                Debug.Log("No saved accounts file found. Starting with an empty list.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Failed to load accounts: " + ex.Message);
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
            DataSyncHandler.instance.SelectAACData();
            GameManager.instance.LoadAuthenticatedPlayerSave();
            currentAccount = account;
            Debug.Log("Already signed in as this user: " + account.userId);
            return;
        }

        // Request the token while still signed in as the current account, so
        // generateCustomToken's caller is an authenticated Firebase session
        // (required once that function's auth check is restored). Only sign
        // out of the current account after the new token actually arrives,
        // so a failed/cancelled request leaves the current session intact.
        GetCustomTokenFromServer(account.userId).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError("Failed to get custom token: " + task.Exception);
                return;
            }

            string customToken = task.Result;
            auth.SignOut();
            CloudSyncHost.Instance?.ClearVrIdentity();
            SignInWithCustomToken(customToken);
        });
    }

    public void SwitchAccountByEmail(string email)
    {
        
        if (string.IsNullOrEmpty(email))
        {
            Debug.LogError("Email is empty or null. Please provide a valid email.");
            return;
        }

       
        UserAccount account = savedAccounts.FirstOrDefault(acc => acc.email == email);

        if (account == null)
        {
            Debug.LogError("No account found with the provided email: " + email);
            return;
        }

        
        if (auth.CurrentUser != null && auth.CurrentUser.UserId == account.userId)
        {
            DataSyncHandler.instance.SelectAACData();
            GameManager.instance.LoadAuthenticatedPlayerSave();
            currentAccount = account;
            Debug.Log("Already signed in as this user: " + account.userId);
            return;
        }


        // Same ordering as SwitchAccount: request the token while still
        // signed in as the current account, and only sign out on success.
        GetCustomTokenFromServer(account.userId).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError("Failed to get custom token for email: " + email + ". Error: " + task.Exception);
                return;
            }

            string customToken = task.Result;
            auth.SignOut();
            CloudSyncHost.Instance?.ClearVrIdentity();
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
            CloudSyncHost.Instance?.ResolveVrIdentity();
            GameManager.instance.LoadAuthenticatedPlayerSave();
        });
    }


    public List<string> AccountsToString(List<UserAccount> userAccounts)
    {
       
        if (userAccounts == null || userAccounts.Count == 0)
        {
            return new List<string>();
        }

      
        return userAccounts.Select(account => account.email).ToList();
    }

}

#endif
