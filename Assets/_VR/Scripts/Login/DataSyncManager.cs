#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using Firebase.Storage;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text;
using System;
using UnityEngine.Playables;
using UnityEngine.Networking;

public class DataSyncHandler : MonoBehaviour
{
    public static DataSyncHandler instance;
    private FirebaseAuth auth;
    private FirebaseFirestore db;
    private FirebaseStorage storage;
    private string clientId;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(this);
        }
        else {
           Destroy(this);
        
        }
    }
    void Start()
    {
        auth = FirebaseAuth.DefaultInstance;
        db = FirebaseFirestore.DefaultInstance;
        storage = FirebaseStorage.GetInstance("gs://xogo-test.firebasestorage.app");

        if (auth.CurrentUser != null)
        {
            clientId = auth.CurrentUser.UserId;
            GameManager.currentClientId = clientId;
            GameManager.currentClientName = auth.CurrentUser.DisplayName;
            Debug.Log($"User is already signed in: {auth.CurrentUser.Email} ({clientId})");
           AccountManager.instance.AddAccount(auth.CurrentUser);
            auth.StateChanged += OnAuthStateChanged;
        }
        else
        {
            Debug.Log("No user is signed in.");
          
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
            GameManager.currentClientId = clientId;           
            Debug.Log("Update ClientID");

            SelectAACData();
            if (GameManager.instance != null)
            {
                GameManager.instance.LoadAuthenticatedPlayerSave();
            }
        }
    }

    // Upload game_data JSON file to Storage and update Firestore
    public void UploadGameData(byte[] jsonData)
    {
        if (jsonData == null || jsonData.Length == 0)
        {
            Debug.LogError("jsonData is null or empty. Cannot upload.");
            return;
        }

        if (string.IsNullOrEmpty(clientId))
        {
            Debug.LogError("Cannot upload Game Data: clientId is null or empty.");
            return;
        }

        // Define the file path
        string filePath = $"game_data/{clientId}.json";
        StorageReference rootReference = storage.GetReferenceFromUrl("gs://xogo-test.firebasestorage.app");
        StorageReference storageRef = rootReference.Child(filePath);
        Debug.Log(storageRef.Bucket);
        Debug.Log($"Uploading file to path: {filePath}");
        Debug.Log($"jsonData length: {jsonData.Length}");

        // Upload the file
        storageRef.PutBytesAsync(jsonData).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                foreach (var e in task.Exception.InnerExceptions)
                {
                    Firebase.Storage.StorageException storageException = e as Firebase.Storage.StorageException;
                    if (storageException != null)
                    {
                        Debug.LogError($"Error Code: {storageException.ErrorCode}");
                        Debug.LogError($"HTTP Result Code: {storageException.HttpResultCode}");
                        Debug.LogError($"Exception Message: {storageException.Message}");
                    }
                }
                return;
            }

            if (task.IsCompleted)
            {
                Debug.Log("File uploaded successfully.");
                // Get the download URL
                storageRef.GetDownloadUrlAsync().ContinueWithOnMainThread(urlTask =>
                {
                    if (urlTask.IsCompleted)
                    {
                        string downloadUrl = urlTask.Result.ToString();
                        Debug.Log($"File uploaded successfully. Download URL: {downloadUrl}");

                        // Update Firestore with the new URL
                        DocumentReference docRef = db.Collection("client_accounts").Document(clientId);
                        Dictionary<string, object> updates = new Dictionary<string, object>
                    {
                        { "game_data", downloadUrl }
                    };
                        docRef.UpdateAsync(updates).ContinueWithOnMainThread(updateTask =>
                        {
                            if (updateTask.IsCompleted)
                            {
                                Debug.Log("Game Data URL updated successfully in Firestore.");
                            }
                            else
                            {
                                Debug.LogError("Failed to update Game Data URL in Firestore: " + updateTask.Exception);
                            }
                        });
                    }
                    else
                    {
                        Debug.LogError("Failed to get download URL: " + urlTask.Exception);
                    }
                });
            }
        });
    }


    // Upload aac_data JSON file to Storage and update Firestore
    public void UploadAACData(byte[] jsonData)
    {

        if (jsonData == null || jsonData.Length == 0)
        {
            Debug.LogError("jsonData is null or empty. Cannot upload.");
            return;
        }

        if (string.IsNullOrEmpty(clientId))
        {
            Debug.LogError("Cannot upload Game Data: clientId is null or empty.");
            return;
        }

        // Define the file path
        string filePath = $"aac_data/{clientId}.json";
        StorageReference rootReference = storage.GetReferenceFromUrl("gs://xogo-test.firebasestorage.app");
        StorageReference storageRef = rootReference.Child(filePath);
        Debug.Log(storageRef.Bucket);
        Debug.Log($"Uploading file to path: {filePath}");
        Debug.Log($"jsonData length: {jsonData.Length}");

        // Upload the file
        storageRef.PutBytesAsync(jsonData).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                foreach (var e in task.Exception.InnerExceptions)
                {
                    Firebase.Storage.StorageException storageException = e as Firebase.Storage.StorageException;
                    if (storageException != null)
                    {
                        Debug.LogError($"Error Code: {storageException.ErrorCode}");
                        Debug.LogError($"HTTP Result Code: {storageException.HttpResultCode}");
                        Debug.LogError($"Exception Message: {storageException.Message}");
                    }
                }
                return;
            }

            if (task.IsCompleted)
            {
                Debug.Log("File uploaded successfully.");
                // Get the download URL
                storageRef.GetDownloadUrlAsync().ContinueWithOnMainThread(urlTask =>
                {
                    if (urlTask.IsCompleted)
                    {
                        string downloadUrl = urlTask.Result.ToString();
                        Debug.Log($"File uploaded successfully. Download URL: {downloadUrl}");

                        // Update Firestore with the new URL
                        DocumentReference docRef = db.Collection("client_accounts").Document(clientId);
                        Dictionary<string, object> updates = new Dictionary<string, object>
                    {
                        { "aac_data", downloadUrl }
                    };
                        docRef.UpdateAsync(updates).ContinueWithOnMainThread(updateTask =>
                        {
                            if (updateTask.IsCompleted)
                            {
                                Debug.Log("Game Data URL updated successfully in Firestore.");
                            }
                            else
                            {
                                Debug.LogError("Failed to update Game Data URL in Firestore: " + updateTask.Exception);
                            }
                        });
                    }
                    else
                    {
                        Debug.LogError("Failed to get download URL: " + urlTask.Exception);
                    }
                });
            }
        });

    }

    // Download game_data JSON file from Storage
    public void DownloadGameData(Action<byte[]> onComplete)
    {

        if (string.IsNullOrEmpty(clientId))
        {
            Debug.LogError("Cannot download Game Data: clientId is null or empty.");
            return;
        }

        DocumentReference docRef = db.Collection("client_accounts").Document(clientId);
 
        docRef.GetSnapshotAsync().ContinueWithOnMainThread(async task =>
        {
           
            if (task.IsCompleted)
            {
               
                DocumentSnapshot snapshot = task.Result;
                if (snapshot.Exists)
                {
                 
                    if (snapshot.TryGetValue("game_data", out string gameDataUrl) && !string.IsNullOrEmpty(gameDataUrl))
                    {
                       
                        UnityWebRequest request = UnityWebRequest.Get(gameDataUrl);
                        var operation = request.SendWebRequest();
                        // Use the extension method here
                        while (!operation.isDone)
                        {
                            await Task.Yield(); // Await until the web request is done
                        }
                        if (request.result != UnityWebRequest.Result.Success)
                        {
                            Debug.LogError("Error downloading Game Data: " + request.error);
                            onComplete?.Invoke(null); // Pass null to indicate failure
                        }
                        else
                        {
                            // Pass the downloaded data as a byte array to the callback
                            byte[] fileData = request.downloadHandler.data;
                            Debug.Log("Game Data downloaded successfully.");
                            onComplete?.Invoke(fileData);
                        }
                    }
                    else
                    {
                        Debug.LogError("Game Data URL is missing or empty in Firestore.");
                        onComplete?.Invoke(null);
                    }
                }
                else
                {
                    Debug.LogError("Client document does not exist!");
                    onComplete?.Invoke(null);
                }
            }
            else
            {
                Debug.LogError("Failed to fetch client data: " + task.Exception);
                onComplete?.Invoke(null);
            }
            
        });
      
    }

    // Download aac_data JSON file from Storage
    public void DownloadAACData(Action<byte[]> onComplete)
    {
        if (string.IsNullOrEmpty(clientId))
        {
            Debug.LogError("Cannot download AAC Data: clientId is null or empty.");
            return;
        }

        DocumentReference docRef = db.Collection("client_accounts").Document(clientId);
        docRef.GetSnapshotAsync().ContinueWithOnMainThread(async task =>
        {
            Debug.Log("get snap shot");
            if (task.IsFaulted|| task.IsCanceled) {

                Debug.LogError("Failed to fetch client data: " + task.Exception);
               
            }
            if (task.IsCompleted)
            {
                DocumentSnapshot snapshot = task.Result;
                if (snapshot.Exists)
                {
                   if (snapshot.TryGetValue("aac_data", out string aacDataUrl) && !string.IsNullOrEmpty(aacDataUrl))
                    {
                        Debug.Log("download file");
                        UnityWebRequest request = UnityWebRequest.Get(aacDataUrl);
                        var operation = request.SendWebRequest();
                        // Use the extension method here
                        while (!operation.isDone)
                        {
                            await Task.Yield(); // Await until the web request is done
                        }
                        if (request.result != UnityWebRequest.Result.Success)
                        {
                            Debug.LogError("Error downloading AAC Data: " + request.error);
                            onComplete?.Invoke(null); // Pass null to indicate failure
                        }
                        else
                        {
                            // Pass the downloaded data as a byte array to the callback
                            byte[] fileData = request.downloadHandler.data;
                            Debug.Log("AAC Data downloaded successfully.");
                            onComplete?.Invoke(fileData);
                        }
                    }
                    else
                    {
                        Debug.LogError("AAC Data URL is missing or empty in Firestore.");
                        onComplete?.Invoke(null);
                    }
                }
                else
                {
                    Debug.LogError("Client document does not exist!");
                    onComplete?.Invoke(null);
                }
            }
            else
            {
                Debug.LogError("Failed to fetch client data: " + task.Exception);
                onComplete?.Invoke(null);
            }
        });
    }

    public void SelectGameData()
    {
        string localFilePath = Application.persistentDataPath + "/" + clientId + ".json";

        Debug.Log("Readlocal file");
        GameData localGameData = null;
        if (System.IO.File.Exists(localFilePath))
        {
            string localJson = System.IO.File.ReadAllText(localFilePath);
            localGameData = JsonUtility.FromJson<GameData>(localJson);
        }

        Debug.Log("Prepare downloading file");
        DownloadGameData(cloudData =>
        {
            Debug.Log("downloading file");
            GameData cloudGameData = null;
            if (cloudData != null)
            {
                string cloudJson = System.Text.Encoding.UTF8.GetString(cloudData);
                cloudGameData = JsonUtility.FromJson<GameData>(cloudJson);
            }

            if (cloudGameData == null && localGameData == null)
            {
                // Case 1：No file in both end, initialize one
                GameData newGameData = new GameData { SaveTime = DateTime.UtcNow.ToString("o")
          };
                SaveAndUploadGameData(localFilePath, newGameData);
                Debug.Log("Initialized a new GameData and uploaded it to the server.");
                GameManager.instance.gameData = newGameData;
            }
            else if (cloudGameData == null && localGameData != null)
            {
                // Case 2: cloudGameData is null
                SaveAndUploadGameData(localFilePath, localGameData);
                Debug.Log("Uploaded local GameData to the server.");
                GameManager.instance.gameData = localGameData;
            }
            else if (cloudGameData != null && localGameData == null)
            {
                // Case 3: localGamedata is null
                SaveAndUploadGameData(localFilePath, cloudGameData);
                Debug.Log("Downloaded cloud GameData and saved it locally.");
                GameManager.instance.gameData = cloudGameData;
            }
            else
            {
                // Case 4: Compare timestamp
                if (DateTime.Parse(localGameData.SaveTime) > DateTime.Parse(cloudGameData.SaveTime))
                {
                    //Local GameData is newer. Uploaded it to the server.
                    SaveGameDataLocally(localFilePath, cloudGameData);
                    Debug.Log("Local GameData is newer. Uploaded it to the server.");
                    GameManager.instance.gameData = localGameData;
                }
                else
                {
                    //Cloud GameData is newer. Saved it locally
                    SaveAndUploadGameData(localFilePath, localGameData);
                    Debug.Log("Cloud GameData is newer. Saved it locally.");
                    GameManager.instance.gameData = cloudGameData;
                }
            }
            Debug.Log("finish downloading file");

        });
    }


    public void SelectAACData()
    {
        string localFilePath = Application.persistentDataPath + "/" + clientId + "_aac.json";
        string defaultFilePath = System.IO.Path.Combine(Application.streamingAssetsPath, "defaultAacData.json");

        // Load local AACData if it exists
        AACData localAACData = null;
        if (System.IO.File.Exists(localFilePath))
        {
            string localJson = System.IO.File.ReadAllText(localFilePath);
            localAACData = JsonUtility.FromJson<AACData>(localJson);
        }

        Debug.Log("");
        DownloadAACData(cloudData =>
        {
            Debug.Log("Download cloud AACData and compare");
            AACData cloudAACData = null;
            if (cloudData != null)
            {
                string cloudJson = System.Text.Encoding.UTF8.GetString(cloudData);
                cloudAACData = JsonUtility.FromJson<AACData>(cloudJson);
            }

            if (cloudAACData == null && localAACData == null)
            {
                // Case 1: Both local and cloud AACData are missing, load from default file
                if (System.IO.File.Exists(defaultFilePath))
                {
                    string defaultJson = System.IO.File.ReadAllText(defaultFilePath);
                    AACData defaultAACData = JsonUtility.FromJson<AACData>(defaultJson);
                    defaultAACData.SaveTime = DateTime.UtcNow.ToString("o"); // Update save time
                    SaveAndUploadAACData(localFilePath, defaultAACData);
                    Debug.Log($"[{clientId}] Default AACData loaded from StreamingAssets and uploaded to the server.");
                    GameManager.instance.aacData = defaultAACData;
                }
                else
                {
                    Debug.LogError("Default AACData file not found in StreamingAssets.");
                    GameManager.instance.aacData = new AACData(); // Use an empty instance to avoid crashes
                }
            }
            else if (cloudAACData == null && localAACData != null)
            {
                // Case 2: Cloud AACData is missing, use and upload local AACData
                SaveAndUploadAACData(localFilePath, localAACData);
                Debug.Log($"[{clientId}] Uploaded local AACData to the server.");
                GameManager.instance.aacData = localAACData;
            }
            else if (cloudAACData != null && localAACData == null)
            {
                // Case 3: Local AACData is missing, use and save cloud AACData locally
                SaveAACDataLocally(localFilePath, cloudAACData);
                Debug.Log($"[{clientId}] Downloaded cloud AACData and saved it locally.");
                GameManager.instance.aacData = cloudAACData;
            }
            else
            {
                // Case 4: Both local and cloud AACData exist, compare SaveTime
                DateTime localTime = DateTime.MinValue;
                DateTime cloudTime = DateTime.MinValue;

                if (!DateTime.TryParse(localAACData.SaveTime, out localTime))
                {
                    Debug.LogError($"Failed to parse local SaveTime: {localAACData.SaveTime}");
                }

                if (!DateTime.TryParse(cloudAACData.SaveTime, out cloudTime))
                {
                    Debug.LogError($"Failed to parse cloud SaveTime: {cloudAACData.SaveTime}");
                }

                if (localTime > cloudTime)
                {
                    // Local AACData is newer, upload it to the server
                    SaveAndUploadAACData(localFilePath, localAACData);
                    Debug.Log($"[{clientId}] Local AACData is newer. Uploaded it to the server.");
                    GameManager.instance.aacData = localAACData;
                }
                else
                {
                    // Cloud AACData is newer, save it locally
                    SaveAACDataLocally(localFilePath, cloudAACData);
                    Debug.Log($"[{clientId}] Cloud AACData is newer. Saved it locally.");
                    GameManager.instance.aacData = cloudAACData;
                }
            }
        });
    }

    // Save AACData to local storage and upload to the cloud
    private void SaveAndUploadAACData(string filePath, AACData aacData)
    {
        SaveAACDataLocally(filePath, aacData);
        UploadAACData(Encoding.UTF8.GetBytes(JsonUtility.ToJson(aacData)));
    }

    // Save AACData to local storage
    private void SaveAACDataLocally(string filePath, AACData aacData)
    {
        try
        {
            string json = JsonUtility.ToJson(aacData, true);
            System.IO.File.WriteAllText(filePath, json);
            Debug.Log($"AACData saved locally at {filePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to save AACData locally: {e.Message}");
        }
    }

    private void SaveGameDataLocally(string filePath, GameData gameData)
    {
        try
        {
            string json = JsonUtility.ToJson(gameData, true);
            System.IO.File.WriteAllText(filePath, json);
            Debug.Log($"GameData saved locally at {filePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to save GameData locally: {e.Message}");
        }
    }
    private void SaveAndUploadGameData(string filePath, GameData gameData)
    {
        // Check if the gameData is null
        if (gameData == null)
        {
            Debug.LogError("GameData is null. Cannot save or upload.");
            return;
        }

        // Serialize GameData to JSON
        string json = JsonUtility.ToJson(gameData);
        if (string.IsNullOrEmpty(json))
        {
            Debug.LogError("Serialized JSON is empty. Cannot save or upload.");
            return;
        }

        Debug.Log($"Serialized JSON for GameData: {json}");

        // Save locally
        SaveGameDataLocally(filePath, gameData);

        // Convert JSON to byte array
        byte[] jsonData = Encoding.UTF8.GetBytes(json);
        if (jsonData.Length == 0)
        {
            Debug.LogError("Encoded jsonData is empty. Cannot upload.");
            return;
        }

        Debug.Log($"Uploading jsonData with length: {jsonData.Length}");

        // Upload to cloud
        UploadGameData(jsonData);
    }

    
   
}
#endif
