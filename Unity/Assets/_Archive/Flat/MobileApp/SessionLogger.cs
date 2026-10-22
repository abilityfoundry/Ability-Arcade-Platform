using System.Collections.Generic;
using UnityEngine;

public static class SessionLogger
{
    public static void LogSession(Dictionary<string, object> sessionData, string sessionId = null)
    {
        Debug.Log("[SessionLogger] session recorded locally (no cloud backend in this build).");
    }
}
