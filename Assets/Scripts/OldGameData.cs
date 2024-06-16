[System.Serializable]
public class OldGameData
{
    public string UserName;
    public string saveDate;

    public int MusicGameLevel=0;
    public int[] MusicGameSequence;
    public float[] MusicGameInterval;
    public int MusicLevelVariant;

    public int FlowerGameLevel=0;
    public string primaryDevice = "";
    public string secondaryDevice = "";
    public bool CanPerformHoldAction;
    public float HoldTime;
    public float tapDuration;
    public bool isTTSOn ;
    public bool isARMode;
    public float HeightOffset = 0;
    public float DepthOffset = 0;
    public DynamicInputManager.InputMode savedInputMode;
    public bool isDesaturated;
    public bool isColorEnhenced;
}