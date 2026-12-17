using System;
using System.Collections.Generic;
using Unity.VisualScripting;



/// <summary>
/// One button the Caretaker app shows. <see cref="Key"/> is what the app sends
/// back (Last, Next, Select, Hit); <see cref="Label"/> is the name on the button,
/// so a game can call its own Select "Rain" while it means the same thing.
/// </summary>
[System.Serializable]
public class RemoteControl
{
    public string Key;
    public string Label;

    public RemoteControl(string key, string label = null)
    {
        Key = key;
        Label = label ?? key;
    }
}
[System.Serializable]
public class MonsterMashSessionRecord
{
    public string Timestamp;
    public float CompletionTime;
    public float Accuracy;
    public int Attempts;
    public List<string> FailureColors;
    public MonsterMashSessionRecord(float completionTime, int attempts, List<String> failureColors)
    {
        CompletionTime = completionTime;
        Attempts = attempts;
        Timestamp = DateTime.UtcNow.ToString("o");
        FailureColors = failureColors;
    }
}

[System.Serializable]
public class MonsterMashLevelDataEntry
{
    public int LevelID;
    public List<MonsterMashSessionRecord> SessionRecords = new List<MonsterMashSessionRecord>();

    public MonsterMashLevelDataEntry(int levelID)
    {
        LevelID = levelID;
    }
}

[System.Serializable]
public class MonsterMashGameData
{
    public int CurrentLevel = 0;
 
    public List<MonsterMashLevelDataEntry> Levels = new List<MonsterMashLevelDataEntry>();

    public MonsterMashLevelDataEntry GetLevelData(int levelID)
    {
  
        var levelData = Levels.Find(l => l.LevelID == levelID);
        if (levelData == null)
        {
            levelData = new MonsterMashLevelDataEntry(levelID);
            Levels.Add(levelData);
        }
        return levelData;
    }
}
[System.Serializable]
public class MusicCafeGameData
{
    public int CurrentLevel = 0;
    public int[] MusicGameSequence = new int[0];
    public float[] MusicGameInterval = new float[0];
    public int MusicLevelVariant = 0;

    public List<MusicCafeLevelDataEntry> Levels = new List<MusicCafeLevelDataEntry>();

    public MusicCafeLevelDataEntry GetLevelData(int levelID)
    {

        var levelData = Levels.Find(l => l.LevelID == levelID);
        if (levelData == null)
        {
            levelData = new MusicCafeLevelDataEntry(levelID);
            Levels.Add(levelData);
        }
        return levelData;
    }
}
[System.Serializable]
public class MusicCafeSessionRecord
{
    public string Timestamp;
    public float CompletionTime;
    public float Accuracy;
    public int Attempts;
    public List<int> AttemptsResult;
    public MusicCafeSessionRecord(float completionTime, int attempts, List<int> attemptsResult)
    {
        CompletionTime = completionTime;
        Attempts = attempts;
        Timestamp = DateTime.UtcNow.ToString("o");
        AttemptsResult = attemptsResult;
    }

}
[System.Serializable]
public class MusicCafeLevelDataEntry
{
    public int LevelID;
    public List<MusicCafeSessionRecord> SessionRecords = new List<MusicCafeSessionRecord>();

    public MusicCafeLevelDataEntry(int levelID)
    {
        LevelID = levelID;
    }

}


[System.Serializable]
public class CloudyGardenGamedata
{
    public int CurrentLevel = 0;
}
[System.Serializable]
public class GameData
{
    
    public string MessageType = ""; 
    public List<string> Games = new List<string>(); 
    // The app's buttons for what is on screen now; resent whenever they change.
    public List<RemoteControl> CurrentControls = new List<RemoteControl>();
    // False in the calibration scene until the player has calibrated: leaving it
    // then would leave them with no controls, so the app may not switch games.
    public bool CanSwitchGame = true;
    public string CurrentPlaying = ""; 
    public List<String> Profiles = new List<String>(); 
    public string CurrentProfiles; 
    public bool NeedKeyboard = false; 
    public int Timer = 0;

    public string UserId = "";



    public List<string> unlockedItems = new List<string>();
    public MonsterMashGameData MonsterMashData = new MonsterMashGameData();
    public MusicCafeGameData MusicCafeData = new MusicCafeGameData();
    public CloudyGardenGamedata CloudyGardenData = new CloudyGardenGamedata();
    public int xogold;
    public int Xogold
    {
        get { return xogold; }
        set
        {
            if (value >= 0)
            {
                xogold = value;
            }
        }
    }
   
  
 
    public string primaryDevice = ""; 
    public string secondaryDevice = ""; 
    public bool CanPerformHoldAction = false;
    public float HoldTime = 0f; 
    public float tapDuration = 0f;
    public bool isTTSOn = false;       
    public bool isARMode = false;  
    public float HeightOffset = 0f; 
    public float DepthOffset = 0f;
    public bool isDesaturated = false; 
    public bool isColorEnhenced = false;
    public string SaveTime;

    public GameData()
    {
        SaveTime = DateTime.UtcNow.ToString("o");

    }

}


[System.Serializable]
public class MessageData
{
    public string MessageType;
    public GameData GameData;
    public String Value;
}

/// <summary>MessageType "Pairing": the key an app uses to come back in locally (LocalPairings).</summary>
[Serializable]
public class PairingMessage
{
    public string pairingId;
    public string key;
    public string playerId;
}

/// <summary>
/// MessageType "AacRequest": a request the server couldn't be reached for,
/// sent to the connected app. The same task id is uploaded later.
/// </summary>
[Serializable]
public class LocalAacRequest
{
    public string taskId;
    public string playerId;
    public string playerName;
    public string category;
    public string text;
    public string details;
    public string createdAt;
}
