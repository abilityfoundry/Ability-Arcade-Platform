using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SessionListWrapper
{
    public List<GameSession> items = new List<GameSession>();
}

/// <summary>
/// Local analytics: sessions are rewritten as a JSON list so endedAt can be
/// updated; events are append-only JSONL. Authenticated use only.
/// </summary>
public sealed class LocalAnalyticsStore : IGameplayEventSink, ISessionStore
{
    private readonly string _directory;

    public LocalAnalyticsStore(string directory = null)
    {
        _directory = string.IsNullOrEmpty(directory)
            ? Application.persistentDataPath
            : directory;
        Directory.CreateDirectory(_directory);
    }

    public string SessionsPath(string playerId)
    {
        return Path.Combine(_directory, XogoFileNames.SafePlayerId(playerId) + ".sessions.json");
    }

    public string EventsPath(string playerId)
    {
        return Path.Combine(_directory, XogoFileNames.SafePlayerId(playerId) + ".events.jsonl");
    }

    public void Upsert(GameSession session)
    {
        if (session == null || string.IsNullOrEmpty(session.playerId))
        {
            return;
        }

        Directory.CreateDirectory(_directory);
        string path = SessionsPath(session.playerId);
        SessionListWrapper wrapper = LoadSessions(path);
        int index = wrapper.items.FindIndex(s => s != null && s.sessionId == session.sessionId);
        if (index >= 0)
        {
            wrapper.items[index] = session;
        }
        else
        {
            wrapper.items.Add(session);
        }

        File.WriteAllText(path, JsonUtility.ToJson(wrapper, true));
    }

    public void Append(GameplayEvent evt)
    {
        if (evt == null || string.IsNullOrEmpty(evt.playerId))
        {
            return;
        }

        Directory.CreateDirectory(_directory);
        string path = EventsPath(evt.playerId);
        string line = JsonUtility.ToJson(evt);
        File.AppendAllText(path, line + "\n");
    }

    public List<GameSession> ReadSessions(string playerId)
    {
        return LoadSessions(SessionsPath(playerId)).items;
    }

    public List<GameplayEvent> ReadEvents(string playerId)
    {
        var list = new List<GameplayEvent>();
        string path = EventsPath(playerId);
        if (!File.Exists(path))
        {
            return list;
        }

        foreach (string line in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            GameplayEvent evt = JsonUtility.FromJson<GameplayEvent>(line);
            if (evt != null)
            {
                list.Add(evt);
            }
        }

        return list;
    }

    private static SessionListWrapper LoadSessions(string path)
    {
        if (!File.Exists(path))
        {
            return new SessionListWrapper();
        }

        try
        {
            SessionListWrapper wrapper = JsonUtility.FromJson<SessionListWrapper>(File.ReadAllText(path));
            if (wrapper == null || wrapper.items == null)
            {
                return new SessionListWrapper();
            }

            return wrapper;
        }
        catch (Exception e)
        {
            Debug.LogError($"[LocalAnalyticsStore] Failed to read sessions {path}: {e.Message}");
            return new SessionListWrapper();
        }
    }
}

public sealed class InMemoryAnalyticsStore : IGameplayEventSink, ISessionStore
{
    public readonly List<GameSession> Sessions = new List<GameSession>();
    public readonly List<GameplayEvent> Events = new List<GameplayEvent>();

    public void Upsert(GameSession session)
    {
        if (session == null)
        {
            return;
        }

        int index = Sessions.FindIndex(s => s.sessionId == session.sessionId);
        if (index >= 0)
        {
            Sessions[index] = session;
        }
        else
        {
            Sessions.Add(session);
        }
    }

    public void Append(GameplayEvent evt)
    {
        if (evt != null)
        {
            Events.Add(evt);
        }
    }
}
