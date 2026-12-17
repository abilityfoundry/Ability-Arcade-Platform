using System.Collections.Generic;

public sealed class CloudSyncPlan
{
    public PlayerSave Save;
    /// <summary>The server copy Save is built on; set whenever Save is.</summary>
    public CloudSyncSaveBase SaveBase;
    public GameSession[] Sessions = new GameSession[0];
    public GameplayEvent[] Events = new GameplayEvent[0];

    public bool HasPending =>
        Save != null ||
        (Sessions != null && Sessions.Length > 0) ||
        (Events != null && Events.Length > 0);

    public string ToJson(string playerId = null)
    {
        return CloudSyncJson.BuildEnvelope(Save, Sessions, Events, playerId, Save != null ? SaveBase : null);
    }
}

public static class CloudSyncPlanner
{
    public static CloudSyncPlan Plan(
        PlayerSave save,
        IList<GameSession> sessions,
        IList<GameplayEvent> events,
        CloudSyncAck ack)
    {
        var plan = new CloudSyncPlan();
        if (save != null &&
            (string.IsNullOrEmpty(ack?.lastAckedSaveUpdatedAt) ||
             save.updatedAt != ack.lastAckedSaveUpdatedAt))
        {
            plan.Save = save;
            plan.SaveBase = new CloudSyncSaveBase
            {
                updatedAt = ack?.lastAckedSaveUpdatedAt ?? "",
                xogold = ack != null ? ack.lastAckedSaveXogold : 0,
                offline = ack != null && ack.saveMadeOffline
            };
        }

        var pendingSessions = new List<GameSession>();
        if (sessions != null)
        {
            for (int i = 0; i < sessions.Count; i++)
            {
                GameSession session = sessions[i];
                if (session == null || string.IsNullOrEmpty(session.sessionId))
                {
                    continue;
                }

                if (!CloudSyncAckStore.IsSessionAcked(ack, session))
                {
                    pendingSessions.Add(session);
                    if (pendingSessions.Count >= CloudSyncSettings.MaxSessionsPerSync)
                    {
                        break;
                    }
                }
            }
        }

        plan.Sessions = pendingSessions.ToArray();

        var pendingEvents = new List<GameplayEvent>();
        if (events != null)
        {
            for (int i = 0; i < events.Count; i++)
            {
                GameplayEvent evt = events[i];
                if (evt == null || string.IsNullOrEmpty(evt.eventId))
                {
                    continue;
                }

                if (string.IsNullOrEmpty(evt.sessionId))
                {
                    continue;
                }

                if (!CloudSyncAckStore.IsEventAcked(ack, evt.eventId))
                {
                    pendingEvents.Add(evt);
                    if (pendingEvents.Count >= CloudSyncSettings.MaxEventsPerSync)
                    {
                        break;
                    }
                }
            }
        }

        plan.Events = pendingEvents.ToArray();
        return plan;
    }
}
