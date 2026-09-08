using UnityEngine;
using Firebase.Auth;
using Firebase.Firestore;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Utility class to log individual gameplay sessions to Firestore under /users/{userId}/sessions/{sessionId}
/// </summary>
public static class SessionLogger
{
    /// <summary>
    /// Logs a session document to Firestore
    /// </summary>
    /// <param name="sessionData">A dictionary of key-value pairs representing session metrics</param>
    /// <param name="sessionId">Optional session ID, if null a GUID will be generated</param>
    public static async void LogSession(Dictionary<string, object> sessionData, string sessionId = null)
    {
        FirebaseAuth auth = FirebaseAuth.DefaultInstance;
        FirebaseFirestore db = FirebaseFirestore.DefaultInstance;

        var user = auth.CurrentUser;
        if (user == null)
        {
            Debug.LogWarning("[SessionLogger] No authenticated user. Session not logged.");
            return;
        }

        string userId = user.UserId;
        sessionId ??= Guid.NewGuid().ToString();

        DocumentReference docRef = db
            .Collection("users")
            .Document(userId)
            .Collection("sessions")
            .Document(sessionId);

        // Add timestamp automatically
        sessionData["timestamp"] = Timestamp.GetCurrentTimestamp();

        try
        {
            await docRef.SetAsync(sessionData);
            Debug.Log($"[SessionLogger] Logged session: {sessionId}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SessionLogger] Failed to log session: {ex.Message}");
        }
    }

    /// <summary>
    /// Success rate in the 0..1 range, or 0 when the player made no attempts.
    /// Each game used to inline its own divide-by-zero guard for this.
    /// </summary>
    public static float Accuracy(int successes, int attempts)
    {
        if (attempts <= 0)
        {
            return 0f;
        }

        return Mathf.Clamp01((float)successes / attempts);
    }
}
