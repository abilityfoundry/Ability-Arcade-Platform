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
    
    public string MessageType = ""; 
    public List<string> Games = new List<string>(); 
    public List<GameControls> Controls = new List<GameControls>(); 
    public string CurrentPlaying = ""; 
    public List<string> Profiles = new List<string>(); 
    public string CurrentProfiles = ""; 
    public bool NeedKeyboard = false; 
    public List<string> TodoList = new List<string>();
    public int Timer = 0;

    public string UserId = ""; 

    public int MonsterMashLevel = 0;

    public int MusicGameLevel = 0; 
    public int[] MusicGameSequence = new int[0]; 
    public float[] MusicGameInterval = new float[0]; 
    public int MusicLevelVariant = 0;

    public int FlowerGameLevel = 0;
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
