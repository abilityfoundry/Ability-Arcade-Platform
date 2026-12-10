using System;

[Serializable]
public class MonsterMashProgress
{
    public int currentLevel;
}

[Serializable]
public class MusicCafeProgress
{
    public int currentLevel;
    public int levelVariant;
}

[Serializable]
public class CloudyGardenProgress
{
    /// <summary>The level to resume on. Menus can change it, so it does not show progress.</summary>
    public int currentLevel;

    /// <summary>Levels finished at least once, in the order they were first finished.</summary>
    public int[] completedLevels = new int[0];

    public void MarkCompleted(int level)
    {
        if (System.Array.IndexOf(completedLevels, level) >= 0)
        {
            return;
        }

        System.Array.Resize(ref completedLevels, completedLevels.Length + 1);
        completedLevels[completedLevels.Length - 1] = level;
    }
}

[Serializable]
public class PlayerSaveGames
{
    public MonsterMashProgress monsterMash = new MonsterMashProgress();
    public MusicCafeProgress musicCafe = new MusicCafeProgress();
    public CloudyGardenProgress cloudyGarden = new CloudyGardenProgress();
}

[Serializable]
public class PlayerSaveSettings
{
    public string locale = "en";
    public bool ttsOn = true;
    public bool arMode;
    public bool desaturated;
    public bool contrastEnhanced;

    /// <summary>Headset only. A controller ray moves the highlighted button. The bound switch still confirms.</summary>
    public bool raySelection;
}

[Serializable]
public class PlayerSaveCalibration
{
    /// <summary>"Switch" or "Standard". Empty in saves written before Standard existed.</summary>
    public string scheme = "";
    public string mode = "";
    public float holdTime;
    public float tapDuration;
    public bool canHold = true;
    public string primaryPath = "";
    public string secondaryPath = "";
    public string primaryButtonName = "";
    public string secondaryButtonName = "";
    public string primaryDevice = "";
    public string secondaryDevice = "";

    public bool IsStandard => scheme == "Standard";

    /// <summary>A usable setup: a bound switch, or Standard, which binds nothing.</summary>
    public bool HasBinding =>
        IsStandard ||
        (!string.IsNullOrEmpty(mode) &&
         mode != "Uninitialized" &&
         !string.IsNullOrEmpty(primaryPath));
}

[Serializable]
public class PlayerSave
{
    public int schemaVersion = XogoGameId.SchemaVersion;
    public string playerId = "";
    public string createdAt = "";
    public string updatedAt = "";
    public string lastPlayedAt = "";
    public string lastPlatform = "";
    public string lastGame = "";
    public int xogold;
    public string[] unlockedItemIds = new string[0];
    public PlayerSaveGames games = new PlayerSaveGames();
    public PlayerSaveSettings settings = new PlayerSaveSettings();
    public PlayerSaveCalibration inputCalibration = new PlayerSaveCalibration();

    public static PlayerSave CreateNew(string playerId, string platform, DateTime utcNow)
    {
        string iso = XogoTime.ToIso(utcNow);
        return new PlayerSave
        {
            schemaVersion = XogoGameId.SchemaVersion,
            playerId = playerId ?? "",
            createdAt = iso,
            updatedAt = iso,
            lastPlayedAt = iso,
            lastPlatform = platform ?? "",
            lastGame = "",
            xogold = 0,
            unlockedItemIds = new string[0],
            games = new PlayerSaveGames(),
            settings = new PlayerSaveSettings(),
            inputCalibration = new PlayerSaveCalibration()
        };
    }
}
