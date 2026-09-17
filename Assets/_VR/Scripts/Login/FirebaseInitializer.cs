#if !UNITY_WEBGL || UNITY_EDITOR
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Firestore;
using UnityEngine;

public class FirebaseInitializer : MonoBehaviour
{
    FirebaseAuth auth;
    FirebaseFirestore db;



    void Start()
    {
        // Check and initialize Firebase
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            FirebaseApp app = FirebaseApp.DefaultInstance;
            // Firebase Authentication
            auth = FirebaseAuth.DefaultInstance;
            // Firebase Firestore
            db = FirebaseFirestore.DefaultInstance;
            var dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                // Firebase is ready to use
                Debug.Log("Firebase has been initialized successfully.");
            }
            else
            {
                Debug.LogError($"Could not resolve all Firebase dependencies: {dependencyStatus}");
            }

        });
    }
}
#endif
