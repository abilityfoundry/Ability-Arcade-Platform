#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Legacy scene component. AAC requests now go to the Player's Worker task API.</summary>
public class FirestoreService : MonoBehaviour
{
    [Serializable] private sealed class TaskBody
    {
        public string taskId, playerId, category, text, details;
        // Already given to the caretaker's app on the local network: the
        // server records it without notifying again.
        public bool deliveredLocally;
    }

    public static FirestoreService Instance;
    public string categoryExample, taskExample, notesExample;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }
    private void OnDestroy() { if (Instance == this) Instance = null; }

    public string GetClientId()
    {
        return DeviceAuthClient.Instance != null ? DeviceAuthClient.Instance.SelectedPlayerId : "";
    }

    public Task AddTaskForClient(string clientId, string category, string taskDescription, string notes,
        string taskId = null)
    {
        var completion = new TaskCompletionSource<bool>();
        if (DeviceAuthClient.Instance == null || !DeviceAuthClient.Instance.IsPlayerReady ||
            string.IsNullOrEmpty(clientId) || clientId != GetClientId() ||
            string.IsNullOrWhiteSpace(taskDescription))
        {
            completion.SetException(new InvalidOperationException("Select a Player before sending a request."));
            return completion.Task;
        }
        StartCoroutine(SendTask(clientId, category, taskDescription, notes,
            string.IsNullOrEmpty(taskId) ? Guid.NewGuid().ToString("D") : taskId, completion));
        return completion.Task;
    }

    private IEnumerator SendTask(string playerId, string category, string description, string notes, string taskId,
        TaskCompletionSource<bool> completion)
    {
        string mapped = category == "food_and_drink" || category == "personal_care" ? category : "other";
        string details = mapped == "other" && !string.IsNullOrWhiteSpace(category)
            ? category + (string.IsNullOrWhiteSpace(notes) ? "" : ": " + notes)
            : notes;
        var body = new TaskBody
        {
            taskId = taskId,
            playerId = playerId,
            category = mapped,
            text = description.Trim().Substring(0, Math.Min(200, description.Trim().Length)),
            details = (details ?? "").Substring(0, Math.Min(500, (details ?? "").Length))
        };

        Outcome outcome = Outcome.Retry;
        yield return Upload(body, result => outcome = result);
        if (outcome == Outcome.Sent)
        {
            completion.SetResult(true);
            yield break;
        }
        if (outcome == Outcome.Refused)
        {
            completion.SetException(new InvalidOperationException("Could not send request. Please try again."));
            yield break;
        }

        // The server is out of reach: hand it to the caretaker's app on this
        // network, and upload it later under the same id.
        bool acked = false;
        TCPServer local = TCPServer.Instance;
        if (local != null && local.SendAacRequest(ToLocal(body), () => acked = true))
        {
            float deadline = Time.unscaledTime + LocalAckSeconds;
            while (!acked && Time.unscaledTime < deadline) yield return null;
            if (!acked) local.ForgetAacRequest(body.taskId);
        }
        if (!acked)
        {
            completion.SetException(new InvalidOperationException("Could not send request. Please try again."));
            yield break;
        }
        body.deliveredLocally = true;
        _pending.Add(body);
        SavePending();
        completion.SetResult(true);
    }

    private enum Outcome { Sent, Refused, Retry }

    /// <summary>How long the app has to say it stored a request sent over the local network.</summary>
    private const float LocalAckSeconds = 5f;

    /// <summary>How often requests delivered only locally are offered to the server again.</summary>
    private const float PendingRetrySeconds = 60f;

    /// <summary>
    /// POST /v1/me/tasks. Sent: stored (again, for a retried id). Refused: the
    /// server answered and won't take it. Retry: no answer, or one that may
    /// change (no access token, 401, 5xx).
    /// </summary>
    private IEnumerator Upload(TaskBody body, Action<Outcome> done)
    {
        string token = null;
        if (DeviceAuthClient.Instance != null && DeviceAuthClient.Instance.SelectedPlayerId == body.playerId)
            yield return DeviceAuthClient.Instance.GetAccessToken(value => token = value);
        if (string.IsNullOrEmpty(token))
        {
            done(Outcome.Retry);
            yield break;
        }
        using (var request = new UnityWebRequest(CloudSyncSettings.BaseUrl.TrimEnd('/') + "/v1/me/tasks", "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.timeout = 30;
            yield return request.SendWebRequest();
            long code = request.responseCode;
            if (code == 200 || code == 201) done(Outcome.Sent);
            else if (code == 0 || code == 401 || code == 429 || code >= 500) done(Outcome.Retry);
            else done(Outcome.Refused);
        }
    }

    private static LocalAacRequest ToLocal(TaskBody body)
    {
        string name = "";
        if (DeviceAuthClient.Instance != null)
        {
            UserAccount player = DeviceAuthClient.Instance.Players.Find(p => p.playerId == body.playerId);
            name = player != null ? player.displayName ?? "" : "";
        }
        return new LocalAacRequest
        {
            taskId = body.taskId,
            playerId = body.playerId,
            playerName = name,
            category = body.category,
            text = body.text,
            details = body.details,
            createdAt = XogoTime.ToIso(DateTime.UtcNow)
        };
    }

    // Requests the caretaker's app has, that the server doesn't yet.
    [Serializable] private sealed class PendingStore { public List<TaskBody> tasks = new List<TaskBody>(); }
    private List<TaskBody> _pending = new List<TaskBody>();
    private bool _uploadingPending;
    private string PendingPath => Path.Combine(Application.persistentDataPath, "pending-aac-requests.json");

    private void Start()
    {
        try
        {
            if (File.Exists(PendingPath))
                _pending = JsonUtility.FromJson<PendingStore>(File.ReadAllText(PendingPath))?.tasks ?? new List<TaskBody>();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AAC] Could not read requests waiting for the server: " + e.Message);
        }
        StartCoroutine(RetryPending());
    }

    private void SavePending()
    {
        try
        {
            File.WriteAllText(PendingPath, JsonUtility.ToJson(new PendingStore { tasks = _pending }));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AAC] Could not save requests waiting for the server: " + e.Message);
        }
    }

    private IEnumerator RetryPending()
    {
        var wait = new WaitForSecondsRealtime(PendingRetrySeconds);
        while (true)
        {
            yield return wait;
            if (_uploadingPending || _pending.Count == 0) continue;
            _uploadingPending = true;
            foreach (TaskBody body in _pending.ToArray())
            {
                // Each goes up as its own Player, once the headset plays as them again.
                if (DeviceAuthClient.Instance == null || DeviceAuthClient.Instance.SelectedPlayerId != body.playerId)
                    continue;
                Outcome outcome = Outcome.Retry;
                yield return Upload(body, result => outcome = result);
                if (outcome == Outcome.Retry) break;
                if (outcome == Outcome.Refused)
                    Debug.LogWarning("[AAC] The server refused a request the app already has: " + body.taskId);
                _pending.Remove(body);
                SavePending();
            }
            _uploadingPending = false;
        }
    }

    public void CreateTaskForCurrentUserWithExample()
    {
        _ = AddTaskForClient(GetClientId(), categoryExample, taskExample, notesExample);
    }
}
#endif
