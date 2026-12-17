using System;
using UnityEngine;

[Serializable]
public class SessionStartedPayload
{
    public int startLevel;
    public bool hasStartLevel;
}

[Serializable]
public class SessionEndedPayload
{
    public int endLevel;
    public bool hasEndLevel;
    public float durationSec;
    public string result = "";
}

[Serializable]
public class MashLevelStartedPayload
{
    public bool isTutorial;
    public string targetColor = "";
    public int targetNumber;
    public int optionCount;
    // One entry per physical slot (Slot1..Slot4), "" for a slot disabled this level.
    public string[] slotColors = new string[0];
}

[Serializable]
public class MashLevelCompletedPayload
{
    public float durationSec;
    public int attempts;
    public int failedMixCount;
    public string[] failedMixColors = new string[0];
    public int xogoldAwarded;
    public bool isTutorial;
    public string targetColor = "";
    public int targetNumber;
    public string finalResultColor = "";
}

/// <summary>One mix resolution (success or failure) within a Monster Mash level.</summary>
[Serializable]
public class MashAttemptPayload
{
    public int attemptIndex;
    public string firstColor = "";
    public string secondColor = "";
    public string resultColor = "";
    public int resultNumber;
    public string targetColor = "";
    public int targetNumber;
    public bool isMatch;
    public float elapsedSinceLevelStartSec;
    public float elapsedSinceLastAttemptSec;
    public int navPressesSinceLastAttempt;
}

[Serializable]
public class CafeLevelStartedPayload
{
    public int variant;
    public bool easyMode;
    public int noteCount;
}

[Serializable]
public class CafeLevelCompletedPayload
{
    public int variant;
    public bool easyMode;
    public float durationSec;
    public int attempts;
    public int[] hitGrades = new int[0];
    public int noteCount;
    public int notesMissedWithoutTap;
    public float easyModeScale;
    public int[] noteSequence = new int[0];
    public float[] intervalSequence = new float[0];
}

/// <summary>One note's resolution (hit or scrolled-off timeout) within a Music Café level.</summary>
[Serializable]
public class CafeNoteHitPayload
{
    public int noteIndex;
    public string noteType = "";
    public int grade;
    public float timingError;
    public float reactionTimeSec;
    public bool wasPressed;
    public float requiredTimeSec;
}

[Serializable]
public class GardenLevelStartedPayload
{
    public int flowersInLevel;
}

[Serializable]
public class GardenLevelCompletedPayload
{
    public float durationSec;
    public int attempts;
    public int rainHits;
    public int rainRepeatHits;
    public int rainMisses;
    public int rainFrogHits;
    public int flowersInLevel;
    public int flowersWatered;
}

/// <summary>Why a level ended without being finished.</summary>
public static class LevelLeaveReason
{
    public const string Replay = "replay";
    public const string LevelSelect = "level_select";
    public const string NextLevel = "next_level";
    public const string Quit = "quit";
    public const string LeftScene = "left_scene";
}

/// <summary>A level left unfinished, with how far the player got.</summary>
[Serializable]
public class GardenLevelAbandonedPayload
{
    public string reason = "";
    public float durationSec;
    public int attempts;
    public int rainHits;
    public int rainRepeatHits;
    public int rainMisses;
    public int rainFrogHits;
    public int flowersInLevel;
    public int flowersWatered;
}

[Serializable]
public class LevelPausedPayload
{
    public string reason = "";
    public float levelElapsedSec;
    public float idleSec;
}

[Serializable]
public class LevelResumedPayload
{
    public float levelElapsedSec;
    public float pausedSec;
}

/// <summary>One rain shower, written when it lands.</summary>
[Serializable]
public class GardenRainAttemptPayload
{
    public int attemptIndex;
    public float startedAtSec;
    public float landedAtSec;
    public bool cloudMoving;
    public float startCloudX;
    public float landX;
    public string result = "";
    public int nearestFlowerIndex;
    public float nearestFlowerOffsetX;
    public int nearestUnwateredFlowerIndex;
    public float nearestUnwateredFlowerOffsetX;
    public int flowersWatered;
}

/// <summary>The player started or stopped the cloud.</summary>
[Serializable]
public class GardenCloudTogglePayload
{
    public int toggleIndex;
    public float levelElapsedSec;
    public bool moving;
    public float cloudX;
    public int nearestUnwateredFlowerIndex;
    public float nearestUnwateredFlowerOffsetX;
}

[Serializable]
public class GardenFlowerBloomedPayload
{
    public int flowerIndex;
    public float levelElapsedSec;
    public int attemptsSoFar;
    public int flowersWatered;
    public int flowersInLevel;
}

/// <summary>One player input during a session and what it was aimed at.</summary>
[Serializable]
public class InputActionPayload
{
    public string action = "";
    public float heldSec;
    public string target = "";
    public string gameInputMode = "";
    public string inputScheme = "";
    public string device = "";
}

/// <summary>The setup a session was played with.</summary>
[Serializable]
public class SessionContextPayload
{
    public int screenWidth;
    public int screenHeight;
    public string operatingSystem = "";
    public string deviceModel = "";
    public string graphicsDevice = "";
    public bool isCalibrated;
    public string inputScheme = "";
    public string inputMode = "";
    public float holdTime;
    public float tapWindow;
    public string primaryPath = "";
    public string primaryDevice = "";
    public string secondaryPath = "";
    public string secondaryDevice = "";
    public string locale = "";
    public bool narrationOn;
    public bool arMode;
    public bool desaturated;
    public bool contrastEnhanced;
}

[Serializable]
public class RunnerRunCompletedPayload
{
    public float durationSec;
    public int distance;
    public int score;
    public int healthRemaining;
    public int waterRemaining;
    public int coinsCollected;
    public int obstaclesHit;
    public int jumps;
    public int laneSwitches;
    public int bulletsFired;
    public int ufoKills;
    public int eagleHits;
    public float[] eagleHitAccuracies = new float[0];
}

[Serializable]
public class ContentUnlockedPayload
{
    public string itemId = "";
    public int price;
    public int xogoldAfter;
}

[Serializable]
public class XogoldChangedPayload
{
    public int delta;
    public string reason = "";
    public int xogoldAfter;
}

public static class EventPayloadJson
{
    public static string From(object payload)
    {
        if (payload == null)
        {
            return "{}";
        }

        string json = JsonUtility.ToJson(payload);
        return string.IsNullOrEmpty(json) ? "{}" : json;
    }
}
