using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// VR/Flat/WebGL host for authenticated Worker sync. VR uses short-lived
/// per-Player device access tokens. WebGL uses the website HttpOnly cookie via a JS fetch
/// bridge and never reads tokens. Batches local Phase 1 files; never sends one
/// request per gameplay action.
/// </summary>
public class CloudSyncHost : MonoBehaviour
{
    public static CloudSyncHost Instance { get; private set; }

    private CloudSyncService _service;
    private ISaveStore _saves;
    private LocalAnalyticsStore _analytics;
    private CloudSyncAckStore _acks;
    private WebsiteSessionIdentity _websiteIdentity;
    private bool _flushRequested;
    private bool _flushing;
    private bool _webGlBootstrapping;
    private bool _vrIdentityBootstrapping;
    private bool _vrResolveRequested;

    public bool IsWebsiteSessionPending => _webGlBootstrapping;

    /// <summary>True while WebGL session or VR device Player hydration is in flight.</summary>
    public bool IsIdentityPending => _webGlBootstrapping || _vrIdentityBootstrapping;
    private float _retryDelay = CloudSyncSettings.InitialRetrySeconds;
    private float _periodic;
    private float _coalesceAt;
    private int _nextRequestId = 1;
    private readonly Dictionary<int, CloudSyncHttpResult> _webGlResults = new Dictionary<int, CloudSyncHttpResult>();

    public static CloudSyncHost Ensure(GameObject host)
    {
        if (Instance != null)
        {
            return Instance;
        }

        CloudSyncHost existing = host.GetComponent<CloudSyncHost>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        Instance = host.AddComponent<CloudSyncHost>();
        return Instance;
    }

    public void Configure(ISaveStore saves, LocalAnalyticsStore analytics, string persistentDirectory)
    {
        CloudSyncSettings.LoadBaseUrl(persistentDirectory);
        _saves = saves;
        _analytics = analytics;
        _acks = new CloudSyncAckStore(persistentDirectory);
        _service = new CloudSyncService(saves, analytics, _acks, null);
        _websiteIdentity = GameplayAnalytics.Identity as WebsiteSessionIdentity;
        GameplayAnalytics.RequestCloudFlush = RequestFlush;
        if (CloudSyncSettings.UsesBrowserSessionCookie)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            XogoRegisterPageLifecycle(gameObject.name);
#endif
            StartCoroutine(BootstrapWebsiteSession());
        }
        else
        {
            StartCoroutine(BootstrapVrPlayerId());
        }
    }

    /// <summary>The tab went to the background. It may never come back, so upload now.</summary>
    public void OnPageHidden()
    {
        GameplayAnalytics.PersistSave();
        RequestFlushImmediate();
    }

    /// <summary>
    /// The page is going away and coroutines will not run again, so this finishes the
    /// session and sends what it can in one request. Nothing is marked as uploaded, so
    /// the next visit sends it again and the Worker ignores what it already has.
    /// </summary>
    public void OnPageClosing()
    {
        GameplayAnalytics.OnWillLeaveScene();
        GameplayAnalytics.PersistSave();
#if UNITY_WEBGL && !UNITY_EDITOR
        string playerId = GameplayAnalytics.Identity != null ? GameplayAnalytics.Identity.PlayerId : null;
        if (_service == null || string.IsNullOrEmpty(playerId))
        {
            return;
        }

        CloudSyncPlan plan = _service.Peek(playerId);
        if (!plan.HasPending)
        {
            return;
        }

        string body = plan.ToJson(null);
        if (Encoding.UTF8.GetByteCount(body) <= CloudSyncSettings.MaxClosingRequestBytes)
        {
            XogoWorkerBeacon(CloudSyncSettings.SyncUrl, body);
        }
#endif
    }

    /// <summary>
    /// Clear the in-memory save before a headset switches Players.
    /// </summary>
    public void ClearVrIdentity()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        GameplayAnalytics.SetCurrentSave(null);
        GameManager.currentClientId = null;
