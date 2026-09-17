#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using System.Threading.Tasks;
using System.Collections.Generic;
using Firebase.Functions;

public class FirestoreService : MonoBehaviour
{
    private FirebaseAuth auth;
    public static FirestoreService Instance;
    private FirebaseFirestore db;
    private CollectionReference tasksCollection;
    public string categoryExample, taskExample, notesExample;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            // Initialize Firebase Auth and Firestore instances
            auth = FirebaseAuth.DefaultInstance;
            db = FirebaseFirestore.DefaultInstance;

            // Get a reference to the 'tasks' collection
            tasksCollection = db.Collection("tasks");

        }
        else
        {
            Destroy(gameObject);
        }
      
    }


     /// <summary>
    /// Fetches the client data from Firestore.
    /// </summary>
    /// <param name="clientId">The client's UID.</param>
    /// <returns>A Task containing a Dictionary of the client's data.</returns>
    public Task<Dictionary<string, object>> GetClientData(string clientId)
    {
        DocumentReference docRef = db.Collection("client_accounts").Document(clientId);

        return docRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted)
            {
                DocumentSnapshot snapshot = task.Result;

                if (snapshot.Exists)
                {
                    Dictionary<string, object> clientData = snapshot.ToDictionary();
                    return clientData;
                }
                else
                {
                    Debug.LogWarning($"Client document with ID {clientId} does not exist.");
                    return null;
                }
            }
            else
            {
                Debug.LogError("Error getting client data: " + task.Exception);
                return null;
            }
        });
    }

    /// <summary>
    /// Adds a task for a specific client to the Firestore database.
    /// </summary>
    /// <param name="clientId">The UID of the client.</param>
    /// <param name="category">The category of the task.</param>
    /// <param name="taskDescription">The description of the task.</param>
    /// <param name="notes">Additional notes for the task.</param>
    public Task AddTaskForClient(string clientId, string category, string taskDescription, string notes)
    {
        // Create a new document in the 'tasks' collection
        DocumentReference newTaskRef = tasksCollection.Document();

        // Prepare the task data
        Dictionary<string, object> taskData = new Dictionary<string, object>
        {
            { "category", category },
            { "task", taskDescription },
            { "notes", notes },
            { "completed", false },
            { "timestamp", FieldValue.ServerTimestamp }, // Use server timestamp
            { "uid", clientId } // Associate the task with the clientId
        };

        // Add the task data to Firestore
        return newTaskRef.SetAsync(taskData).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompletedSuccessfully)
            {
                Debug.Log("Task added successfully.");
            }
            else
            {
                Debug.LogError("Error adding task: " + task.Exception);
            }
        });
    }

    /// <summary>
    /// Example function to create a task for the currently signed-in user.
    /// </summary>
    /// <param name="category">The category of the task.</param>
    /// <param name="taskDescription">The description of the task.</param>
    /// <param name="notes">Additional notes for the task.</param>
    public void CreateTaskForCurrentUserWithExample()
    {
        FirebaseUser user = auth.CurrentUser;
        if (user != null)
        {
            string clientId = user.UserId;
            AddTaskForClient(clientId, categoryExample, taskExample, notesExample);
        }
        else
        {
            Debug.LogError("No user is currently signed in.");
        }
    }
    public string GetClientId()
    {
        // For example, use the current user's ID
        FirebaseUser user = auth.CurrentUser;
        if (user != null)
        {
            return user.UserId;
        }
        else
        {
            Debug.LogError("No user is currently signed in.");
            return null;
        }
    }
}
#endif
