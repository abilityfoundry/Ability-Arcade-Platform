using UnityEngine;

/// <summary>
/// Legacy Firestore session writer. Phase 1 stopped using this as a data source.
/// Accuracy helper is kept for any leftover UI math.
/// </summary>
public static class SessionLogger
{
    public static void LogSession(System.Collections.Generic.Dictionary<string, object> sessionData, string sessionId = null)
    {
        // Intentionally empty. Gameplay events go through GameplayAnalytics.
    }

    public static float Accuracy(int successes, int attempts)
    {
        if (attempts <= 0)
        {
            return 0f;
        }

        return Mathf.Clamp01((float)successes / attempts);
    }
}