#endif
    }

    public void ResolveVrIdentity()
    {
        if (CloudSyncSettings.UsesBrowserSessionCookie)
        {
            return;
        }

        if (_vrIdentityBootstrapping)
        {
            _vrResolveRequested = true;
            return;
        }

        StartCoroutine(BootstrapVrPlayerId());
    }

    /// <summary>
    /// VR offline: play from this headset's own copy of the selected Player's
    /// save. Only a save this headset has already synced with the server is
    /// used, never a blank one, so offline play can't replace server progress
    /// with an empty save. Sync catches up once the connection returns, and the
    /// server refuses a save older than its own (409).
    /// </summary>
    public bool UseOfflineSave(string playerId)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return false;
#else
        if (string.IsNullOrEmpty(playerId) || _saves == null || _acks == null ||
            DeviceAuthClient.Instance == null || DeviceAuthClient.Instance.SelectedPlayerId != playerId)
        {
            return false;
        }

        CloudSyncAck ack = _acks.Load(playerId);
        PlayerSave local = _saves.Load(playerId);
        if (ack == null || string.IsNullOrEmpty(ack.lastAckedSaveUpdatedAt) ||
            local == null || local.playerId != playerId)
        {
            return false;
        }

        GameplayAnalytics.SetCurrentSave(local);
        GameManager.instance?.ApplyPlayerSave(local);
        GameManager.currentClientId = playerId;
        DeviceAuthClient.Instance.MarkHydrated(playerId);
        Debug.Log("[CloudSync] Offline: playing from this headset's save for " + playerId);
        return true;
