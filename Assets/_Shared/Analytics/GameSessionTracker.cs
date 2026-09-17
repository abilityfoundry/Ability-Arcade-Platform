using System;
using UnityEngine;

/// <summary>
/// Opens and closes play sessions. Callers must Close on normal scene
/// transitions; OnDestroy is not the definition of session end. An open
/// session with empty endedAt is valid if the process dies.
/// </summary>
public sealed class GameSessionTracker : ISessionTracker
{
    private readonly IPlayerIdentity _identity;
    private readonly ISessionStore _sessions;
    private readonly IGameplayEventSink _events;
    private readonly MonotonicUtcClock _clock;
    private readonly Func<string> _platform;
    private readonly Func<string> _appVersion;
    private GameSession _current;
    private bool _gameplayInProgress;
    private int _eventSerial;

    public GameSessionTracker(
        IPlayerIdentity identity,
        ISessionStore sessions,
        IGameplayEventSink events,
        MonotonicUtcClock clock = null,
        Func<string> platform = null,
        Func<string> appVersion = null)
    {
        _identity = identity ?? new UnauthenticatedIdentity();
        _sessions = sessions;
        _events = events;
        _clock = clock ?? new MonotonicUtcClock();
        _platform = platform ?? XogoPlatform.Current;
        _appVersion = appVersion ?? (() => Application.version);
    }

    public GameSession Current => _current;

    public bool HasActiveSession =>
        _identity != null &&
        _identity.IsAuthenticated &&
        !string.IsNullOrEmpty(_identity.PlayerId) &&
        _current != null &&
        _current.IsOpen &&
        !string.IsNullOrEmpty(_current.sessionId);

    public bool GameplayInProgress => _gameplayInProgress;

    public void SetGameplayInProgress(bool inProgress)
    {
        _gameplayInProgress = inProgress;
    }

    public bool TryOpen(string game, int? startLevel)
    {
        if (!_identity.IsAuthenticated || string.IsNullOrEmpty(_identity.PlayerId))
        {
            return false;
        }

        if (string.IsNullOrEmpty(game))
        {
            return false;
        }

        if (_current != null && _current.IsOpen && _current.game == game)
        {
            return true;
        }

        if (_current != null && _current.IsOpen)
        {
            Close(null);
        }

        DateTime started = _clock.UtcNow();
        var session = new GameSession
        {
            sessionId = Guid.NewGuid().ToString("N"),
            playerId = _identity.PlayerId,
            game = game,
            platform = _platform(),
            startedAt = XogoTime.ToIso(started),
            endedAt = "",
            result = "",
            schemaVersion = XogoGameId.SchemaVersion,
            appVersion = _appVersion() ?? ""
        };

        if (startLevel.HasValue)
        {
            session.startLevel = startLevel.Value;
            session.hasStartLevel = true;
        }

        _current = session;
        _gameplayInProgress = false;
        _sessions.Upsert(Clone(session));
        Emit(GameplayEventType.SessionStarted, game, startLevel, new SessionStartedPayload
        {
            startLevel = startLevel.GetValueOrDefault(),
            hasStartLevel = startLevel.HasValue
        });
        return true;
    }

    public void Close(int? endLevel)
    {
        if (_current == null || !_current.IsOpen)
        {
            _gameplayInProgress = false;
            _current = null;
            return;
        }

        DateTime ended = _clock.UtcNow();
        if (!XogoTime.TryParseIso(_current.startedAt, out DateTime started))
        {
            started = ended;
        }

        _current.endedAt = XogoTime.ToIso(ended);
        _current.durationSec = (float)(ended - started).TotalSeconds;
        _current.hasDuration = true;
        _current.result = _gameplayInProgress ? SessionResult.Abandoned : SessionResult.Ended;
        if (endLevel.HasValue)
        {
            _current.endLevel = endLevel.Value;
            _current.hasEndLevel = true;
        }

        _sessions.Upsert(Clone(_current));
        Emit(GameplayEventType.SessionEnded, _current.game, endLevel, new SessionEndedPayload
        {
            endLevel = endLevel.GetValueOrDefault(),
            hasEndLevel = endLevel.HasValue,
            durationSec = _current.durationSec,
            result = _current.result
        });
        _current = null;
        _gameplayInProgress = false;
    }

    public GameplayEvent Record(
        string eventType,
        string game,
        int? level,
        object payload,
        string sessionIdOverride = null)
    {
        if (!HasActiveSession || string.IsNullOrEmpty(eventType))
        {
            return null;
        }

        return Emit(eventType, game ?? _current.game, level, payload, sessionIdOverride);
    }

    private GameplayEvent Emit(
        string eventType,
        string game,
        int? level,
        object payload,
        string sessionIdOverride = null)
    {
        DateTime stamp = _clock.UtcNow();
        _eventSerial++;
        var evt = new GameplayEvent
        {
            eventId = stamp.Ticks.ToString("D20") + "-" + _eventSerial.ToString("D6"),
            playerId = _identity.PlayerId,
            sessionId = sessionIdOverride ?? _current?.sessionId ?? "",
            timestamp = XogoTime.ToIso(stamp),
            game = game ?? "",
            platform = _current != null ? _current.platform : _platform(),
            eventType = eventType,
            payloadJson = EventPayloadJson.From(payload),
            schemaVersion = XogoGameId.SchemaVersion
        };

        if (level.HasValue)
        {
            evt.level = level.Value;
            evt.hasLevel = true;
        }

        _events.Append(evt);
        return evt;
    }

    private static GameSession Clone(GameSession session)
    {
        return JsonUtility.FromJson<GameSession>(JsonUtility.ToJson(session));
    }
}
