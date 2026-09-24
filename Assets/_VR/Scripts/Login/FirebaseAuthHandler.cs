#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using System.Collections;
using System.Collections.Generic;
using Firebase.Functions;
using System.Threading.Tasks;
using Firebase.Extensions; // Ensure this namespace is included


public class FirebaseAuthHandler : MonoBehaviour
{
    public static FirebaseAuthHandler Instance;

    private FirebaseAuth auth;
    private FirebaseFirestore db;
    private FirebaseFunctions functions;
    public SaveGameManager SaveGameManager;
    public LoginManager loginManager;
    public LoginRequestHandler loginRequestHandler;
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Initialize Firebase services
        auth = FirebaseAuth.DefaultInstance;
        db = FirebaseFirestore.DefaultInstance;
        functions = FirebaseFunctions.DefaultInstance;

        if (db == null)
        {
            Debug.LogError("FirebaseFirestore initialization failed.");
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }


    // Start polling or listening for approval
    public void StartPollingForApproval(string loginToken)
    {
        StartCoroutine(PollForApproval(loginToken));
    }

    // Coroutine to poll Firestore for approval status
    IEnumerator PollForApproval(string loginToken)
    {
        if (db == null)
        {
            Debug.LogError("Firestore instance (db) is null.");
            yield break;
        }

        DocumentReference docRef = db.Collection("loginSessions").Document(loginToken);
        if (docRef == null)
        {
            Debug.LogError("Document reference is null.");
            yield break;
        }

        while (true)
        {
            Task<DocumentSnapshot> task = docRef.GetSnapshotAsync();
            yield return new WaitUntil(() => task.IsCompleted);

            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError("Error retrieving Firestore document: " + task.Exception?.ToString());
                yield break;
            }

            if (task.Result != null && task.Result.Exists)
            {
               
                var data = task.Result.ToDictionary();
                if (data != null && data.ContainsKey("approved") && (bool)data["approved"])
                {
                    Debug.Log("Approval detected. Getting custom token...");
                    GetCustomToken(loginToken);
                    yield break;
                }
            }
            yield return new WaitForSeconds(5);
        }
    }


    void GetCustomToken(string loginToken)
    {
        if (string.IsNullOrEmpty(loginToken))
        {
            Debug.LogError("loginToken is null or empty!");
            return;
        }

        Debug.Log("GetCustomToken called with loginToken: " + loginToken);

        var data = new Dictionary<string, object>
        {
            { "token", loginToken }
        };

        Debug.Log("Data being sent to Cloud Function: " + JsonUtility.ToJson(data));

        var function = functions.GetHttpsCallable("getCustomToken");
        function.CallAsync(data).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                foreach (var exception in task.Exception.Flatten().InnerExceptions)
                {
                    Debug.LogError("Error calling getCustomToken: " + exception.Message);
                }
            }
            else
            {
                var resultData = task.Result.Data as IDictionary;
                if (resultData != null && resultData.Contains("customToken"))
                {
                    string customToken = resultData["customToken"] as string;
                    Debug.Log("Custom Token received: " + customToken);

                    // Sign in with the custom token
                    SignInWithToken(customToken);
                }
                else
                {
                    Debug.LogError("Custom Token not found in the function result.");
                }
            }
        });
    }

    // Function to sign in with a custom token
    public void SignInWithToken(string customToken)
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
            Debug.LogFormat("User signed in successfully: {0} ({1})", newUser.Email, newUser.UserId);

            // Add account to AccountManager
            AccountManager accountManager = FindObjectOfType<AccountManager>();
            if (accountManager != null)
            {
                accountManager.AddAccount(newUser);
            }
            else
            {
                Debug.LogError("AccountManager not found in the scene.");
            }

            
          
            //ClientAvatarDisplay.instance.UpdateAvatar();
            DataSyncHandler dataSyncHandler = FindObjectOfType<DataSyncHandler>();
            if (dataSyncHandler != null)
            {
            
            }
            else
            {
                Debug.LogError("DataSyncHandler not found in the scene.");
            }
            SaveGameAndChangePanel();
        });
    }


    public void SaveGameAndChangePanel()
    {

        loginManager.FinishLogin();
        TCPServer.Instance.needKeyboard = false;
            DataSyncHandler.instance.SelectAACData();
            // Configure() already ran (usually before this login happened), so its
            // one-shot identity resolve either never had a Firebase user to resolve
            // or resolved a different, now-stale user. Re-run it for whoever just
            // signed in.
            CloudSyncHost.Instance?.ResolveVrIdentity();
            GameManager.instance.LoadAuthenticatedPlayerSave();

    }
}
#endif