#endif
    }

    private void FinishVrIdentityBootstrap()
    {
        _vrIdentityBootstrapping = false;
        if (!_vrResolveRequested) return;
        _vrResolveRequested = false;
        StartCoroutine(BootstrapVrPlayerId());
    }

    /// <summary>
    /// VR: the selected Player's access token first hydrates the server save.
    /// Gameplay remains unauthenticated until that GET has succeeded, so a
    /// blank local save can never be uploaded over existing server progress.
    /// </summary>
    private IEnumerator BootstrapVrPlayerId()
    {
        if (_vrIdentityBootstrapping)
        {
            yield break;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        yield break;
#else
        if (GameplayAnalytics.IsAuthenticated)
        {
            yield break;
        }

        _vrIdentityBootstrapping = true;
        string requestedPlayerId = DeviceAuthClient.Instance != null
            ? DeviceAuthClient.Instance.SelectedPlayerId : "";
        if (string.IsNullOrEmpty(requestedPlayerId))
        {
            FinishVrIdentityBootstrap();
            yield break;
        }
        string token = null;
        yield return FetchDeviceAccessToken(value => token = value);
        if (string.IsNullOrEmpty(token) || DeviceAuthClient.Instance == null ||
            DeviceAuthClient.Instance.SelectedPlayerId != requestedPlayerId)
        {
            FinishVrIdentityBootstrap();
            yield break;
        }

        CloudSyncHttpResult http = null;
        yield return BearerRequest("GET", CloudSyncSettings.MeSaveUrl, token, result => http = result);
        if (http != null && http.statusCode == 401 &&
            DeviceAuthClient.Instance != null &&
            DeviceAuthClient.Instance.SelectedPlayerId == requestedPlayerId)
        {
            DeviceAuthClient.Instance.InvalidateAccessToken();
            string refreshed = null;
            yield return FetchDeviceAccessToken(value => refreshed = value);
            if (!string.IsNullOrEmpty(refreshed) &&
                DeviceAuthClient.Instance != null &&
                DeviceAuthClient.Instance.SelectedPlayerId == requestedPlayerId)
                yield return BearerRequest("GET", CloudSyncSettings.MeSaveUrl, refreshed, result => http = result);
        }
        if (http == null || http.networkError || http.statusCode != 200)
        {
            Debug.LogWarning("[CloudSync] VR identity resolve failed. http=" +
                             (http != null ? http.statusCode.ToString() : "none"));
            if (http != null && http.statusCode == 401)
                DeviceAuthClient.Instance?.InvalidateAccessToken();
            if (http != null && http.statusCode == 403)
                DeviceAuthClient.Instance?.RefreshPlayers();
            FinishVrIdentityBootstrap();
            yield break;
        }

        if (!WorkerMeSaveParser.TryParse(http.body, out string playerId, out PlayerSave serverSave, out bool hasSave) ||
            string.IsNullOrEmpty(playerId))
        {
            Debug.LogWarning("[CloudSync] VR identity response missing playerId.");
            FinishVrIdentityBootstrap();
            yield break;
        }

        if (DeviceAuthClient.Instance == null || DeviceAuthClient.Instance.SelectedPlayerId != requestedPlayerId ||
            playerId != requestedPlayerId ||
            (hasSave && serverSave == null) ||
            (hasSave && !string.IsNullOrEmpty(serverSave.playerId) && serverSave.playerId != playerId))
        {
            Debug.LogWarning("[CloudSync] VR save did not match the selected Player.");
            FinishVrIdentityBootstrap();
            yield break;
        }

        if (hasSave && serverSave != null)
        {
            GameplayAnalytics.SetCurrentSave(serverSave);
            _saves?.Save(serverSave);
            AckHydratedSave(playerId, serverSave.updatedAt);
            GameManager.instance?.ApplyPlayerSave(serverSave);
            Debug.Log("[CloudSync] Hydrated VR PlayerSave for " + playerId);
            ReportCloudState(http.statusCode, 0, playerId, true, serverSave.xogold);
        }
        else
        {
            // No server save exists. Retain unsynced local progress for this same
            // internal Player ID; never import a UID-keyed legacy save here.
            PlayerSave local = _saves?.Load(playerId) ?? PlayerSave.CreateNew(
                playerId, XogoPlatform.Current(), DateTime.UtcNow);
            GameplayAnalytics.SetCurrentSave(local);
            _saves?.Save(local);
            if (_acks != null)
            {
                CloudSyncAck ack = _acks.Load(playerId);
                ack.lastAckedSaveUpdatedAt = "";
                _acks.Save(playerId, ack);
            }
            GameManager.instance?.ApplyPlayerSave(local);
            ReportCloudState(http.statusCode, 0, playerId, false, local.xogold);
        }

        GameManager.currentClientId = playerId;
        DeviceAuthClient.Instance.MarkHydrated(playerId);
        FinishVrIdentityBootstrap();
        RequestFlushImmediate();
#endif
    }

    public void RequestFlush()
    {
        _flushRequested = true;
        _coalesceAt = Time.unscaledTime + CloudSyncSettings.CoalesceSeconds;
    }

    public void RequestFlushImmediate()
    {
        _flushRequested = true;
        _coalesceAt = Time.unscaledTime;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (GameplayAnalytics.RequestCloudFlush == RequestFlush)
        {
            GameplayAnalytics.RequestCloudFlush = null;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        _periodic += Time.unscaledDeltaTime;
        if (_periodic >= CloudSyncSettings.PeriodicFlushSeconds)
        {
            _periodic = 0f;
            RequestFlushImmediate();
        }

        if (_flushRequested && !_flushing && !IsIdentityPending && Time.unscaledTime >= _coalesceAt)
        {
            _flushRequested = false;
            StartCoroutine(FlushRoutine());
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ReportRuntimeHydration();
        if (!GameSceneCatalog.IsTrackedGameScene(scene.name))
        {
            RequestFlush();
        }
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            GameplayAnalytics.PersistSave();
            RequestFlushImmediate();
        }
    }

    private void OnApplicationQuit()
    {
        GameplayAnalytics.OnWillLeaveScene();
        RequestFlushImmediate();
    }

    private IEnumerator BootstrapWebsiteSession()
    {
        if (_webGlBootstrapping)
        {
            yield break;
        }

        _webGlBootstrapping = true;
        CloudSyncHttpResult http = null;
        yield return WorkerRequest("GET", CloudSyncSettings.MeSaveUrl, null, result => http = result);
        if (http == null || http.networkError || http.statusCode != 200)
        {
            Debug.LogWarning("[CloudSync] Website session GET /v1/me/save failed. http=" +
                             (http != null ? http.statusCode.ToString() : "none"));
            ReportCloudState(http != null ? http.statusCode : 0, 0, "", false, 0);
            _webGlBootstrapping = false;
            yield break;
        }

        if (!WorkerMeSaveParser.TryParse(http.body, out string playerId, out PlayerSave serverSave, out bool hasSave))
        {
            Debug.LogWarning("[CloudSync] GET /v1/me/save JSON missing playerId.");
            ReportCloudState(http.statusCode, 0, "", false, 0);
            _webGlBootstrapping = false;
            yield break;
        }

        if (_websiteIdentity != null)
        {
            _websiteIdentity.SetFromWorker(playerId);
        }

        GameManager.isGuestMode = false;
        GameManager.currentClientId = playerId;

        if (hasSave && serverSave != null)
        {
            GameplayAnalytics.SetCurrentSave(serverSave);
            _saves?.Save(serverSave);
            AckHydratedSave(playerId, serverSave.updatedAt);
            GameManager.instance?.ApplyPlayerSave(serverSave);
            Debug.Log("[CloudSync] Hydrated PlayerSave from Worker session for " + playerId);
            ReportCloudState(http.statusCode, 0, playerId, true, serverSave.xogold);
        }
        else
        {
            PlayerSave created = PersistenceBootstrap.LoadOrCreateCurrentSave();
            GameManager.instance?.ApplyPlayerSave(created);
            ReportCloudState(http.statusCode, 0, playerId, false, created != null ? created.xogold : 0);
        }

        _webGlBootstrapping = false;
        RequestFlushImmediate();
    }

    private void AckHydratedSave(string playerId, string updatedAt)
    {
        if (_acks == null || string.IsNullOrEmpty(playerId))
        {
            return;
        }

        CloudSyncAck ack = _acks.Load(playerId);
        ack.lastAckedSaveUpdatedAt = updatedAt ?? "";
        ack.hasUnresolvedSaveConflict = false;
        ack.conflictServerUpdatedAt = "";
        _acks.Save(playerId, ack);
    }

    private IEnumerator FlushRoutine()
    {
        if (!GameplayAnalytics.IsAuthenticated)
        {
            yield break;
        }

        string playerId = GameplayAnalytics.Identity.PlayerId;
        if (string.IsNullOrEmpty(playerId) || _service == null)
        {
            yield break;
        }

        CloudSyncPlan plan = _service.Peek(playerId);
        if (!plan.HasPending)
        {
            _retryDelay = CloudSyncSettings.InitialRetrySeconds;
            yield break;
        }

        _flushing = true;
        bool cookieSession = CloudSyncSettings.UsesBrowserSessionCookie;
        string token = null;
        if (!cookieSession)
        {
            yield return FetchDeviceAccessToken(value => token = value);
            if (string.IsNullOrEmpty(token))
            {
                _flushing = false;
                ScheduleRetry();
                yield break;
            }
        }

        int putStatus = 0;
        CloudSyncPlan syncPlan = plan;
        if (cookieSession && plan.Save != null)
        {
            CloudSyncHttpResult put = null;
            yield return WorkerRequest("PUT", CloudSyncSettings.SaveUrl, JsonUtility.ToJson(plan.Save), result => put = result);
            putStatus = put != null ? put.statusCode : 0;
            if (put != null && !put.networkError && (put.statusCode == 200))
            {
                AckHydratedSave(playerId, plan.Save.updatedAt);
                syncPlan = _service.Peek(playerId);
            }
            else if (put == null || put.networkError || (put.statusCode != 200 && put.statusCode != 409))
            {
                Debug.LogWarning("[CloudSync] PUT /v1/save failed; pending local data retained. http=" + putStatus);
                ReportCloudState(0, putStatus, playerId, plan.Save != null, plan.Save != null ? plan.Save.xogold : 0);
                _flushing = false;
                ScheduleRetry();
                yield break;
            }
            else if (put.statusCode == 409)
            {
                Debug.LogWarning("[CloudSync] PUT /v1/save conflict 409. Server save unchanged.");
                syncPlan = new CloudSyncPlan
                {
                    Save = null,
                    Sessions = plan.Sessions,
                    Events = plan.Events
                };
            }
        }

        if (!syncPlan.HasPending)
        {
            ReportCloudState(200, putStatus, playerId, true, GameplayAnalytics.CurrentSave != null ? GameplayAnalytics.CurrentSave.xogold : 0);
            _retryDelay = CloudSyncSettings.InitialRetrySeconds;
            _flushing = false;
            yield break;
        }

        CloudSyncHttpResult http = null;
        yield return PostSync(CloudSyncSettings.SyncUrl, token,
            syncPlan.ToJson(cookieSession ? null : playerId), result => http = result);

        var flush = new CloudSyncFlushResult { Attempted = true };
        if (http == null || http.networkError || (http.statusCode != 200 && http.statusCode != 409))
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (http != null && http.statusCode == 401)
                DeviceAuthClient.Instance?.InvalidateAccessToken();
            if (http != null && http.statusCode == 403)
                DeviceAuthClient.Instance?.RefreshPlayers();
#endif
            flush.NetworkError = http == null || http.networkError;
            flush.StatusCode = http != null ? http.statusCode : 0;
            Debug.LogWarning("[CloudSync] Flush failed; pending local data retained. " +
                             (http != null ? http.networkErrorMessage + " http=" + http.statusCode : "no response"));
            _flushing = false;
            ScheduleRetry();
            yield break;
        }

        _service.ApplyAck(playerId, syncPlan, http, flush);
        if (flush.SaveConflict)
        {
            Debug.LogWarning("[CloudSync] Save conflict 409. Server save unchanged. Sessions/events acked=" +
                             flush.SessionsAcked + "/" + flush.EventsAcked);
        }
        else
        {
            Debug.Log("[CloudSync] Flush ok sessions=" + flush.SessionsAcked + " events=" + flush.EventsAcked);
        }

        ReportCloudState(200, putStatus != 0 ? putStatus : http.statusCode, playerId, true,
            GameplayAnalytics.CurrentSave != null ? GameplayAnalytics.CurrentSave.xogold : 0);

        _retryDelay = CloudSyncSettings.InitialRetrySeconds;
        _flushing = false;

        CloudSyncPlan leftover = _service.Peek(playerId);
        if (leftover.HasPending && leftover.Save == null)
        {
            RequestFlush();
        }
        else if (leftover.Save != null && leftover.HasPending && flush.SaveConflict)
        {
            if (leftover.Sessions.Length > 0 || leftover.Events.Length > 0)
            {
                RequestFlush();
            }
        }
    }

    private void ScheduleRetry()
    {
        StartCoroutine(RetryAfter(_retryDelay));
        _retryDelay = Mathf.Min(_retryDelay * 2f, CloudSyncSettings.MaxRetrySeconds);
    }

    private IEnumerator RetryAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        RequestFlush();
    }

    private static IEnumerator FetchDeviceAccessToken(Action<string> done)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        done(null);
        yield break;
