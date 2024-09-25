using System;
using System.Collections.Generic;
using Unity.VisualScripting;



[System.Serializable]
public class GameControls
{
    public List<string> Keys;
}

[System.Serializable]
public class GameData
{
    public string MessageType;
    public List<string> Games;
    public List<GameControls> Controls;
    public string CurrentPlaying;
    public List<string> Profiles;
    public string CurrentProfiles;
    public bool NeedKeyboard;
    public List<string> TodoList;
    public int Timer;
    //
    public string UserName;
    public string saveDate;

    public int MusicGameLevel = 0;
    public int[] MusicGameSequence;
    public float[] MusicGameInterval;
    public int MusicLevelVariant;

    public int FlowerGameLevel = 0;
    public string primaryDevice = "";
    public string secondaryDevice = "";
    public bool CanPerformHoldAction;
    public float HoldTime;
    public float tapDuration;
    public bool isTTSOn;
    public bool isARMode;
    public float HeightOffset = 0;
    public float DepthOffset = 0;
    public DynamicInputManager.InputMode savedInputMode;
    public bool isDesaturated;
    public bool isColorEnhenced;
}
[System.Serializable]
public class MessageData
{
    public string MessageType;
    public GameData GameData;
    public String Value;
}