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

    [Test]
    public void Envelope_SendsTheSaveBase_FromTheLastServerCopy()
    {
        var acks = new CloudSyncAckStore(_dir);
        var ack = acks.Load("p1");
        ack.lastAckedSaveUpdatedAt = "2026-12-16T10:00:00.000Z";
        ack.lastAckedSaveXogold = 10;
        ack.saveMadeOffline = true;
        acks.Save("p1", ack);
        var save = PlayerSave.CreateNew("p1", XogoPlatform.Vr, new DateTime(2026, 12, 16, 10, 5, 0, DateTimeKind.Utc));

        CloudSyncPlan plan = CloudSyncPlanner.Plan(save, null, null, acks.Load("p1"));
        StringAssert.Contains(
            "\"saveBase\":{\"updatedAt\":\"2026-12-16T10:00:00.000Z\",\"xogold\":10,\"offline\":true}",
            plan.ToJson("p1"));
        StringAssert.DoesNotContain("saveBase", new CloudSyncPlan().ToJson("p1"));
    }

    [Test]
    public void Flush_Accepted_RemembersTheCoinsAndClearsOffline()
    {
        var saves = new LocalJsonSaveStore(_dir);
        var acks = new CloudSyncAckStore(_dir);
        var ack = acks.Load("p1");
        ack.saveMadeOffline = true;
        acks.Save("p1", ack);
        var transport = new RecordingCloudSyncTransport { NextResult = OkBody("updated", "sess-1", "inserted", "evt-1", "inserted") };
        var service = new CloudSyncService(saves, new LocalAnalyticsStore(_dir), acks, transport, () => "http://example/v1/sync");
        var save = PlayerSave.CreateNew("p1", XogoPlatform.Vr, new DateTime(2026, 12, 16, 10, 5, 0, DateTimeKind.Utc));
        save.xogold = 14;
        saves.Save(save);

        service.Flush("p1", "token");
        Assert.AreEqual(save.updatedAt, acks.Load("p1").lastAckedSaveUpdatedAt);
        Assert.AreEqual(14, acks.Load("p1").lastAckedSaveXogold);
        Assert.IsFalse(acks.Load("p1").saveMadeOffline);
    }

    [Test]
    public void Flush_Merged_PlaysFromTheMergedSave()
    {
        var saves = new LocalJsonSaveStore(_dir);
        var acks = new CloudSyncAckStore(_dir);
        var transport = new RecordingCloudSyncTransport { NextResult = Merged(level: 5, xogold: 30, updatedAt: "2026-12-16T10:20:00.000Z") };
        var service = new CloudSyncService(saves, new LocalAnalyticsStore(_dir), acks, transport, () => "http://example/v1/sync");
        var save = PlayerSave.CreateNew("p1", XogoPlatform.Vr, new DateTime(2026, 12, 16, 10, 20, 0, DateTimeKind.Utc));
        save.games.monsterMash.currentLevel = 3;
        save.xogold = 10;
        saves.Save(save);

        CloudSyncFlushResult result = service.Flush("p1", "token");
        Assert.IsNotNull(result.AdoptedSave);
        Assert.IsFalse(result.SaveConflict);
        Assert.AreEqual(5, saves.Load("p1").games.monsterMash.currentLevel);
        Assert.AreEqual(30, saves.Load("p1").xogold);
        Assert.AreEqual("2026-12-16T10:20:00.000Z", acks.Load("p1").lastAckedSaveUpdatedAt);
        Assert.AreEqual(30, acks.Load("p1").lastAckedSaveXogold);
        Assert.IsFalse(service.Peek("p1").HasPending);
    }

    [Test]
    public void Flush_Merged_WhileTheGameSavedAgain_KeepsTheNewerLocalSaveAndSendsItOnTheSameBase()
    {
        var saves = new LocalJsonSaveStore(_dir);
        var acks = new CloudSyncAckStore(_dir);
        var ack = acks.Load("p1");
        ack.lastAckedSaveUpdatedAt = "2026-12-16T10:00:00.000Z";
        ack.lastAckedSaveXogold = 10;
        acks.Save("p1", ack);
        var sent = PlayerSave.CreateNew("p1", XogoPlatform.Vr, new DateTime(2026, 12, 16, 10, 20, 0, DateTimeKind.Utc));
        sent.xogold = 15;
        saves.Save(sent);

        // While the request is out, the game finishes a level and saves again.
        var transport = new SavesDuringRequestTransport(() =>
        {
            var newer = saves.Load("p1");
            newer.xogold = 17;
            newer.updatedAt = "2026-12-16T10:21:00.000Z";
            saves.Save(newer);
        }, Merged(level: 5, xogold: 35, updatedAt: "2026-12-16T10:20:00.000Z"));
        var service = new CloudSyncService(saves, new LocalAnalyticsStore(_dir), acks, transport, () => "http://example/v1/sync");

        CloudSyncFlushResult result = service.Flush("p1", "token");
        Assert.IsNull(result.AdoptedSave);
        Assert.AreEqual(17, saves.Load("p1").xogold);
        // Same base, coins already counted up to what was sent: the Worker adds only the 2 new ones.
        Assert.AreEqual("2026-12-16T10:00:00.000Z", acks.Load("p1").lastAckedSaveUpdatedAt);
        Assert.AreEqual(15, acks.Load("p1").lastAckedSaveXogold);
        CloudSyncPlan next = service.Peek("p1");
        Assert.AreEqual(17, next.Save.xogold);
        Assert.AreEqual(15, next.SaveBase.xogold);
    }

    private static CloudSyncHttpResult Merged(int level, int xogold, string updatedAt)
    {
        var merged = PlayerSave.CreateNew("p1", XogoPlatform.WebGL, new DateTime(2026, 12, 16, 9, 0, 0, DateTimeKind.Utc));
        merged.games.monsterMash.currentLevel = level;
        merged.xogold = xogold;
        merged.updatedAt = updatedAt;
        return new CloudSyncHttpResult
        {
            statusCode = 200,
            body = "{\"save\":{\"status\":\"merged\",\"serverUpdatedAt\":\"" + updatedAt + "\",\"serverSave\":" +
                   JsonUtility.ToJson(merged) + "},\"sessions\":[],\"events\":[]}"
        };
    }

    private sealed class SavesDuringRequestTransport : ICloudSyncTransport
    {
        private readonly Action _during;
        private readonly CloudSyncHttpResult _result;

        public SavesDuringRequestTransport(Action during, CloudSyncHttpResult result)
        {
            _during = during;
            _result = result;
        }

        public CloudSyncHttpResult PostJson(string url, string bearerToken, string jsonBody)
        {
            _during();
            return _result;
        }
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