#else
        if (DeviceAuthClient.Instance == null) { done(null); yield break; }
        yield return DeviceAuthClient.Instance.GetAccessToken(done);
#endif
    }

    private IEnumerator PostSync(string url, string bearer, string json, Action<CloudSyncHttpResult> done)
    {
        if (CloudSyncSettings.UsesBrowserSessionCookie)
        {
            yield return WorkerRequest("POST", url, json, done);
            yield break;
        }

        var result = new CloudSyncHttpResult();
        using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json ?? "{}");
            req.uploadHandler = new UploadHandlerRaw(bytes);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(bearer))
            {
                req.SetRequestHeader("Authorization", "Bearer " + bearer);
            }

            req.timeout = 30;
            yield return req.SendWebRequest();

            result.body = req.downloadHandler != null ? req.downloadHandler.text : "";
            result.statusCode = (int)req.responseCode;
            if (req.result == UnityWebRequest.Result.ConnectionError ||
                req.result == UnityWebRequest.Result.DataProcessingError)
            {
                result.networkError = true;
                result.networkErrorMessage = req.error;
            }
        }

        done(result);
    }

    private IEnumerator WorkerRequest(string method, string url, string jsonBody, Action<CloudSyncHttpResult> done)
    {
        if (!CloudSyncSettings.UsesBrowserSessionCookie)
        {
            yield return UnityWorkerRequest(method, url, jsonBody, done);
            yield break;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        int id = _nextRequestId++;
        _webGlResults.Remove(id);
        XogoWorkerFetch(method, url, jsonBody ?? "", gameObject.name, id);
        float deadline = Time.unscaledTime + 30f;
        yield return new WaitUntil(() => _webGlResults.ContainsKey(id) || Time.unscaledTime >= deadline);
        if (_webGlResults.TryGetValue(id, out CloudSyncHttpResult result))
        {
            _webGlResults.Remove(id);
            done(result);
            yield break;
        }

        done(new CloudSyncHttpResult
        {
            networkError = true,
            networkErrorMessage = "timeout"
        });
#else
        yield return UnityWorkerRequest(method, url, jsonBody, done);
#endif
    }

    /// <summary>VR-only: a request carrying the selected Player's device access token.</summary>
    private static IEnumerator BearerRequest(string method, string url, string bearer, Action<CloudSyncHttpResult> done)
    {
        var result = new CloudSyncHttpResult();
        using (var req = new UnityWebRequest(url, method))
        {
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(bearer))
            {
                req.SetRequestHeader("Authorization", "Bearer " + bearer);
            }

            req.timeout = 30;
            yield return req.SendWebRequest();
            result.body = req.downloadHandler != null ? req.downloadHandler.text : "";
            result.statusCode = (int)req.responseCode;
            if (req.result == UnityWebRequest.Result.ConnectionError ||
                req.result == UnityWebRequest.Result.DataProcessingError)
            {
                result.networkError = true;
                result.networkErrorMessage = req.error;
            }
        }

        done(result);
    }

    private static IEnumerator UnityWorkerRequest(string method, string url, string jsonBody, Action<CloudSyncHttpResult> done)
    {
        var result = new CloudSyncHttpResult();
        using (var req = new UnityWebRequest(url, method))
        {
            if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) && jsonBody != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
                req.uploadHandler = new UploadHandlerRaw(bytes);
            }

            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 30;
            yield return req.SendWebRequest();
            result.body = req.downloadHandler != null ? req.downloadHandler.text : "";
            result.statusCode = (int)req.responseCode;
            if (req.result == UnityWebRequest.Result.ConnectionError ||
                req.result == UnityWebRequest.Result.DataProcessingError)
            {
                result.networkError = true;
                result.networkErrorMessage = req.error;
            }
        }

        done(result);
    }

    public void OnWebGlWorkerResponse(string json)
    {
        WebGlWorkerResponseDto dto = null;
        try
        {
            dto = JsonUtility.FromJson<WebGlWorkerResponseDto>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CloudSync] WebGL worker callback JSON failed: " + e.Message);
            return;
        }

        if (dto == null)
        {
            return;
        }

        _webGlResults[dto.id] = new CloudSyncHttpResult
        {
            statusCode = dto.status,
            body = dto.body ?? "",
            networkError = dto.networkError,
            networkErrorMessage = dto.message ?? ""
        };
    }

    private int _lastGetStatus;
    private int _lastPutStatus;
    private string _lastPlayerId = "";
    private bool _lastHasSave;
    private int _lastXogold;

    public void ReportRuntimeHydration()
    {
        ReportCloudState(_lastGetStatus, _lastPutStatus, _lastPlayerId, _lastHasSave, _lastXogold);
    }

    public void InjectMoveNext()
    {
        GameplayInput.Instance?.InjectMoveNext();
    }

    public void InjectConfirm()
    {
        GameplayInput.Instance?.InjectConfirm();
    }

    public void QueueSpaceDown()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Space));
        InputSystem.Update();
    }

    public void QueueSpaceUp()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        InputSystem.Update();
    }

    public void LeaveToMainMenu()
    {
        SceneTransationManager.Ensure().LoadSceneByName("Main Menu");
    }

    private void ReportCloudState(int getStatus, int putStatus, string playerId, bool hasSave, int xogold)
    {
        _lastGetStatus = getStatus;
        _lastPutStatus = putStatus;
        _lastPlayerId = playerId ?? "";
        _lastHasSave = hasSave;
        _lastXogold = xogold;

        GameManager gm = GameManager.instance;
        GameData data = gm != null ? gm.gameData : null;
        PlayerSave save = GameplayAnalytics.CurrentSave;
        int runtimeXogold = data != null ? data.Xogold : -1;
        int runtimeMash = data != null && data.MonsterMashData != null ? data.MonsterMashData.CurrentLevel : -1;
        int runtimeCafe = data != null && data.MusicCafeData != null ? data.MusicCafeData.CurrentLevel : -1;
        bool runtimeHydrated = save != null &&
                               data != null &&
                               save.xogold == runtimeXogold &&
                               save.games != null &&
                               save.games.monsterMash != null &&
                               save.games.monsterMash.currentLevel == runtimeMash;

        string itemName = GameManager.currentItem != null ? GameManager.currentItem.name : "";
        string monsterColor = "";
        if (GameManager.currentItem != null)
        {
            var color = GameManager.currentItem.GetComponent<Colors>();
            if (color != null)
            {
                monsterColor = color.MonsterColor ?? "";
            }
        }

        var state = new WebGlCloudStateDto
        {
            getStatus = getStatus,
            putStatus = putStatus,
            playerId = playerId ?? "",
            hasSave = hasSave,
            xogold = xogold,
            documentCookieReadable = false,
            scene = SceneManager.GetActiveScene().name ?? "",
            hostName = gameObject != null ? gameObject.name : "",
            persistenceConfigured = PersistenceBootstrap.IsConfigured,
            websiteSessionPending = _webGlBootstrapping,
            runtimeXogold = runtimeXogold,
            runtimeMashLevel = runtimeMash,
            runtimeCafeLevel = runtimeCafe,
            runtimeHydrated = runtimeHydrated,
            currentItem = itemName,
            currentMonsterColor = monsterColor,
            mashTarget = PotGameManager.Instance != null ? PotGameManager.Instance.targetResultColor ?? "" : "",
            mashResult = PotGameManager.Instance != null ? PotGameManager.Instance.currentResultColor ?? "" : "",
            mashFirstInPot = PotGameManager.isFirstInPot,
            mashSecondInPot = PotGameManager.isSecondInPot,
            mashSlots = DescribeMashSlots(),
            mashItemImage = DescribeMashItemImage(),
            gameManagerInstanceAlive = GameManager.instance != null,
            mashAwakeLastMarker = PotGameManager.MashAwakeLastMarker ?? "",
            mashAwakeException = PotGameManager.MashAwakeException ?? "",
            mashAwakeCompleted = PotGameManager.MashAwakeCompleted,
            mashLoadLevelEntered = PotGameManager.MashLoadLevelEntered,
            mashLoadLevelExited = PotGameManager.MashLoadLevelExited,
            mashAssignSlotsEntered = PotGameManager.MashAssignSlotsEntered,
            mashCopyValueEntered = PotGameManager.MashCopyValueEntered,
            mashSetUpButtonsEntered = PotGameManager.MashSetUpButtonsEntered,
            mashRecordLevelStartedEntered = PotGameManager.MashRecordLevelStartedEntered,
            mashStartTimerEntered = PotGameManager.MashStartTimerEntered
        };
#if UNITY_WEBGL && !UNITY_EDITOR
        XogoReportCloudState(JsonUtility.ToJson(state));
#else
        Debug.Log("[CloudSync] " + JsonUtility.ToJson(state));
#endif
    }

    private static string DescribeMashSlots()
    {
        PotGameManager mash = PotGameManager.Instance;
        if (mash == null)
        {
            return "";
        }
        return DescribeSlot(mash.Slot1) + ";" + DescribeSlot(mash.Slot2) + ";"
            + DescribeSlot(mash.Slot3) + ";" + DescribeSlot(mash.Slot4);
    }

    private static string DescribeSlot(Colors slot)
    {
        if (slot == null)
        {
            return "null";
        }
        SpriteRenderer renderer = slot.GetComponent<SpriteRenderer>();
        string item = slot.itemSprite != null ? slot.itemSprite.name : "null";
        string shown = renderer != null && renderer.sprite != null ? renderer.sprite.name : "null";
        bool enabled = renderer != null && renderer.enabled;
        return slot.name + "," + slot.MonsterColor + "," + item + "," + shown + "," + enabled;
    }

    private static string DescribeMashItemImage()
    {
        PotGameManager mash = PotGameManager.Instance;
        if (mash == null || mash.InfoPanel == null)
        {
            return "";
        }
        InfoPanelUpdate panel = mash.InfoPanel.GetComponent<InfoPanelUpdate>();
        if (panel == null || panel.itemImage == null || panel.itemImage.sprite == null)
        {
            return "null";
        }
        return panel.itemImage.sprite.name;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void XogoWorkerFetch(string method, string url, string body, string objectName, int requestId);

    [DllImport("__Internal")]
    private static extern void XogoReportCloudState(string json);

    [DllImport("__Internal")]
    private static extern void XogoRegisterPageLifecycle(string objectName);

    [DllImport("__Internal")]
    private static extern void XogoWorkerBeacon(string url, string body);
#endif

    [Serializable]
    private class WebGlWorkerResponseDto
    {
        public int id;
        public int status;
        public string body;
        public bool networkError;
        public string message;
    }

    [Serializable]
    private class WebGlCloudStateDto
    {
        public int getStatus;
        public int putStatus;
        public string playerId;
        public bool hasSave;
        public int xogold;
        public bool documentCookieReadable;
        public string scene;
        public string hostName;
        public bool persistenceConfigured;
        public bool websiteSessionPending;
        public int runtimeXogold;
        public int runtimeMashLevel;
        public int runtimeCafeLevel;
        public bool runtimeHydrated;
        public string currentItem;
        public string currentMonsterColor;
        public string mashTarget;
        public string mashResult;
        public bool mashFirstInPot;
        public bool mashSecondInPot;
        public string mashSlots;
        public string mashItemImage;
        public bool gameManagerInstanceAlive;
        public string mashAwakeLastMarker;
        public string mashAwakeException;
        public bool mashAwakeCompleted;
        public bool mashLoadLevelEntered;
        public bool mashLoadLevelExited;
        public bool mashAssignSlotsEntered;
        public bool mashCopyValueEntered;
        public bool mashSetUpButtonsEntered;
        public bool mashRecordLevelStartedEntered;
        public bool mashStartTimerEntered;
    }
}
