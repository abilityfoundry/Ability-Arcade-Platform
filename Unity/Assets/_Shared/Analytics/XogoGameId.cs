using System;
using UnityEngine;

/// <summary>Canonical game ids used by PlayerSave, Session, and GameplayEvent.</summary>
public static class XogoGameId
{
    public const string MonsterMash = "monster_mash";
    public const string MusicCafe = "music_cafe";
    public const string CloudyGarden = "cloudy_garden";
    public const string EndlessRunner = "endless_runner";

    public const int SchemaVersion = 2;
}

/// <summary>Where the client is running. Session.platform is the analytics source of truth.</summary>
public static class XogoPlatform
{
    public const string Vr = "vr";
    public const string Flat = "flat";
    public const string WebGL = "webgl";

    public static string Current()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return WebGL;
#else
        return XogoShell.IsFlat ? Flat : Vr;
#endif
    }
}

/// <summary>Maps Unity scene names to tracked games. World Tour is intentionally omitted.</summary>
public static class GameSceneCatalog
{
    public static bool TryGetGame(string sceneName, out string gameId)
    {
        gameId = null;
        if (string.IsNullOrEmpty(sceneName))
        {
            return false;
        }

        if (sceneName.Equals("Monster Mash", StringComparison.OrdinalIgnoreCase) ||
            sceneName.Equals("Monster Mash Flat", StringComparison.OrdinalIgnoreCase))
        {
            gameId = XogoGameId.MonsterMash;
            return true;
        }

        if (sceneName.Equals("Music Cafe", StringComparison.OrdinalIgnoreCase) ||
            sceneName.Equals("Music Cafe Flat", StringComparison.OrdinalIgnoreCase))
        {
            gameId = XogoGameId.MusicCafe;
            return true;
        }

        if (sceneName.Equals("Cloudy Garden", StringComparison.OrdinalIgnoreCase) ||
            sceneName.Equals("Cloudy Garden Flat", StringComparison.OrdinalIgnoreCase))
        {
            gameId = XogoGameId.CloudyGarden;
            return true;
        }

        if (sceneName.Equals("Endless Runner", StringComparison.OrdinalIgnoreCase) ||
            sceneName.Equals("Endless Runner Flat", StringComparison.OrdinalIgnoreCase))
        {
            gameId = XogoGameId.EndlessRunner;
            return true;
        }

        return false;
    }

    public static bool IsTrackedGameScene(string sceneName)
    {
        return TryGetGame(sceneName, out _);
    }
}

public static class SessionResult
{
    public const string Abandoned = "abandoned";
    public const string Ended = "ended";
}

public static class GameplayEventType
{
    public const string SessionStarted = "session_started";
    public const string SessionEnded = "session_ended";
    public const string LevelStarted = "level_started";
    public const string LevelCompleted = "level_completed";
    public const string RunStarted = "run_started";
    public const string RunCompleted = "run_completed";
    public const string ContentUnlocked = "content_unlocked";
    public const string XogoldChanged = "xogold_changed";
    public const string MashAttempt = "mash_attempt";
    public const string CafeNoteHit = "cafe_note_hit";
    public const string SessionContext = "session_context";
    public const string LevelAbandoned = "level_abandoned";
    public const string LevelPaused = "level_paused";
    public const string LevelResumed = "level_resumed";
    public const string InputAction = "input_action";
    public const string GardenRainAttempt = "garden_rain_attempt";
    public const string GardenCloudToggle = "garden_cloud_toggle";
    public const string GardenFlowerBloomed = "garden_flower_bloomed";
}

public static class XogoldChangeReason
{
    public const string MonsterMashLevelComplete = "monster_mash_level_complete";
    public const string StoreUnlock = "store_unlock";
}
