using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public class CloudSyncQueueTests
{
    private string _dir;

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "xogo-cloudsync-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    [TearDown]
    public void TearDown()
    {
        if (!string.IsNullOrEmpty(_dir) && Directory.Exists(_dir))
        {
            Directory.Delete(_dir, true);
        }
    }

    [Test]
    public void Planner_IncludesUnackedSaveSessionsAndEvents()
    {
        var save = PlayerSave.CreateNew("p1", XogoPlatform.Vr, new DateTime(2026, 9, 16, 10, 0, 0, DateTimeKind.Utc));
        var session = OpenSession("p1", "sess-1");
        var evt = Event("p1", "sess-1", "evt-1");
        CloudSyncPlan plan = CloudSyncPlanner.Plan(save, new[] { session }, new[] { evt }, new CloudSyncAck());
        Assert.IsNotNull(plan.Save);
        Assert.AreEqual(1, plan.Sessions.Length);
        Assert.AreEqual(1, plan.Events.Length);
    }

    [Test]
    public void DeviceSyncEnvelope_NamesAuthenticatedPlayerAtTopLevel()
    {
        var plan = new CloudSyncPlan { Sessions = new[] { OpenSession("p1", "sess-1") } };
        StringAssert.StartsWith("{\"playerId\":\"p1\",\"sessions\":", plan.ToJson("p1"));
        StringAssert.StartsWith("{\"sessions\":", plan.ToJson());
    }

    [Test]
    public void Planner_OmitsAckedItems_UntilSessionIsUpdated()
    {
        var session = OpenSession("p1", "sess-1");
        var evt = Event("p1", "sess-1", "evt-1");
        var ack = new CloudSyncAck();
        CloudSyncAckStore.AddEventAck(ack, "evt-1");
        CloudSyncAckStore.UpsertSessionAck(ack, session);
        ack.lastAckedSaveUpdatedAt = "already";

        var save = PlayerSave.CreateNew("p1", XogoPlatform.Vr, DateTime.UtcNow);
        save.updatedAt = "already";
        CloudSyncPlan plan = CloudSyncPlanner.Plan(save, new[] { session }, new[] { evt }, ack);
        Assert.IsNull(plan.Save);
        Assert.AreEqual(0, plan.Sessions.Length);
        Assert.AreEqual(0, plan.Events.Length);

        session.endedAt = "2026-09-16T10:05:00.000Z";
        session.hasDuration = true;
        session.durationSec = 12f;
        session.result = SessionResult.Ended;
        CloudSyncPlan again = CloudSyncPlanner.Plan(null, new[] { session }, new[] { evt }, ack);
        Assert.AreEqual(1, again.Sessions.Length);
        Assert.AreEqual(0, again.Events.Length);
    }

    [Test]
    public void Flush_Offline_RetainsPendingData()
    {
        var saves = new LocalJsonSaveStore(_dir);
        var analytics = new LocalAnalyticsStore(_dir);
        var acks = new CloudSyncAckStore(_dir);
        var transport = new RecordingCloudSyncTransport { FailNetwork = true };
        var service = new CloudSyncService(saves, analytics, acks, transport, () => "http://127.0.0.1:8787/v1/sync");

        var save = PlayerSave.CreateNew("p1", XogoPlatform.Vr, DateTime.UtcNow);
        saves.Save(save);
        analytics.Upsert(OpenSession("p1", "sess-1"));
        analytics.Append(Event("p1", "sess-1", "evt-1"));

        CloudSyncFlushResult result = service.Flush("p1", "token");
        Assert.IsTrue(result.NetworkError);
        Assert.AreEqual(1, analytics.ReadEvents("p1").Count);
        Assert.IsFalse(CloudSyncAckStore.IsEventAcked(acks.Load("p1"), "evt-1"));
        CloudSyncPlan pending = service.Peek("p1");
        Assert.IsTrue(pending.HasPending);
    }

    [Test]
    public void Flush_AcksOnSuccess_AndDuplicateUploadIsSafe()
    {
        var saves = new LocalJsonSaveStore(_dir);
        var analytics = new LocalAnalyticsStore(_dir);
        var acks = new CloudSyncAckStore(_dir);
        var transport = new RecordingCloudSyncTransport
        {
            NextResult = OkBody("created", "sess-1", "inserted", "evt-1", "inserted")
        };
        var service = new CloudSyncService(saves, analytics, acks, transport, () => "http://example/v1/sync");

        var save = PlayerSave.CreateNew("p1", XogoPlatform.Vr, DateTime.UtcNow);
        saves.Save(save);
        analytics.Upsert(OpenSession("p1", "sess-1"));
        analytics.Append(Event("p1", "sess-1", "evt-1"));

        CloudSyncFlushResult first = service.Flush("p1", "bearer-token");
        Assert.IsTrue(first.Attempted);
        Assert.AreEqual(1, first.EventsAcked);
        Assert.AreEqual("bearer-token", transport.Tokens[0]);
        Assert.IsTrue(transport.Bodies[0].Contains("\"sessionId\":\"sess-1\""));

        transport.NextResult = OkBody("updated", "sess-1", "unchanged", "evt-1", "duplicate");
        CloudSyncFlushResult second = service.Flush("p1", "bearer-token");
        Assert.IsFalse(second.Attempted);
        Assert.AreEqual(1, transport.Bodies.Count);
        Assert.AreEqual(1, analytics.ReadEvents("p1").Count);
    }

    [Test]
    public void Flush_SaveConflict_StillAcksAnalytics_DoesNotOverwriteLocalSave()
    {
        var saves = new LocalJsonSaveStore(_dir);
        var analytics = new LocalAnalyticsStore(_dir);
        var acks = new CloudSyncAckStore(_dir);
        var transport = new RecordingCloudSyncTransport
        {
            NextResult = new CloudSyncHttpResult
            {
                statusCode = 409,
                body = "{\"save\":{\"status\":\"conflict\",\"serverUpdatedAt\":\"2026-09-16T12:00:00.000Z\"}," +
                       "\"sessions\":[{\"sessionId\":\"sess-1\",\"status\":\"inserted\"}]," +
                       "\"events\":[{\"eventId\":\"evt-1\",\"status\":\"inserted\"}]}"
            }
        };
        var service = new CloudSyncService(saves, analytics, acks, transport, () => "http://example/v1/sync");

        var save = PlayerSave.CreateNew("p1", XogoPlatform.Vr, new DateTime(2026, 9, 16, 9, 0, 0, DateTimeKind.Utc));
        save.xogold = 1;
        saves.Save(save);
        analytics.Upsert(OpenSession("p1", "sess-1"));
        analytics.Append(Event("p1", "sess-1", "evt-1"));

        CloudSyncFlushResult result = service.Flush("p1", "token");
        Assert.IsTrue(result.SaveConflict);
        Assert.AreEqual(1, result.SessionsAcked);
        Assert.AreEqual(1, result.EventsAcked);
        Assert.AreEqual(1, saves.Load("p1").xogold);
        Assert.IsTrue(acks.Load("p1").hasUnresolvedSaveConflict);
        Assert.IsTrue(File.Exists(acks.ConflictPath("p1")));
        Assert.IsTrue(CloudSyncAckStore.IsEventAcked(acks.Load("p1"), "evt-1"));
    }

    [Test]
    public void Flush_OpenSession_ThenLaterClose_SendsUpdate()
    {
        var fileSaves = new LocalJsonSaveStore(_dir);
        var local = new LocalAnalyticsStore(_dir);
        var acks = new CloudSyncAckStore(_dir);
        var transport = new RecordingCloudSyncTransport
        {
            NextResult = OkBody("skipped", "sess-open", "inserted", "evt-open", "inserted")
        };
        var service = new CloudSyncService(fileSaves, local, acks, transport, () => "http://example/v1/sync");

        var open = OpenSession("p1", "sess-open");
        local.Upsert(open);
        local.Append(Event("p1", "sess-open", "evt-open"));
        CloudSyncFlushResult first = service.Flush("p1", "token");
        Assert.AreEqual(1, first.SessionsAcked);

        open.endedAt = "2026-09-16T10:05:00.000Z";
        open.hasDuration = true;
        open.durationSec = 20f;
        open.result = SessionResult.Ended;
        local.Upsert(open);
        local.Append(Event("p1", "sess-open", "evt-close", GameplayEventType.SessionEnded));
        transport.NextResult = OkBody("skipped", "sess-open", "updated", "evt-close", "inserted");
        CloudSyncFlushResult second = service.Flush("p1", "token");
        Assert.AreEqual(1, second.SessionsAcked);
        Assert.AreEqual(1, second.EventsAcked);
        Assert.AreEqual(2, transport.Bodies.Count);
        Assert.IsTrue(transport.Bodies[1].Contains("\"endedAt\":\"2026-09-16T10:05:00.000Z\""));
    }

    [Test]
    public void EnvelopeJson_OmitsSaveWhenNull()
    {
        string json = CloudSyncJson.BuildEnvelope(null, new[] { OpenSession("p1", "s") }, new GameplayEvent[0]);
        Assert.IsFalse(json.Contains("\"save\":"));
        Assert.IsTrue(json.Contains("\"sessions\":["));
    }

    private static CloudSyncHttpResult OkBody(
        string saveStatus,
        string sessionId,
        string sessionStatus,
        string eventId,
        string eventStatus)
    {
        return new CloudSyncHttpResult
        {
            statusCode = 200,
            body = "{\"save\":{\"status\":\"" + saveStatus + "\"}," +
                   "\"sessions\":[{\"sessionId\":\"" + sessionId + "\",\"status\":\"" + sessionStatus + "\"}]," +
                   "\"events\":[{\"eventId\":\"" + eventId + "\",\"status\":\"" + eventStatus + "\"}]}"
        };
    }

    private static GameSession OpenSession(string playerId, string sessionId)
    {
        return new GameSession
        {
            sessionId = sessionId,
            playerId = playerId,
            game = XogoGameId.MonsterMash,
            platform = XogoPlatform.Vr,
            startedAt = "2026-09-16T10:00:00.000Z",
            endedAt = "",
            schemaVersion = 1
        };
    }

    private static GameplayEvent Event(string playerId, string sessionId, string eventId, string type = null)
    {
        return new GameplayEvent
        {
            eventId = eventId,
            playerId = playerId,
            sessionId = sessionId,
            timestamp = "2026-09-16T10:00:00.000Z",
            game = XogoGameId.MonsterMash,
            platform = XogoPlatform.Vr,
            eventType = type ?? GameplayEventType.SessionStarted,
            payloadJson = "{}",
            schemaVersion = 1
        };
    }
}
