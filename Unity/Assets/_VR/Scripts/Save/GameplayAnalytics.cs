using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Gameplay-facing facade over PlayerSave, sessions, and events.
/// Configured once by PersistenceBootstrap; games never touch Firebase.
/// </summary>
public static class GameplayAnalytics
{
    public static IPlayerIdentity Identity { get; private set; } = new UnauthenticatedIdentity();
    public static ISaveStore Saves { get; private set; }
    public static LocalAnalyticsStore AnalyticsFiles { get; private set; }
    public static GameSessionTracker Sessions { get; private set; }
    public static PlayerSave CurrentSave { get; private set; }

    public static System.Action RequestCloudFlush;

    public static void Configure(
        IPlayerIdentity identity,
        ISaveStore saves,
        LocalAnalyticsStore analytics,
        GameSessionTracker sessions)
    {
        Identity = identity ?? new UnauthenticatedIdentity();
        Saves = saves;
        AnalyticsFiles = analytics;
        Sessions = sessions;
    }

    public static bool IsAuthenticated => Identity != null && Identity.IsAuthenticated;

    public static bool HasActiveGameSession =>
        Sessions != null && Sessions.HasActiveSession;

    public static void EnsureSession(string game, int? startLevel)
    {
        if (Sessions == null && GameManager.instance != null)
        {
            GameManager.instance.EnsurePersistenceConfigured();
        }

        if (Sessions == null || !IsAuthenticated)
        {
            return;
        }

        string previousSessionId = Sessions.Current != null ? Sessions.Current.sessionId : null;
        Sessions.TryOpen(game, startLevel);
        TouchLastPlayed(game);
        if (Sessions.Current != null && Sessions.Current.sessionId != previousSessionId)
        {
            RecordSessionContext(game, startLevel);
        }
    }

    /// <summary>Snapshot of the setup a session was played with, for later analysis.</summary>
    private static void RecordSessionContext(string game, int? level)
    {
        GameManager manager = GameManager.instance;
        Sessions.Record(GameplayEventType.SessionContext, game, level, new SessionContextPayload
        {
            screenWidth = Screen.width,
            screenHeight = Screen.height,
            operatingSystem = SystemInfo.operatingSystem,
            deviceModel = SystemInfo.deviceModel,
            graphicsDevice = SystemInfo.graphicsDeviceName,
            isCalibrated = InputProfile.IsCalibrated,
            inputScheme = InputProfile.Scheme.ToString(),
            inputMode = InputProfile.Mode.ToString(),
            holdTime = InputProfile.EffectiveHoldTime,
            tapWindow = InputProfile.EffectiveTapWindow,
            primaryPath = InputProfile.PrimaryPath,
            primaryDevice = InputProfile.PrimaryDevice,
            secondaryPath = InputProfile.SecondaryPath,
            secondaryDevice = InputProfile.SecondaryDevice,
            locale = XogoLocale.CurrentCode(),
            narrationOn = GameManager.isTTSOn,
            arMode = GameManager.isARMode,
            desaturated = manager != null && manager.IsDesaturated,
            contrastEnhanced = manager != null && manager.isColorEnhencedMode
        });
    }

    /// <summary>Records an event against the open session, if there is one.</summary>
    public static void RecordEvent(string eventType, string game, int? level, object payload)
    {
        if (HasActiveGameSession)
        {
            Sessions.Record(eventType, game, level, payload);
        }
    }

    /// <summary>Records one player input and what it was aimed at.</summary>
    public static void RecordInput(string action, float heldSec, string target)
    {
        if (!HasActiveGameSession)
        {
            return;
        }

        string game = Sessions.Current.game;
        Sessions.Record(GameplayEventType.InputAction, game, CurrentLevelFor(game), new InputActionPayload
        {
            action = action,
            heldSec = heldSec,
            target = target ?? "",
            gameInputMode = InputProfile.currentGameInputMode.ToString(),
            inputScheme = InputProfile.Scheme.ToString(),
            device = InputProfile.IsStandard ? InputProfile.LastStandardDevice : InputProfile.PrimaryDevice
        });
    }

    private static void TouchLastPlayed(string game)
    {
        PlayerSave save = CurrentSave;
        if (save == null || string.IsNullOrEmpty(game))
        {
            return;
        }

        save.lastGame = game;
        save.lastPlayedAt = XogoTime.ToIso(System.DateTime.UtcNow);
        save.lastPlatform = XogoPlatform.Current();
    }

    public static void CloseSessionIfOpen()
    {
        if (Sessions == null || Sessions.Current == null || !Sessions.Current.IsOpen)
        {
            return;
        }

        int? endLevel = CurrentLevelFor(Sessions.Current.game);
        Sessions.Close(endLevel);
        PersistSave();
        RequestCloudFlush?.Invoke();
    }

