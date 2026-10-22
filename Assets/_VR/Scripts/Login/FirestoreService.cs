#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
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
        string token = null;
        yield return DeviceAuthClient.Instance.GetAccessToken(value => token = value);
        if (string.IsNullOrEmpty(token))
        {
            completion.SetException(new InvalidOperationException("Headset access expired. Reconnect and retry."));
            yield break;
        }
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
        using (var request = new UnityWebRequest(CloudSyncSettings.BaseUrl.TrimEnd('/') + "/v1/me/tasks", "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.timeout = 30;
            yield return request.SendWebRequest();
            if (request.responseCode == 200 || request.responseCode == 201)
                completion.SetResult(true);
            else
                completion.SetException(new InvalidOperationException("Could not send request. Please try again."));
        }
    }

    public void CreateTaskForCurrentUserWithExample()
    {
        _ = AddTaskForClient(GetClientId(), categoryExample, taskExample, notesExample);
    }
}
#endif
