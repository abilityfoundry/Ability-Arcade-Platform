using UnityEngine;

/// <summary>
/// One-shot shared infrastructure: identity, local PlayerSave, analytics,
/// sessions, and CloudSync. VR and WebGL bootstraps call this; GameManager
/// consumes the result and must not construct these services itself.
/// </summary>
public static class PersistenceBootstrap
{
    public static bool IsConfigured { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsConfigured = false;
    }

    public static void Configure(IPlayerIdentity identity, GameObject host)
    {
        if (IsConfigured)
        {
            return;
        }

        if (host == null)
        {
            Debug.LogError("[PersistenceBootstrap] A host GameObject is required.");
            return;
        }

        identity = identity ?? new UnauthenticatedIdentity();
        var saves = new LocalJsonSaveStore();
        var analytics = new LocalAnalyticsStore();
        var sessions = new GameSessionTracker(identity, analytics, analytics);
        GameplayAnalytics.Configure(identity, saves, analytics, sessions);
        CloudSyncHost.Ensure(host).Configure(saves, analytics, Application.persistentDataPath);
        IsConfigured = true;
    }

    public static void EnsureForCurrentPlatform(GameObject host)
    {
        if (IsConfigured)
        {
            return;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        Configure(new WebsiteSessionIdentity(), host);
#else
        if (host.GetComponent<DeviceAuthClient>() == null) host.AddComponent<DeviceAuthClient>();
        if (AccountManager.instance == null && host.GetComponent<AccountManager>() == null)
            host.AddComponent<AccountManager>();
        if (FirestoreService.Instance == null && host.GetComponent<FirestoreService>() == null)
            host.AddComponent<FirestoreService>();
        Configure(new DevicePlayerIdentity(), host);
#endif
    }

    /// <summary>
    /// Resolves the authenticated player's PlayerSave into
    /// <see cref="GameplayAnalytics.CurrentSave"/>. Creates new progress only
    /// when no current save and no local/legacy file exist. Does not apply to
    /// <c>GameManager.gameData</c>.
    /// </summary>
    public static PlayerSave LoadOrCreateCurrentSave()
    {
        if (!GameplayAnalytics.IsAuthenticated)
        {
            return null;
        }

        string playerId = GameplayAnalytics.Identity.PlayerId;
        if (string.IsNullOrEmpty(playerId))
        {
            return null;
        }

        PlayerSave current = GameplayAnalytics.CurrentSave;
        if (current != null && current.playerId == playerId)
        {
            return current;
        }

        ISaveStore store = GameplayAnalytics.Saves;
        PlayerSave save = store != null ? store.Load(playerId) : null;
        if (save == null)
        {
            save = GameDataPlayerSaveAdapter.TryImport(
                Application.persistentDataPath,
                playerId,
                XogoPlatform.Current(),
                XogoLocale.CurrentCode());
        }

        if (save == null)
        {
            save = PlayerSave.CreateNew(playerId, XogoPlatform.Current(), System.DateTime.UtcNow);
            store?.Save(save);
        }

        GameplayAnalytics.SetCurrentSave(save);
        return save;
    }

#if UNITY_EDITOR
    public static void ResetForEditorTests()
    {
        IsConfigured = false;
        GameplayAnalytics.Configure(new UnauthenticatedIdentity(), null, null, null);
        GameplayAnalytics.SetCurrentSave(null);
    }
#endif
}