    /// <summary>
    /// Raised before the session closes for any reason (scene change, app quit, browser
    /// tab closing), so a game can still record a level the player did not finish.
    /// </summary>
    public static event System.Action WillLeaveScene;

    public static void OnWillLeaveScene()
    {
        WillLeaveScene?.Invoke();
        CloseSessionIfOpen();
    }

    public static void SetGameplayInProgress(bool inProgress)
    {
        Sessions?.SetGameplayInProgress(inProgress);
    }

    public static void LevelStarted(string game, int level, object payload)
    {
        EnsureSession(game, level);
        if (!HasActiveGameSession)
        {
            return;
        }

        Sessions.Record(GameplayEventType.LevelStarted, game, level, payload);
    }

    public static void LevelCompleted(string game, int level, object payload)
    {
        EnsureSession(game, level);
        if (!HasActiveGameSession)
        {
            return;
        }

        Sessions.SetGameplayInProgress(false);
        Sessions.Record(GameplayEventType.LevelCompleted, game, level, payload);
        PersistSave();
    }

    public static void LevelAbandoned(string game, int level, object payload)
    {
        if (!HasActiveGameSession)
        {
            return;
        }

        Sessions.Record(GameplayEventType.LevelAbandoned, game, level, payload);
        PersistSave();
    }

    public static void RunStarted()
    {
        EnsureSession(XogoGameId.EndlessRunner, null);
        if (!HasActiveGameSession)
        {
            return;
        }

        Sessions.Record(GameplayEventType.RunStarted, XogoGameId.EndlessRunner, null, null);
    }

    public static void RunCompleted(RunnerRunCompletedPayload payload)
    {
        EnsureSession(XogoGameId.EndlessRunner, null);
        if (!HasActiveGameSession)
        {
            return;
        }

        Sessions.SetGameplayInProgress(false);
        Sessions.Record(GameplayEventType.RunCompleted, XogoGameId.EndlessRunner, null, payload);
        PersistSave();
    }

    public static void MashAttempt(int level, object payload)
    {
        if (!HasActiveGameSession)
        {
            return;
        }

        Sessions.Record(GameplayEventType.MashAttempt, XogoGameId.MonsterMash, level, payload);
    }

    public static void CafeNoteHit(int level, object payload)
    {
        if (!HasActiveGameSession)
        {
            return;
        }

        Sessions.Record(GameplayEventType.CafeNoteHit, XogoGameId.MusicCafe, level, payload);
    }

    public static void ContentUnlocked(string itemId, int price, int xogoldAfter)
    {
        if (!HasActiveGameSession)
        {
            return;
        }

        Sessions.Record(GameplayEventType.ContentUnlocked, Sessions.Current.game, null, new ContentUnlockedPayload
        {
            itemId = itemId ?? "",
            price = price,
            xogoldAfter = xogoldAfter
        });
    }

    public static void XogoldChanged(int delta, string reason, int xogoldAfter)
    {
        if (!HasActiveGameSession)
        {
            return;
        }

        Sessions.Record(GameplayEventType.XogoldChanged, Sessions.Current.game, null, new XogoldChangedPayload
        {
            delta = delta,
            reason = reason ?? "",
            xogoldAfter = xogoldAfter
        });
    }

    public static void SetCurrentSave(PlayerSave save)
    {
        CurrentSave = save;
    }

    public static void PersistSave()
    {
        if (Saves == null || CurrentSave == null || !IsAuthenticated)
        {
            return;
        }

        GameManager gm = GameManager.instance;
        if (gm != null)
        {
            gm.SyncRuntimeIntoPlayerSave();
        }

        Saves.Save(CurrentSave);
        RequestCloudFlush?.Invoke();
    }

    public static int? CurrentLevelFor(string game)
    {
        GameData data = GameManager.instance != null ? GameManager.instance.gameData : null;
        if (data == null)
        {
            return null;
        }

        switch (game)
        {
            case XogoGameId.MonsterMash:
                return data.MonsterMashData != null ? data.MonsterMashData.CurrentLevel : 0;
            case XogoGameId.MusicCafe:
                return data.MusicCafeData != null ? data.MusicCafeData.CurrentLevel : 0;
            case XogoGameId.CloudyGarden:
                return data.CloudyGardenData != null ? data.CloudyGardenData.CurrentLevel : 0;
            default:
                return null;
        }
    }

    public static string TrackedGameForActiveScene()
    {
        return GameSceneCatalog.TryGetGame(SceneManager.GetActiveScene().name, out string game)
            ? game
            : null;
    }
}
