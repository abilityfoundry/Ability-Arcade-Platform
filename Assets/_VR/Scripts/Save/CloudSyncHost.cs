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
/// VR/Flat/WebGL host for authenticated Worker sync. VR uses Firebase ID tokens
/// as Bearer auth. WebGL uses the website HttpOnly session cookie via a JS fetch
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

    public bool IsWebsiteSessionPending => _webGlBootstrapping;

    /// <summary>True while WebGL session or VR Firebase→playerId resolve is in flight.</summary>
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
            StartCoroutine(BootstrapWebsiteSession());
        }
        else
        {
            StartCoroutine(BootstrapVrPlayerId());
        }
    }

    /// <summary>
    /// (Re)resolve the VR player's internal playerId and hydrate their save from
    /// the Worker. Call again after a fresh sign-in — <see cref="Configure"/> only
    /// runs once per app session and usually fires before the player has signed
    /// in, so a login completing later needs its own trigger. Safe to call
    /// repeatedly: no-ops while a resolve is already in flight or already
    /// resolved for the current identity.
    /// </summary>
    /// <summary>
    /// Call on VR sign-out, before signing in as a different account. Without
    /// this, <see cref="FirebasePlayerIdentity.PlayerId"/> keeps returning the
    /// previous account's resolved id — since <see cref="FirebasePlayerIdentity.IsAuthenticated"/>
    /// only checks that *a* Firebase user is signed in and that some id was
    /// resolved, the next account to sign in would inherit the previous
    /// account's saves/sessions instead of resolving its own.
    /// </summary>
    public void ClearVrIdentity()
    {
        if (GameplayAnalytics.Identity is FirebasePlayerIdentity firebaseIdentity)
        {
            firebaseIdentity.ClearResolvedPlayerId();
        }
    }

    public void ResolveVrIdentity()
    {
        if (CloudSyncSettings.UsesBrowserSessionCookie)
        {
            return;
        }

        StartCoroutine(BootstrapVrPlayerId());
    }

    /// <summary>
    /// VR: authenticate with the Firebase ID token as a Bearer token against
    /// GET /v1/me/save. The Worker resolves/creates the internal playerId as a
    /// side effect of any authenticated request, so this single call both
    /// learns the internal id and hydrates the player's existing save (if any)
    /// in the same round trip — mirrors <see cref="BootstrapWebsiteSession"/>'s
    /// cookie-based flow. Hydrating from the server (rather than only looking
    /// locally) matters here: once the internal id differs from the Firebase
    /// UID, a returning player's on-disk files are keyed by the old id and
    /// would otherwise look empty, and saving that "empty" state back to the
    /// server would overwrite their real save.
    /// </summary>
    private IEnumerator BootstrapVrPlayerId()
    {
        if (_vrIdentityBootstrapping)
        {
            yield break;
        }

        if (GameplayAnalytics.Identity is FirebasePlayerIdentity current &&
            !string.IsNullOrEmpty(current.PlayerId))
        {
            yield break;
        }

        _vrIdentityBootstrapping = true;
        string token = null;
        yield return FetchFirebaseIdToken(value => token = value);
        if (string.IsNullOrEmpty(token))
        {
            _vrIdentityBootstrapping = false;
            yield break;
        }

        CloudSyncHttpResult http = null;
        yield return BearerRequest("GET", CloudSyncSettings.MeSaveUrl, token, result => http = result);
        if (http == null || http.networkError || http.statusCode != 200)
        {
            Debug.LogWarning("[CloudSync] VR identity resolve failed. http=" +
                             (http != null ? http.statusCode.ToString() : "none"));
            _vrIdentityBootstrapping = false;
            yield break;
        }

        if (!WorkerMeSaveParser.TryParse(http.body, out string playerId, out PlayerSave serverSave, out bool hasSave) ||
            string.IsNullOrEmpty(playerId))
        {
            Debug.LogWarning("[CloudSync] VR identity response missing playerId.");
            _vrIdentityBootstrapping = false;
            yield break;
        }

        if (GameplayAnalytics.Identity is FirebasePlayerIdentity firebaseIdentity)
        {
            firebaseIdentity.SetResolvedPlayerId(playerId);
        }

        GameManager.currentClientId = playerId;

        if (hasSave && serverSave != null)
        {
            GameplayAnalytics.SetCurrentSave(serverSave);
            _saves?.Save(serverSave);
            AckHydratedSave(playerId, serverSave.updatedAt);
            GameManager.instance?.ApplyPlayerSave(serverSave);
            Debug.Log("[CloudSync] Hydrated VR PlayerSave from Worker session for " + playerId);
            ReportCloudState(http.statusCode, 0, playerId, true, serverSave.xogold);
        }
        else
        {
            PlayerSave created = PersistenceBootstrap.LoadOrCreateCurrentSave();
            GameManager.instance?.ApplyPlayerSave(created);
            ReportCloudState(http.statusCode, 0, playerId, false, created != null ? created.xogold : 0);
        }

        _vrIdentityBootstrapping = false;
        RequestFlushImmediate();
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
            yield return FetchFirebaseIdToken(value => token = value);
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
        yield return PostSync(CloudSyncSettings.SyncUrl, token, syncPlan.ToJson(), result => http = result);

        var flush = new CloudSyncFlushResult { Attempted = true };
        if (http == null || http.networkError || (http.statusCode != 200 && http.statusCode != 409))
        {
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

    private static IEnumerator FetchFirebaseIdToken(Action<string> done)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        done(null);
        yield break;
#else
        Firebase.Auth.FirebaseUser user = null;
        bool lookupFailed = false;
        string lookupError = null;
        try
        {
            if (Firebase.Auth.FirebaseAuth.DefaultInstance != null)
            {
                user = Firebase.Auth.FirebaseAuth.DefaultInstance.CurrentUser;
            }
        }
        catch (Exception e)
        {
            lookupFailed = true;
            lookupError = e.Message;
        }

        if (lookupFailed)
        {
            Debug.LogWarning("[CloudSync] Firebase auth unavailable: " + lookupError);
            done(null);
            yield break;
        }

        if (user == null)
        {
            done(null);
            yield break;
        }

        System.Threading.Tasks.Task<string> task = user.TokenAsync(false);
        yield return new WaitUntil(() => task.IsCompleted);
        if (task.IsFaulted || task.IsCanceled || string.IsNullOrEmpty(task.Result))
        {
            if (task.IsFaulted)
            {
                Debug.LogWarning("[CloudSync] TokenAsync failed: " + task.Exception?.Message);
            }

            done(null);
            yield break;
        }

        done(task.Result);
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

    /// <summary>VR-only: a request carrying the Firebase ID token as a Bearer header (no cookie transport).</summary>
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
