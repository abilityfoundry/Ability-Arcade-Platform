#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Headset-only device-code sign-in. The website approves the code; this client
/// holds revocable device credentials and gets short-lived Player access tokens.
/// A headset may hold several links, one per approval (its own Player, a clinic's
/// Caretaker, a second Player): the Player list is everyone any link may act as.
/// It never signs in as a Firebase user or accepts a client-chosen business ID.
/// </summary>
public sealed class DeviceAuthClient : MonoBehaviour
{
    [Serializable] private sealed class Authorization
    {
        public string deviceCode, userCode, verificationUri, verificationUriComplete;
        public int expiresIn, interval;
    }
    [Serializable] private sealed class CredentialResponse
    {
        public string deviceCredential, deviceId;
    }
    [Serializable] private sealed class DeviceOwner
    {
        public string role;
    }
    [Serializable] private sealed class PlayersResponse
    {
        public DeviceOwner owner;
        public UserAccount[] players;
    }
    [Serializable] private sealed class SessionResponse
    {
        public string accessToken, playerId;
        public int expiresIn;
    }
    [Serializable] private sealed class ApiError
    {
        public string error;
        public int interval;
    }
    [Serializable] private sealed class DeviceNameBody { public string deviceName; }
    [Serializable] private sealed class DeviceCodeBody { public string deviceCode; }
    [Serializable] private sealed class PlayerBody { public string playerId; }
    [Serializable] private sealed class RotationBody { public string rotationId; }
    [Serializable] private sealed class StoredCredential
    {
        public string credential, issuedAtUtc;
    }
    [Serializable] private sealed class StoredLink
    {
        public string credential, issuedAtUtc, ownerRole;
        /// <summary>Last list from the server, so icons show without a connection.</summary>
        public List<UserAccount> players;
        /// <summary>True when only <see cref="allowedPlayerIds"/> were added to this headset.</summary>
        public bool restricted;
        public List<string> allowedPlayerIds;
    }
    [Serializable] private sealed class StoredLinks
    {
        public List<StoredLink> links;
    }

    /// <summary>One approval on the website: its own credential and Players.</summary>
    private sealed class Link
    {
        public string Credential = "";
        public DateTime IssuedAt = DateTime.MinValue;
        public string OwnerRole = "";
        public bool Rotating;
        public readonly List<UserAccount> Players = new List<UserAccount>();
        /// <summary>
        /// A Caretaker link where someone chose which Players to add: only those
        /// appear on this headset. False for every link made before the choice existed.
        /// </summary>
        public bool Restricted;
        public readonly List<string> AllowedPlayerIds = new List<string>();

        public bool Shows(string playerId) => !Restricted || AllowedPlayerIds.Contains(playerId);
    }

    private const string LinkEndedMessage = "Headset link ended. Get a new code to link it again.";
    private const string OneLinkEndedMessage = "One of this headset's links ended. Link it again to get those Players back.";

    /// <summary>
    /// When true, a Caretaker approving this headset doesn't add all of their
    /// Players: the headset asks which Player (or all) to add, and only those are
    /// saved. Off until the pairing rules are agreed; while off, Caretaker links
    /// behave as before.
    /// </summary>
    public static bool ChoosePlayersForCaretakerLinks = false;

    public static DeviceAuthClient Instance { get; private set; }
    public event Action<string> StatusChanged;
    public event Action PlayersChanged;
    public event Action Paired;

