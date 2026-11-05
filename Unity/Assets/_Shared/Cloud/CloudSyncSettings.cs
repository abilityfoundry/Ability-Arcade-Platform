using System;
using UnityEngine;

public static class CloudSyncSettings
{
    public const string DefaultBaseUrl = "https://abilityarcade.com";
    public const int MaxSessionsPerSync = 50;
    public const int MaxEventsPerSync = 200;
    /// <summary>Browsers cap a request that outlives its page at 64 KiB.</summary>
    public const int MaxClosingRequestBytes = 60 * 1024;
    public const float PeriodicFlushSeconds = 60f;
    public const float CoalesceSeconds = 2f;
    public const float InitialRetrySeconds = 5f;
    public const float MaxRetrySeconds = 120f;

    public static string BaseUrl { get; set; } = ResolveDefaultBaseUrl();

    // WebGL is served by the site Worker, which forwards /v1/* to the API on the
    // same origin. Calling that origin keeps the HttpOnly session cookie first-party;
    // calling workers.dev directly would make it third-party and browsers drop it.
    static string ResolveDefaultBaseUrl()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out Uri page)
            && (page.Scheme == Uri.UriSchemeHttps || page.Scheme == Uri.UriSchemeHttp))
        {
            return page.GetLeftPart(UriPartial.Authority);
        }
#endif
        return DefaultBaseUrl;
    }

    public static string LoadBaseUrl(string persistentDirectory)
    {
        if (string.IsNullOrEmpty(persistentDirectory))
        {
            return BaseUrl;
        }

        string path = System.IO.Path.Combine(persistentDirectory, "cloudsync.url.txt");
        if (!System.IO.File.Exists(path))
        {
            return BaseUrl;
        }

        try
        {
            string url = System.IO.File.ReadAllText(path).Trim();
            if (!string.IsNullOrEmpty(url))
            {
                BaseUrl = url.TrimEnd('/');
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CloudSync] Failed to read cloudsync.url.txt: " + e.Message);
        }

        return BaseUrl;
    }

    public static string SyncUrl => BaseUrl.TrimEnd('/') + "/v1/sync";
    public static string SaveUrl => BaseUrl.TrimEnd('/') + "/v1/save";
    public static string MeSaveUrl => BaseUrl.TrimEnd('/') + "/v1/me/save";

    public static bool UsesBrowserSessionCookie
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }
}

[Serializable]
public class CloudSyncAck
{
    public string[] ackedEventIds = new string[0];
    public CloudSyncSessionAck[] sessions = new CloudSyncSessionAck[0];
    public string lastAckedSaveUpdatedAt = "";
    public bool hasUnresolvedSaveConflict;
    public string conflictServerUpdatedAt = "";
}

[Serializable]
public class CloudSyncSessionAck
{
    public string sessionId = "";
    public string fingerprint = "";
}

[Serializable]
public class CloudSyncSaveResult
{
    public string status = "";
    public string error = "";
    public string serverUpdatedAt = "";
    public PlayerSave serverSave;
}

[Serializable]
public class CloudSyncItemResult
{
    public string sessionId = "";
    public string eventId = "";
    public string status = "";
    public string error = "";
}

[Serializable]
public class CloudSyncResponse
{
    public CloudSyncSaveResult save;
    public CloudSyncItemResult[] sessions = new CloudSyncItemResult[0];
    public CloudSyncItemResult[] events = new CloudSyncItemResult[0];
}

public sealed class CloudSyncHttpResult
{
    public int statusCode;
    public string body = "";
    public bool networkError;
    public string networkErrorMessage = "";
}

public interface ICloudSyncTransport
{
    CloudSyncHttpResult PostJson(string url, string bearerToken, string jsonBody);
}

public sealed class CloudSyncFlushResult
{
    public bool Attempted;
    public bool NetworkError;
    public int StatusCode;
    public bool SaveConflict;
    public int SessionsAcked;
    public int EventsAcked;
    public string Message = "";
}
