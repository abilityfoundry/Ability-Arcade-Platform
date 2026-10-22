using System;
using System.Collections.Generic;
using Unity.VisualScripting;



[System.Serializable]
public class GameControls
{
    public List<string> Keys;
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
    public List<CloudyGardenLevelDataEntry> Levels = new List<CloudyGardenLevelDataEntry>();

    public CloudyGardenLevelDataEntry GetLevelData(int levelID)
    {

        var levelData = Levels.Find(l => l.LevelID == levelID);
        if (levelData == null)
        {
            levelData = new CloudyGardenLevelDataEntry(levelID);
            Levels.Add(levelData);
        }
        return levelData;
    }
}
[System.Serializable]
public class CloudyGardenSessionRecord
{
    public string Timestamp;
    public float CompletionTime;
    public float Accuracy;
    public int Attempts;
    public int WasteAttempts;
    public List<int> AttemptsResult;
    public CloudyGardenSessionRecord(float completionTime, int attempts, int wastedAttempts)
    {
        CompletionTime = completionTime;
        Attempts = attempts;
        WasteAttempts = wastedAttempts;
        Timestamp = DateTime.UtcNow.ToString("o");

    }
}
[System.Serializable]
public class CloudyGardenLevelDataEntry
{
    public int LevelID;
    public List<CloudyGardenSessionRecord> SessionRecords = new List<CloudyGardenSessionRecord>();

    public CloudyGardenLevelDataEntry(int levelID)
    {
        LevelID = levelID;
    }
}
[System.Serializable]
public class GameData
{
    
    public string MessageType = ""; 
    public List<string> Games = new List<string>(); 
    public List<GameControls> Controls = new List<GameControls>(); 
    public string CurrentPlaying = ""; 
    public List<String> Profiles = new List<String>(); 
    public string CurrentProfiles; 
    public bool NeedKeyboard = false; 
    public List<string> TodoList = new List<string>();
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