    public readonly List<UserAccount> Players = new List<UserAccount>();
    public string SelectedPlayerId { get; private set; } = "";
    public bool IsPlayerReady { get; private set; }
    public bool IsPaired => _links.Count > 0;
    /// <summary>
    /// A Player's own headset: its only link was approved by a Player, so it can
    /// act only as that Player.
    /// </summary>
    public bool IsPlayerOwned => _links.Count == 1 && _links[0].OwnerRole == "player";
    /// <summary>The Player who approved the newest link, or empty if a Caretaker did.</summary>
    public string LastLinkedPlayerId { get; private set; } = "";
    /// <summary>True when the last access-token request failed for lack of a connection.</summary>
    public bool LastTokenFailureWasNetwork { get; private set; }
    /// <summary>A new Caretaker link waiting for someone to choose which Players to add.</summary>
    public bool HasPendingPlayerChoice => _pendingChoice != null && _links.Contains(_pendingChoice);
    /// <summary>The Caretaker's Players that aren't on this headset yet, for the chooser.</summary>
    public List<UserAccount> PendingChoicePlayers => HasPendingPlayerChoice
        ? _pendingChoice.Players.FindAll(p => !Players.Exists(q => q.playerId == p.playerId))
        : new List<UserAccount>();

    private readonly List<Link> _links = new List<Link>();
    private string _accessToken = "";
    private DateTime _accessExpiresAt;
    private Coroutine _pairing;
    private int _selectionVersion;
    private bool _selecting;
    private Link _pendingChoice;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        LoadLinks(DeviceCredentialStore.Load());
        RebuildPlayerList(); // Saved Players show at once; Start refreshes them.
    }

    private void Start()
    {
        // A choice that was never finished (the app closed while choosing) left a
        // link that shows nobody: end it rather than keep an unused credential.
        foreach (Link link in _links.ToArray())
            if (link.Restricted && link.AllowedPlayerIds.Count == 0) StartCoroutine(RevokeLink(link));
        if (IsPaired) RefreshPlayers();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Starts a new code. An already linked headset keeps its other links.</summary>
    public void BeginPairing()
    {
        if (_pairing != null) StopCoroutine(_pairing);
        _pairing = StartCoroutine(Pair());
    }

    private IEnumerator Pair()
    {
        StatusChanged?.Invoke("Requesting a headset code…");
        ApiReply start = null;
        yield return Send("POST", "/v1/device/authorizations",
            JsonUtility.ToJson(new DeviceNameBody { deviceName = DeviceName() }), null, r => start = r);
        if (start == null || start.status != 201)
        {
            StatusChanged?.Invoke("Could not get a code. Check your connection and try again.");
            _pairing = null;
            yield break;
        }

        Authorization auth = Parse<Authorization>(start.body);
        if (auth == null || string.IsNullOrEmpty(auth.deviceCode) || string.IsNullOrEmpty(auth.userCode))
        {
            StatusChanged?.Invoke("The server did not return a usable code.");
            _pairing = null;
            yield break;
        }

        // Never display or log deviceCode; only userCode goes on screen.
        StatusChanged?.Invoke("Open " + auth.verificationUri +
                              "\nCode: " + auth.userCode + "\nExpires in 10 minutes.");
        int interval = Mathf.Max(1, auth.interval);
        float deadline = Time.realtimeSinceStartup + Mathf.Max(1, auth.expiresIn);
        while (Time.realtimeSinceStartup < deadline)
        {
            yield return new WaitForSecondsRealtime(interval);
            ApiReply result = null;
            yield return Send("POST", "/v1/device/token",
                JsonUtility.ToJson(new DeviceCodeBody { deviceCode = auth.deviceCode }), null, r => result = r);
            if (result == null || result.networkError || result.status >= 500)
                continue;
            if (result.status == 200)
            {
                CredentialResponse issued = Parse<CredentialResponse>(result.body);
                var link = issued != null && !string.IsNullOrEmpty(issued.deviceCredential)
                    ? new Link { Credential = issued.deviceCredential, IssuedAt = DateTime.UtcNow }
                    : null;
                if (link != null) _links.Add(link);
                if (link == null || !SaveLinks())
                {
                    if (link != null) _links.Remove(link);
                    StatusChanged?.Invoke("Could not save the headset link securely. Please get a new code.");
                    _pairing = null;
                    yield break;
                }
                StatusChanged?.Invoke("Headset linked. Loading Players…");
                _pairing = null;
                yield return LoadLink(link);
                if (!_links.Contains(link)) yield break;
                LastLinkedPlayerId = link.OwnerRole == "player" && link.Players.Count == 1
                    ? link.Players[0].playerId
                    : "";
                if (ChoosePlayersForCaretakerLinks && link.OwnerRole == "caretaker")
                {
                    link.Restricted = true;
                    var notOnHeadset = link.Players.FindAll(p => !Players.Exists(q => q.playerId == p.playerId));
                    if (notOnHeadset.Count == 1)
                    {
                        // Only one Player to add: no need to ask.
                        link.AllowedPlayerIds.Add(notOnHeadset[0].playerId);
                        LastLinkedPlayerId = notOnHeadset[0].playerId;
                    }
                    else if (notOnHeadset.Count > 1) _pendingChoice = link;
                }
                if (!string.IsNullOrEmpty(LastLinkedPlayerId))
                    yield return RetireOlderOwnLinks(link, LastLinkedPlayerId);
                SaveLinks();
                MergePlayers();
                Paired?.Invoke();
                yield break;
            }
            ApiError error = Parse<ApiError>(result.body);
            if (error != null && error.error == "slow_down")
            {
                interval = Mathf.Max(interval + 1, error.interval);
                continue;
            }
            if (error != null && error.error == "authorization_pending") continue;
            if (result.status == 429)
            {
                interval = Mathf.Max(interval, result.retryAfter);
                continue;
            }
            StatusChanged?.Invoke("Linking was declined or expired. Get a new code to try again.");
            _pairing = null;
            yield break;
        }
        StatusChanged?.Invoke("Code expired. Get a new code to try again.");
        _pairing = null;
    }

    /// <summary>
    /// The same Player approving this headset again replaces their older link,
    /// so the website's Headsets list doesn't fill with copies.
    /// </summary>
    private IEnumerator RetireOlderOwnLinks(Link newest, string playerId)
    {
        foreach (Link old in _links.ToArray())
        {
            if (old == newest || old.OwnerRole != "player" ||
                !old.Players.Exists(p => p.playerId == playerId)) continue;
            while (old.Rotating) yield return null;
            yield return Send("POST", "/v1/device/revoke", "{}", old.Credential, r => { });
            RemoveLink(old, false);
        }
    }

    public void RefreshPlayers()
    {
        if (IsPaired) StartCoroutine(LoadAllPlayers());
    }

    private IEnumerator LoadAllPlayers()
    {
        foreach (Link link in _links.ToArray())
            yield return LoadLink(link);
        if (IsPaired) SaveLinks();
        MergePlayers();
    }

    /// <summary>Refreshes one link's Players. A network failure keeps the last list.</summary>
    private IEnumerator LoadLink(Link link)
    {
        string credential = link.Credential;
        ApiReply response = null;
        yield return Send("GET", "/v1/device/players", null, credential, r => response = r);
        if (response != null && response.status == 401 && credential != link.Credential && _links.Contains(link))
            yield return Send("GET", "/v1/device/players", null, link.Credential, r => response = r);
        if (!_links.Contains(link)) yield break;
        if (response == null || response.status != 200)
        {
            if (response != null && response.status == 401) RemoveLink(link, true);
            else if (link.Players.Count == 0) StatusChanged?.Invoke("Could not load linked Players. Try again later.");
            yield break;
        }
        PlayersResponse data = Parse<PlayersResponse>(response.body);
        if (data == null || data.players == null) yield break;
        if (data.owner != null && !string.IsNullOrEmpty(data.owner.role)) link.OwnerRole = data.owner.role;
        link.Players.Clear();
        link.Players.AddRange(data.players);
        if (link.Restricted && link != _pendingChoice && link.AllowedPlayerIds.Count > 0 &&
            !link.AllowedPlayerIds.Exists(id => link.Players.Exists(p => p.playerId == id)))
        {
            // Every Player chosen for this link was unlinked from the Caretaker.
            StartCoroutine(RevokeLink(link));
            yield break;
        }
        if (!link.Rotating &&
            (link.IssuedAt == DateTime.MinValue || DateTime.UtcNow - link.IssuedAt >= TimeSpan.FromDays(30)))
            StartCoroutine(RotateCredential(link));
    }

    /// <summary>Everyone any link may act as, each Player once.</summary>
    private void MergePlayers()
    {
        RebuildPlayerList();
        if (!string.IsNullOrEmpty(SelectedPlayerId) &&
            !Players.Exists(p => p.playerId == SelectedPlayerId)) ClearPlayer();
        PlayersChanged?.Invoke();
        if (IsPaired && Players.Count == 0 && !HasPendingPlayerChoice)
            StatusChanged?.Invoke("No Players linked yet. Link a Player on the website.");
    }

    private void RebuildPlayerList()
    {
        Players.Clear();
        foreach (Link link in _links)
            foreach (UserAccount player in link.Players)
                if (link.Shows(player.playerId) && !Players.Exists(p => p.playerId == player.playerId))
                    Players.Add(player);
    }

    /// <summary>The link to use for a Player: their own headset link first.</summary>
    private Link LinkFor(string playerId)
    {
        if (string.IsNullOrEmpty(playerId)) return null;
        Link found = null;
        foreach (Link link in _links)
        {
            if (!link.Shows(playerId) || !link.Players.Exists(p => p.playerId == playerId)) continue;
            if (link.OwnerRole == "player") return link;
            if (found == null) found = link;
        }
        return found;
    }

    private void LoadLinks(string stored)
    {
        if (string.IsNullOrEmpty(stored)) return;
        if (stored.StartsWith("aad_dc_", StringComparison.Ordinal))
        {
            _links.Add(new Link { Credential = stored }); // Earliest local build: unknown issue date.
            return;
        }
        StoredLinks many = Parse<StoredLinks>(stored);
        if (many != null && many.links != null && many.links.Count > 0)
        {
            foreach (StoredLink item in many.links)
            {
                if (item == null || string.IsNullOrEmpty(item.credential)) continue;
                var link = new Link
                {
                    Credential = item.credential,
                    IssuedAt = ParseDate(item.issuedAtUtc),
                    OwnerRole = item.ownerRole ?? ""
                };
                if (item.players != null)
                    foreach (UserAccount player in item.players)
                        if (player != null && !string.IsNullOrEmpty(player.playerId)) link.Players.Add(player);
                link.Restricted = item.restricted;
                if (item.allowedPlayerIds != null)
                    foreach (string id in item.allowedPlayerIds)
                        if (!string.IsNullOrEmpty(id)) link.AllowedPlayerIds.Add(id);
                _links.Add(link);
            }
            return;
        }
        StoredCredential one = Parse<StoredCredential>(stored); // Single-link build.
        if (one != null && !string.IsNullOrEmpty(one.credential))
            _links.Add(new Link { Credential = one.credential, IssuedAt = ParseDate(one.issuedAtUtc) });
    }

    private bool SaveLinks()
    {
        if (_links.Count == 0)
        {
            DeviceCredentialStore.Clear();
            return true;
        }
        var data = new StoredLinks { links = new List<StoredLink>() };
        foreach (Link link in _links)
            data.links.Add(new StoredLink
            {
                credential = link.Credential,
                issuedAtUtc = link.IssuedAt == DateTime.MinValue ? "" : link.IssuedAt.ToString("o"),
                ownerRole = link.OwnerRole,
                players = new List<UserAccount>(link.Players),
                restricted = link.Restricted,
                allowedPlayerIds = new List<string>(link.AllowedPlayerIds)
            });
        return DeviceCredentialStore.Save(JsonUtility.ToJson(data));
    }

    private static DateTime ParseDate(string value)
    {
        return DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime date)
            ? date
            : DateTime.MinValue;
    }

    private IEnumerator RotateCredential(Link link)
    {
        link.Rotating = true;
        string previous = link.Credential;
        ApiReply rotated = null;
        yield return Send("POST", "/v1/device/credential/rotate",
            JsonUtility.ToJson(new RotationBody { rotationId = Guid.NewGuid().ToString("D") }),
            previous, r => rotated = r);
        if (!_links.Contains(link)) { link.Rotating = false; yield break; }
        if (rotated != null && rotated.status == 200)
        {
            CredentialResponse value = Parse<CredentialResponse>(rotated.body);
            DateTime now = DateTime.UtcNow;
            if (value != null && !string.IsNullOrEmpty(value.deviceCredential))
            {
                link.Credential = value.deviceCredential;
                link.IssuedAt = now;
                if (!SaveLinks())
                {
                    // The old credential stays valid until the new one is first used.
                    link.Credential = previous;
                }
                else
                {
                    // The new credential becomes active on first use. A lost response
                    // leaves the encrypted pending credential available after restart.
                    ApiReply check = null;
                    yield return Send("GET", "/v1/device/players", null, link.Credential, r => check = r);
                    if (check != null && check.status == 401 && link.Credential == value.deviceCredential &&
                        _links.Contains(link))
                    {
                        ApiReply oldCheck = null;
                        yield return Send("GET", "/v1/device/players", null, previous, r => oldCheck = r);
                        if (oldCheck != null && oldCheck.status == 200)
                        {
                            link.Credential = previous;
                            SaveLinks();
                        }
                        else RemoveLink(link, true);
                    }
                }
            }
        }
        else if (rotated != null && rotated.status == 401 && link.Credential == previous)
            RemoveLink(link, true);
        link.Rotating = false;
    }

    public void SelectPlayer(string playerId, Action<bool> done)
    {
        if (!Players.Exists(p => p.playerId == playerId)) { done?.Invoke(false); return; }
        if (IsPlayerReady && SelectedPlayerId == playerId) { done?.Invoke(true); return; }
        if (_selecting && SelectedPlayerId == playerId) { StartCoroutine(WaitForSelection(playerId, done)); return; }
        int version = ++_selectionVersion;
        StartCoroutine(Select(playerId, version, done));
    }

    private IEnumerator Select(string playerId, int version, Action<bool> done)
    {
        GameplayAnalytics.CloseSessionIfOpen();
        _selecting = true;
        IsPlayerReady = false;
        SelectedPlayerId = playerId;
        _accessToken = "";
        GameplayAnalytics.SetCurrentSave(null);
        GameManager.currentClientId = null;
        GameManager.currentClientName = null;
        GameManager.currentClientSprite = null;
        GameManager.isGuestMode = true;
        UserProfileManager.instance?.UpdateAllUIElements();
        string token = null;
        yield return GetAccessToken(t => token = t);
        if (version != _selectionVersion) yield break;
        if (string.IsNullOrEmpty(token))
        {
            // No connection: continue from this headset's own copy of the
            // Player's progress, which syncs once the connection is back.
            bool offline = LastTokenFailureWasNetwork && CloudSyncHost.Instance != null &&
                           CloudSyncHost.Instance.UseOfflineSave(playerId);
            _selecting = false;
            done?.Invoke(offline && IsPlayerReady);
            yield break;
        }
        CloudSyncHost.Instance?.ResolveVrIdentity();
        float deadline = Time.realtimeSinceStartup + 35f;
        while (version == _selectionVersion && !IsPlayerReady && Time.realtimeSinceStartup < deadline)
            yield return null;
        if (version != _selectionVersion) yield break;
        _selecting = false;
        done?.Invoke(IsPlayerReady);
    }

    private IEnumerator WaitForSelection(string playerId, Action<bool> done)
    {
        while (_selecting && SelectedPlayerId == playerId) yield return null;
        done?.Invoke(IsPlayerReady && SelectedPlayerId == playerId);
    }

    public IEnumerator GetAccessToken(Action<string> done)
    {
        LastTokenFailureWasNetwork = false;
        Link link = LinkFor(SelectedPlayerId);
        if (link == null) { done(null); yield break; }
        if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _accessExpiresAt.AddMinutes(-2))
        {
            done(_accessToken);
            yield break;
        }
        string playerId = SelectedPlayerId;
        ApiReply response = null;
        string credential = link.Credential;
        yield return Send("POST", "/v1/device/session",
            JsonUtility.ToJson(new PlayerBody { playerId = playerId }), credential, r => response = r);
        if (response != null && response.status == 401 && credential != link.Credential && _links.Contains(link))
            yield return Send("POST", "/v1/device/session",
                JsonUtility.ToJson(new PlayerBody { playerId = playerId }), link.Credential, r => response = r);
        if (response != null && response.status == 200 && playerId == SelectedPlayerId)
        {
            SessionResponse session = Parse<SessionResponse>(response.body);
            if (session != null && session.playerId == playerId && !string.IsNullOrEmpty(session.accessToken))
            {
                _accessToken = session.accessToken;
                _accessExpiresAt = DateTime.UtcNow.AddSeconds(Math.Max(1, session.expiresIn));
                done(_accessToken);
                yield break;
            }
        }
        if (response != null && response.status == 401) RemoveLink(link, true);
        else if (response != null && response.status == 403) RefreshPlayers();
        else LastTokenFailureWasNetwork = response == null || response.networkError ||
                                          response.status == 0 || response.status >= 500;
        done(null);
    }

    public void InvalidateAccessToken() { _accessToken = ""; }

    [Serializable] private sealed class TicketBody { public string ticket; }

    /// <summary>
    /// Asks the server whether the Caretaker app that showed <paramref name="ticket"/>
    /// may drive the Player this headset plays as. False without a signed-in Player.
    /// </summary>
    public IEnumerator VerifyRemoteTicket(string ticket, Action<bool> done)
    {
        string token = null;
        yield return GetAccessToken(t => token = t);
        if (string.IsNullOrEmpty(token)) { done(false); yield break; }
        ApiReply response = null;
        yield return Send("POST", "/v1/device/remote-tickets/verify",
            JsonUtility.ToJson(new TicketBody { ticket = ticket }), token, r => response = r);
        done(response != null && response.status == 200);
    }

    /// <summary>Load a server-authorized avatar with a link that can see this Player.</summary>
    public IEnumerator LoadAvatar(string playerId, string path, Action<Texture2D> done)
    {
        Link link = LinkFor(playerId);
        if (link == null && HasPendingPlayerChoice && _pendingChoice.Players.Exists(p => p.playerId == playerId))
            link = _pendingChoice; // The chooser shows Players before they're added.
        if (link == null || string.IsNullOrEmpty(path) ||
            !path.StartsWith("/v1/avatars/", StringComparison.Ordinal) ||
            path.IndexOfAny(new[] { '?', '#', '\\' }) >= 0)
        {
            done?.Invoke(null);
            yield break;
        }
        using (var request = UnityWebRequestTexture.GetTexture(CloudSyncSettings.BaseUrl.TrimEnd('/') + path))
        {
            request.SetRequestHeader("Authorization", "Bearer " + link.Credential);
            request.timeout = 30;
            yield return request.SendWebRequest();
            done?.Invoke(request.responseCode == 200 && request.result == UnityWebRequest.Result.Success
                ? DownloadHandlerTexture.GetContent(request) : null);
        }
    }

    public void MarkHydrated(string playerId)
    {
        if (SelectedPlayerId == playerId) IsPlayerReady = true;
    }

    public void ClearPlayer()
    {
        ++_selectionVersion;
        _selecting = false;
        GameplayAnalytics.CloseSessionIfOpen();
        SelectedPlayerId = "";
        IsPlayerReady = false;
        _accessToken = "";
        GameplayAnalytics.SetCurrentSave(null);
        GameManager.currentClientId = null;
        GameManager.currentClientName = null;
        GameManager.currentClientSprite = null;
        GameManager.isGuestMode = true;
        UserProfileManager.instance?.UpdateAllUIElements();
    }

    /// <summary>Adds one of the pending Caretaker link's Players to this headset.</summary>
    public bool AddPlayerFromPendingChoice(string playerId)
    {
        if (!HasPendingPlayerChoice || !_pendingChoice.Players.Exists(p => p.playerId == playerId)) return false;
        _pendingChoice.AllowedPlayerIds.Add(playerId);
        return FinishPendingChoice();
    }

    /// <summary>
    /// Adds every Player the Caretaker has right now. Players linked to that
    /// Caretaker later are not added; they need their own pairing.
    /// </summary>
    public bool AddAllPlayersFromPendingChoice()
    {
        if (!HasPendingPlayerChoice) return false;
        foreach (UserAccount player in _pendingChoice.Players)
            if (!_pendingChoice.AllowedPlayerIds.Contains(player.playerId))
                _pendingChoice.AllowedPlayerIds.Add(player.playerId);
        return FinishPendingChoice();
    }

    /// <summary>Nobody was chosen: end the new link instead of keeping it unused.</summary>
    public void CancelPendingChoice()
    {
        if (!HasPendingPlayerChoice) { _pendingChoice = null; return; }
        Link link = _pendingChoice;
        _pendingChoice = null;
        StartCoroutine(RevokeLink(link));
    }

    private bool FinishPendingChoice()
    {
        _pendingChoice = null;
        SaveLinks();
        MergePlayers();
        return true;
    }

    private IEnumerator RevokeLink(Link link)
    {
        while (link.Rotating) yield return null;
        if (!_links.Contains(link)) yield break;
        yield return Send("POST", "/v1/device/revoke", "{}", link.Credential, r => { });
        RemoveLink(link, false);
    }

    /// <summary>Unlinks every account from this headset.</summary>
    public void SignOut(Action<bool> done)
    {
        StartCoroutine(Revoke(done));
    }

    private IEnumerator Revoke(Action<bool> done)
    {
        if (_pairing != null)
        {
            StopCoroutine(_pairing);
            _pairing = null;
        }
        while (_links.Exists(l => l.Rotating)) yield return null;
        bool allEnded = true;
        foreach (Link link in _links.ToArray())
        {
            ApiReply response = null;
            yield return Send("POST", "/v1/device/revoke", "{}", link.Credential, r => response = r);
            if (response != null && (response.status == 200 || response.status == 401)) RemoveLink(link, false);
            else allEnded = false;
        }
        if (!IsPaired) StatusChanged?.Invoke(LinkEndedMessage);
        done?.Invoke(allEnded);
    }

    private void RemoveLink(Link link, bool announce)
    {
        if (!_links.Remove(link)) return;
        SaveLinks();
        MergePlayers();
        if (announce) StatusChanged?.Invoke(IsPaired ? OneLinkEndedMessage : LinkEndedMessage);
    }

    private static string DeviceName()
    {
        string name = (SystemInfo.deviceName ?? "").Trim();
        if (name.Length == 0) name = "Ability Arcade headset";
        return name.Length <= 60 ? name : name.Substring(0, 60);
    }

    private sealed class ApiReply { public int status; public string body; public bool networkError; public int retryAfter; }

    private static IEnumerator Send(string method, string path, string json, string bearer, Action<ApiReply> done)
    {
        var response = new ApiReply();
        using (var req = new UnityWebRequest(CloudSyncSettings.BaseUrl.TrimEnd('/') + path, method))
        {
            if (json != null)
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            req.downloadHandler = new DownloadHandlerBuffer();
            if (!string.IsNullOrEmpty(bearer)) req.SetRequestHeader("Authorization", "Bearer " + bearer);
            req.timeout = 30;
            yield return req.SendWebRequest();
            response.status = (int)req.responseCode;
            response.body = req.downloadHandler != null ? req.downloadHandler.text : "";
            response.networkError = req.result == UnityWebRequest.Result.ConnectionError ||
                                    req.result == UnityWebRequest.Result.DataProcessingError;
            int.TryParse(req.GetResponseHeader("Retry-After"), out response.retryAfter);
        }
        done(response);
    }

    private static T Parse<T>(string body) where T : class
    {
        try { return JsonUtility.FromJson<T>(body); }
        catch (Exception) { return null; }
    }
}
#endif
