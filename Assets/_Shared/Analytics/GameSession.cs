using System;

[Serializable]
public class GameSession
{
    public string sessionId = "";
    public string playerId = "";
    public string game = "";
    public string platform = "";
    public string startedAt = "";
    public string endedAt = "";
    public float durationSec;
    public bool hasDuration;
    public int startLevel;
    public bool hasStartLevel;
    public int endLevel;
    public bool hasEndLevel;
    public string result = "";
    public int schemaVersion = XogoGameId.SchemaVersion;
    public string appVersion = "";

    public bool IsOpen => string.IsNullOrEmpty(endedAt);
}

[Serializable]
public class GameplayEvent
{
    public string eventId = "";
    public string playerId = "";
    public string sessionId = "";
    public string timestamp = "";
    public string game = "";
    public string platform = "";
    public string eventType = "";
    public int level;
    public bool hasLevel;
    public string payloadJson = "{}";
    public int schemaVersion = XogoGameId.SchemaVersion;
}
