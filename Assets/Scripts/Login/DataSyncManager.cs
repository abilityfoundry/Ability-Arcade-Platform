using UnityEngine;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;

public class DataSyncHandler : MonoBehaviour
{
    private FirebaseAuth auth;
    private FirebaseFirestore db;
    private string clientId;

    void Start()
    {
        auth = FirebaseAuth.DefaultInstance;
        db = FirebaseFirestore.DefaultInstance;

        if (auth.CurrentUser != null)
        {
            clientId = auth.CurrentUser.UserId;
            Debug.Log($"User is already signed in: {auth.CurrentUser.Email} ({clientId})");
            FetchDataFromFirestore();
        }
        else
        {
            Debug.Log("No user is signed in.");
            // Listen for authentication state changes
            auth.StateChanged += OnAuthStateChanged;
        }

    }

    void OnDestroy()
    {
        auth.StateChanged -= OnAuthStateChanged;
    }

    private void OnAuthStateChanged(object sender, System.EventArgs eventArgs)
    {
        if (auth.CurrentUser != null && clientId != auth.CurrentUser.UserId)
        {
            clientId = auth.CurrentUser.UserId;
            FetchDataFromFirestore();
        }
    }

    // Fetch data from Firestore
    public void FetchDataFromFirestore()
    {
        Debug.Log("FetchDataFromFirestore");
        DocumentReference docRef = db.Collection("client_accounts").Document(clientId);
        docRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted)
            {
                DocumentSnapshot snapshot = task.Result;
                if (snapshot.Exists)
                {
                    Dictionary<string, object> clientData = snapshot.ToDictionary();

                    // Fetch game_data
                    if (clientData.TryGetValue("game_data", out object gameDataObj) && gameDataObj != null)
                    {
                        if (gameDataObj is Dictionary<string, object> gameDataDict && gameDataDict.Count > 0)
                        {
                            // Check if "timestamp" exists in gameData
                            if (gameDataDict.TryGetValue("timestamp", out object timestamp) && timestamp != null)
                            {
                                // Process gameData
                                Debug.Log("Game Data fetched: " + timestamp.ToString());
                            }
                            else
                            {
                                Debug.Log("Game Data fetched but 'timestamp' key is missing or null.");
                            }
                        }
                        else
                        {
                            Debug.Log("Game Data is empty or not a valid dictionary.");
                        }
                    }
                    else
                    {
                        Debug.Log("No game_data found or it is null.");
                    }

                    // Fetch aac_data
                    if (clientData.TryGetValue("aac_data", out object aacDataObj) && aacDataObj != null)
                    {
                        if (aacDataObj is Dictionary<string, object> aacDataDict && aacDataDict.Count > 0)
                        {
                            // Check if "timestamp" exists in aacData
                            if (aacDataDict.TryGetValue("timestamp", out object timestamp) && timestamp != null)
                            {
                                // Process aacData
                                Debug.Log("AAC Data fetched: " + timestamp.ToString());
                            }
                            else
                            {
                                Debug.Log("AAC Data fetched but 'timestamp' key is missing or null.");
                            }
                        }
                        else
                        {
                            Debug.Log("AAC Data is empty or not a valid dictionary.");
                        }
                    }
                    else
                    {
                        Debug.Log("No aac_data found or it is null.");
                    }
                }
                else
                {
                    Debug.LogError("Client document does not exist!");
                }
            }
            else
            {
                Debug.LogError("Failed to fetch client data: " + task.Exception);
            }
        });
    }


    // Update game_data in Firestore
    public void UpdateGameData(Dictionary<string, object> gameData)
    {
        DocumentReference docRef = db.Collection("client_accounts").Document(clientId);
        docRef.UpdateAsync("game_data", gameData).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted)
            {
                Debug.Log("Game Data updated successfully.");
            }
            else
            {
                Debug.LogError("Failed to update Game Data: " + task.Exception);
            }
        });
    }

    // Update aac_data in Firestore
    public void UpdateAACData(Dictionary<string, object> aacData)
    {
        DocumentReference docRef = db.Collection("client_accounts").Document(clientId);
        docRef.UpdateAsync("aac_data", aacData).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted)
            {
                Debug.Log("AAC Data updated successfully.");
            }
            else
            {
                Debug.LogError("Failed to update AAC Data: " + task.Exception);
            }
        });
    }

    public void UpdateGameDataWithTimestamp()
    {
        if (string.IsNullOrEmpty(clientId))
        {
            Debug.LogError("Cannot update Game Data: clientId is null or empty.");
            return;
        }

        Dictionary<string, object> gameData = new Dictionary<string, object>
        {
            { "timestamp", System.DateTime.UtcNow.ToString("o") }
            // Add other game data fields here if needed
        };

        UpdateGameData(gameData);
    }

    // Method to update AAC data with current timestamp
    public void UpdateAACDataWithTimestamp()
    {
        if (string.IsNullOrEmpty(clientId))
        {
            Debug.LogError("Cannot update AAC Data: clientId is null or empty.");
            return;
        }

        Dictionary<string, object> aacData = new Dictionary<string, object>
        {
            { "timestamp", System.DateTime.UtcNow.ToString("o") }
            // Add other AAC data fields here if needed
        };

        UpdateAACData(aacData);
    }
}
