using UnityEngine;

/// <summary>Parses GET /v1/me/save JSON. playerId is always taken from the Worker.</summary>
public static class WorkerMeSaveParser
{
    [System.Serializable]
    private class Envelope
    {
        public string playerId;
        public PlayerSave save;
    }

    public static bool TryParse(string json, out string playerId, out PlayerSave save, out bool hasSave)
    {
        playerId = "";
        save = null;
        hasSave = false;
        if (string.IsNullOrEmpty(json))
        {
            return false;
        }

        Envelope envelope;
        try
        {
            envelope = JsonUtility.FromJson<Envelope>(json);
        }
        catch
        {
            return false;
        }

        if (envelope == null || string.IsNullOrEmpty(envelope.playerId))
        {
            return false;
        }

        playerId = envelope.playerId;
        hasSave = JsonHasSaveObject(json);
        if (hasSave)
        {
            save = envelope.save;
            if (save != null && string.IsNullOrEmpty(save.playerId))
            {
                save.playerId = playerId;
            }
        }

        return true;
    }

    public static bool JsonHasSaveObject(string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return false;
        }

        int key = json.IndexOf("\"save\"");
        if (key < 0)
        {
            return false;
        }

        int colon = json.IndexOf(':', key + 6);
        if (colon < 0)
        {
            return false;
        }

        int i = colon + 1;
        while (i < json.Length && char.IsWhiteSpace(json[i]))
        {
            i++;
        }

        return i < json.Length && json[i] == '{';
    }
}
