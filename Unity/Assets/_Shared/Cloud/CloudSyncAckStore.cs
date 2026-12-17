using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public sealed class CloudSyncAckStore
{
    private readonly string _directory;

    public CloudSyncAckStore(string directory = null)
    {
        _directory = string.IsNullOrEmpty(directory)
            ? Application.persistentDataPath
            : directory;
        Directory.CreateDirectory(_directory);
    }

    public string AckPath(string playerId)
    {
        return Path.Combine(_directory, XogoFileNames.SafePlayerId(playerId) + ".cloudsync.ack.json");
    }

    public string ConflictPath(string playerId)
    {
        return Path.Combine(_directory, XogoFileNames.SafePlayerId(playerId) + ".save.conflict.json");
    }

    public CloudSyncAck Load(string playerId)
    {
        string path = AckPath(playerId);
        if (!File.Exists(path))
        {
            return new CloudSyncAck();
        }

        try
        {
            CloudSyncAck ack = JsonUtility.FromJson<CloudSyncAck>(File.ReadAllText(path));
            if (ack == null)
            {
                return new CloudSyncAck();
            }

            if (ack.ackedEventIds == null)
            {
                ack.ackedEventIds = new string[0];
            }

            if (ack.sessions == null)
            {
                ack.sessions = new CloudSyncSessionAck[0];
            }

            return ack;
        }
        catch (Exception e)
        {
            Debug.LogError("[CloudSyncAckStore] Failed to read ack file: " + e.Message);
            return new CloudSyncAck();
        }
    }

    public void Save(string playerId, CloudSyncAck ack)
    {
        if (string.IsNullOrEmpty(playerId) || ack == null)
        {
            return;
        }

        Directory.CreateDirectory(_directory);
        File.WriteAllText(AckPath(playerId), JsonUtility.ToJson(ack, true));
    }

    public void WriteConflict(string playerId, string serverUpdatedAt, string responseJson)
    {
        if (string.IsNullOrEmpty(playerId))
        {
            return;
        }

        Directory.CreateDirectory(_directory);
        var record = new CloudSyncConflictRecord
        {
            serverUpdatedAt = serverUpdatedAt ?? "",
            recordedAt = XogoTime.ToIso(DateTime.UtcNow),
            responseJson = responseJson ?? ""
        };
        File.WriteAllText(ConflictPath(playerId), JsonUtility.ToJson(record, true));
    }

    public static bool IsEventAcked(CloudSyncAck ack, string eventId)
    {
        if (ack == null || ack.ackedEventIds == null || string.IsNullOrEmpty(eventId))
        {
            return false;
        }

        for (int i = 0; i < ack.ackedEventIds.Length; i++)
        {
            if (ack.ackedEventIds[i] == eventId)
            {
                return true;
            }
        }

        return false;
    }

    public static string SessionFingerprint(GameSession session)
    {
        if (session == null)
        {
            return "";
        }

        return session.sessionId + "|" + (session.endedAt ?? "") + "|" +
               session.durationSec.ToString("R") + "|" + (session.result ?? "") + "|" +
               (session.hasDuration ? "1" : "0");
    }

    public static bool IsSessionAcked(CloudSyncAck ack, GameSession session)
    {
        if (ack == null || ack.sessions == null || session == null)
        {
            return false;
        }

        string fingerprint = SessionFingerprint(session);
        for (int i = 0; i < ack.sessions.Length; i++)
        {
            CloudSyncSessionAck item = ack.sessions[i];
            if (item != null && item.sessionId == session.sessionId && item.fingerprint == fingerprint)
            {
                return true;
            }
        }

        return false;
    }

    public static void AddEventAck(CloudSyncAck ack, string eventId)
    {
        if (ack == null || string.IsNullOrEmpty(eventId) || IsEventAcked(ack, eventId))
        {
            return;
        }

        var list = new List<string>(ack.ackedEventIds ?? new string[0]) { eventId };
        ack.ackedEventIds = list.ToArray();
    }

    public static void UpsertSessionAck(CloudSyncAck ack, GameSession session)
    {
        if (ack == null || session == null || string.IsNullOrEmpty(session.sessionId))
        {
            return;
        }

        string fingerprint = SessionFingerprint(session);
        var list = new List<CloudSyncSessionAck>(ack.sessions ?? new CloudSyncSessionAck[0]);
        int index = list.FindIndex(s => s != null && s.sessionId == session.sessionId);
        var item = new CloudSyncSessionAck { sessionId = session.sessionId, fingerprint = fingerprint };
        if (index >= 0)
        {
            list[index] = item;
        }
        else
        {
            list.Add(item);
        }

        ack.sessions = list.ToArray();
    }
}

[Serializable]
public class CloudSyncConflictRecord
{
    public string serverUpdatedAt = "";
    public string recordedAt = "";
    public string responseJson = "";
}

public static class CloudSyncJson
{
    [Serializable] private sealed class PlayerIdField { public string playerId; }

    public static string BuildEnvelope(PlayerSave save, GameSession[] sessions, GameplayEvent[] events,
        string playerId = null, CloudSyncSaveBase saveBase = null)
    {
        var sb = new StringBuilder();
        sb.Append('{');
        bool first = true;
        if (!string.IsNullOrEmpty(playerId))
        {
            string field = JsonUtility.ToJson(new PlayerIdField { playerId = playerId });
            sb.Append(field, 1, field.Length - 2);
            first = false;
        }
        if (save != null)
        {
            if (!first) sb.Append(',');
            sb.Append("\"save\":");
            sb.Append(JsonUtility.ToJson(save));
            if (saveBase != null)
            {
                sb.Append(",\"saveBase\":");
                sb.Append(JsonUtility.ToJson(saveBase));
            }
            first = false;
        }

        if (!first)
        {
            sb.Append(',');
        }

        sb.Append("\"sessions\":[");
        AppendArray(sb, sessions);
        sb.Append("],\"events\":[");
        AppendArray(sb, events);
        sb.Append("]}");
        return sb.ToString();
    }

    private static void AppendArray<T>(StringBuilder sb, T[] items)
    {
        if (items == null || items.Length == 0)
        {
            return;
        }

        for (int i = 0; i < items.Length; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }

            sb.Append(JsonUtility.ToJson(items[i]));
        }
    }
}
