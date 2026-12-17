using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a pending sync envelope from Phase 1 local files and applies Worker acks.
/// Does not delete local PlayerSave / sessions / events until the Worker confirms
/// the corresponding item. Duplicate uploads are therefore safe.
/// </summary>
public sealed class CloudSyncService
{
    private readonly ISaveStore _saves;
    private readonly LocalAnalyticsStore _analytics;
    private readonly CloudSyncAckStore _acks;
    private readonly ICloudSyncTransport _transport;
    private readonly Func<string> _syncUrl;

    public CloudSyncService(
        ISaveStore saves,
        LocalAnalyticsStore analytics,
        CloudSyncAckStore acks,
        ICloudSyncTransport transport,
        Func<string> syncUrl = null)
    {
        _saves = saves;
        _analytics = analytics;
        _acks = acks;
        _transport = transport;
        _syncUrl = syncUrl ?? (() => CloudSyncSettings.SyncUrl);
    }

    public CloudSyncPlan Peek(string playerId)
    {
        PlayerSave save = _saves != null ? _saves.Load(playerId) : null;
        List<GameSession> sessions = _analytics != null ? _analytics.ReadSessions(playerId) : new List<GameSession>();
        List<GameplayEvent> events = _analytics != null ? _analytics.ReadEvents(playerId) : new List<GameplayEvent>();
        CloudSyncAck ack = _acks.Load(playerId);
        return CloudSyncPlanner.Plan(save, sessions, events, ack);
    }

    public CloudSyncFlushResult Flush(string playerId, string bearerToken)
    {
        var result = new CloudSyncFlushResult();
        if (string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(bearerToken) || _transport == null)
        {
            result.Message = "missing playerId, token, or transport";
            return result;
        }

        CloudSyncPlan plan = Peek(playerId);
        if (!plan.HasPending)
        {
            result.Message = "nothing pending";
            return result;
        }

        result.Attempted = true;
        CloudSyncHttpResult http = _transport.PostJson(_syncUrl(), bearerToken, plan.ToJson());
        if (http == null || http.networkError)
        {
            result.NetworkError = true;
            result.Message = http != null ? http.networkErrorMessage : "network error";
            return result;
        }

        result.StatusCode = http.statusCode;
        if (http.statusCode != 200 && http.statusCode != 409)
        {
            result.Message = "http " + http.statusCode;
            return result;
        }

        ApplyAck(playerId, plan, http, result);
        return result;
    }

    public void ApplyAck(string playerId, CloudSyncPlan plan, CloudSyncHttpResult http, CloudSyncFlushResult result)
    {
        CloudSyncResponse parsed = null;
        try
        {
            parsed = JsonUtility.FromJson<CloudSyncResponse>(http.body);
        }
        catch (Exception e)
        {
            result.Message = "invalid response: " + e.Message;
            return;
        }

        if (parsed == null)
        {
            result.Message = "empty response";
            return;
        }

        CloudSyncAck ack = _acks.Load(playerId);
        if (parsed.save != null && parsed.save.status == "conflict")
        {
            result.SaveConflict = true;
            ack.hasUnresolvedSaveConflict = true;
            ack.conflictServerUpdatedAt = parsed.save.serverUpdatedAt ?? "";
            _acks.WriteConflict(playerId, ack.conflictServerUpdatedAt, http.body);
            Debug.LogWarning(
                "[CloudSync] PlayerSave 409 conflict. Local save was not overwritten. Server updatedAt=" +
                ack.conflictServerUpdatedAt);
        }
        else if (parsed.save != null &&
                 (parsed.save.status == "created" || parsed.save.status == "updated") &&
                 plan.Save != null)
        {
            ack.lastAckedSaveUpdatedAt = plan.Save.updatedAt;
            ack.lastAckedSaveXogold = plan.Save.xogold;
            ack.saveMadeOffline = false;
            ack.hasUnresolvedSaveConflict = false;
            ack.conflictServerUpdatedAt = "";
        }
        else if (parsed.save != null && parsed.save.status == "merged" &&
                 parsed.save.serverSave != null && plan.Save != null)
        {
            ApplyMergedSave(playerId, plan, parsed.save.serverSave, ack, result);
        }

        if (parsed.sessions != null && plan.Sessions != null)
        {
            for (int i = 0; i < parsed.sessions.Length; i++)
            {
                CloudSyncItemResult item = parsed.sessions[i];
                if (item == null || !IsAccepted(item.status))
                {
                    continue;
                }

                GameSession session = FindSession(plan.Sessions, item.sessionId);
                if (session != null)
                {
                    CloudSyncAckStore.UpsertSessionAck(ack, session);
                    result.SessionsAcked++;
                }
            }
        }

        if (parsed.events != null && plan.Events != null)
        {
            for (int i = 0; i < parsed.events.Length; i++)
            {
                CloudSyncItemResult item = parsed.events[i];
                if (item == null || !IsAccepted(item.status))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(item.eventId))
                {
                    CloudSyncAckStore.AddEventAck(ack, item.eventId);
                    result.EventsAcked++;
                }
            }
        }

        _acks.Save(playerId, ack);
        result.Message = result.SaveConflict ? "save conflict; analytics ingested" : "ok";
    }

    /// <summary>
    /// The Worker merged our save with a newer server copy. Play from the merge
    /// from now on. If the game saved again while the request was out, keep
    /// that newer local save instead and send it again on the same base, with
    /// the coins already counted: the Worker merges it again (levels, unlocks
    /// and settings merge the same way twice; only coins count changes).
    /// </summary>
    private void ApplyMergedSave(string playerId, CloudSyncPlan plan, PlayerSave merged, CloudSyncAck ack,
        CloudSyncFlushResult result)
    {
        merged.playerId = playerId;
        PlayerSave local = _saves != null ? _saves.Load(playerId) : null;
        bool savedWhileSending = local != null && local.updatedAt != plan.Save.updatedAt;
        ack.saveMadeOffline = false;
        ack.hasUnresolvedSaveConflict = false;
        ack.conflictServerUpdatedAt = "";
        if (savedWhileSending)
        {
            ack.lastAckedSaveXogold = plan.Save.xogold;
            return;
        }

        _saves?.Save(merged);
        ack.lastAckedSaveUpdatedAt = merged.updatedAt;
        ack.lastAckedSaveXogold = merged.xogold;
        result.AdoptedSave = merged;
    }

    private static bool IsAccepted(string status)
    {
        return status == "inserted" || status == "updated" || status == "unchanged" || status == "duplicate";
    }

    private static GameSession FindSession(GameSession[] sessions, string sessionId)
    {
        if (sessions == null || string.IsNullOrEmpty(sessionId))
        {
            return null;
        }

        for (int i = 0; i < sessions.Length; i++)
        {
            if (sessions[i] != null && sessions[i].sessionId == sessionId)
            {
                return sessions[i];
            }
        }

        return null;
    }
}

public sealed class RecordingCloudSyncTransport : ICloudSyncTransport
{
    public readonly List<string> Bodies = new List<string>();
    public readonly List<string> Tokens = new List<string>();
    public CloudSyncHttpResult NextResult = new CloudSyncHttpResult { statusCode = 200, body = "{}" };
    public bool FailNetwork;

    public CloudSyncHttpResult PostJson(string url, string bearerToken, string jsonBody)
    {
        Tokens.Add(bearerToken);
        Bodies.Add(jsonBody);
        if (FailNetwork)
        {
            return new CloudSyncHttpResult
            {
                networkError = true,
                networkErrorMessage = "offline"
            };
        }

        return NextResult;
    }
}
