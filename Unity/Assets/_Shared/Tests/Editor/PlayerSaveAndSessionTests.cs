using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.XR;

[InputControlLayout]
public class QuestCalibrationTestController : XRController
{
    [InputControl] public ButtonControl primaryButton { get; private set; }
    [InputControl] public ButtonControl gripPressed { get; private set; }
    [InputControl] public ButtonControl primaryTouched { get; private set; }
    [InputControl] public ButtonControl rightThumbProximity { get; private set; }
}

public sealed class TestPlayerIdentity : IPlayerIdentity
{
    public bool IsAuthenticated { get; set; } = true;
    public string PlayerId { get; set; } = "player-test";
}

public class PlayerSaveAndSessionTests
{
    [Test]
    public void QuestTouchSensorsAreNotPressButtons()
    {
        Assert.IsTrue(UniversalInput.IsNonPressSensorPath("/MetaQuestTouchPlusControllerOpenXR/primarytouched"));
        Assert.IsTrue(UniversalInput.IsNonPressSensorPath("/MetaQuestTouchPlusControllerOpenXR/thumbstickTouch"));
        Assert.IsTrue(UniversalInput.IsNonPressSensorPath("/MetaQuestTouchPlusControllerOpenXR/rightthumbproximity"));
        Assert.IsTrue(UniversalInput.IsNonPressSensorPath("/MetaQuestTouchPlusControllerOpenXR/devicepose/isTracked"));
        Assert.IsFalse(UniversalInput.IsNonPressSensorPath("/MetaQuestTouchPlusControllerOpenXR/primarybutton"));
        Assert.IsFalse(UniversalInput.IsNonPressSensorPath("/MetaQuestTouchPlusControllerOpenXR/grippressed"));
    }

    [Test]
    public void BoundActionUsesDeviceLayoutRatherThanDeviceName()
    {
        InputSystem.RegisterLayout<QuestCalibrationTestController>();
        InputDevice device = InputSystem.AddDevice(nameof(QuestCalibrationTestController),
            "MetaQuestTouchPlusControllerOpenXR");
        var action = new InputAction("CalibrationTest", InputActionType.Button);
        try
        {
            ButtonControl button = device.GetChildControl<ButtonControl>("primaryButton");
            string path = button.path;
            string binding = UniversalInput.ToBindingPath(path);
            Assert.AreEqual("<QuestCalibrationTestController>/primaryButton", binding);
            action.AddBinding(binding);
            action.Enable();
            bool bound = false;
            foreach (var control in action.controls)
            {
                if (control == button) bound = true;
            }
            Assert.IsTrue(bound);
        }
        finally
        {
            action.Dispose();
            InputSystem.RemoveDevice(device);
            InputSystem.RemoveLayout(nameof(QuestCalibrationTestController));
        }
    }

    [Test]
    public void QuestOnlyCalibratesPhysicalPressControls()
    {
        InputSystem.RegisterLayout<QuestCalibrationTestController>();
        var device = InputSystem.AddDevice<QuestCalibrationTestController>();
        try
        {
            Assert.IsTrue(UniversalInput.IsPressButton(device.GetChildControl<ButtonControl>("primaryButton")));
            Assert.IsTrue(UniversalInput.IsPressButton(device.GetChildControl<ButtonControl>("gripPressed")));
            Assert.IsFalse(UniversalInput.IsPressButton(device.GetChildControl<ButtonControl>("primaryTouched")));
            Assert.IsFalse(UniversalInput.IsPressButton(device.GetChildControl<ButtonControl>("rightThumbProximity")));
            Assert.IsFalse(UniversalInput.IsPressButton(device.isTracked));
        }
        finally
        {
            InputSystem.RemoveDevice(device);
            InputSystem.RemoveLayout(nameof(QuestCalibrationTestController));
        }
    }

    [Test]
    public void SavedQuestTouchBindingIsNotRestored()
    {
        InputProfile.Clear();
        try
        {
            InputProfile.ApplySaved(new PlayerSaveCalibration
            {
                mode = "SingleButtonHolding",
                primaryPath = "/MetaQuestTouchPlusControllerOpenXR/primarytouched"
            });
            Assert.IsFalse(InputProfile.HasPrimary);
            Assert.IsFalse(InputProfile.IsCalibrated);
        }
        finally
        {
            InputProfile.Clear();
        }
    }

    [Test]
    public void NewPlayerSave_EnablesTextToSpeechByDefaultOnVrAndFlat()
    {
        var now = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        Assert.IsTrue(PlayerSave.CreateNew("vr-player", XogoPlatform.Vr, now).settings.ttsOn);
        Assert.IsTrue(PlayerSave.CreateNew("flat-player", XogoPlatform.Flat, now).settings.ttsOn);
    }

    [Test]
    public void PlayerSave_RoundTrip_PreservesXogoldCalibrationAndProgress()
    {
        string dir = NewTempDir();
        var store = new LocalJsonSaveStore(dir);
        var save = PlayerSave.CreateNew("abc", XogoPlatform.Vr, new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));
        save.xogold = 42;
        save.unlockedItemIds = new[] { "hat" };
        save.games.monsterMash.currentLevel = 3;
        save.games.musicCafe.currentLevel = 1;
        save.games.musicCafe.levelVariant = 1;
        save.games.cloudyGarden.currentLevel = 2;
        save.settings.locale = "zh-Hans";
        save.settings.ttsOn = false;
        save.inputCalibration.mode = "DualButtonHolding";
        save.inputCalibration.holdTime = 0.4f;
        save.inputCalibration.primaryPath = "<Keyboard>/enter";
        store.Save(save);

        PlayerSave loaded = store.Load("abc");
        Assert.AreEqual(42, loaded.xogold);
        Assert.AreEqual("hat", loaded.unlockedItemIds[0]);
        Assert.AreEqual(3, loaded.games.monsterMash.currentLevel);
        Assert.AreEqual(1, loaded.games.musicCafe.levelVariant);
        Assert.AreEqual(2, loaded.games.cloudyGarden.currentLevel);
        Assert.AreEqual("zh-Hans", loaded.settings.locale);
        Assert.IsFalse(loaded.settings.ttsOn);
        Assert.AreEqual(0.4f, loaded.inputCalibration.holdTime);
        Assert.AreEqual(XogoPlatform.Vr, loaded.lastPlatform);
    }

    [Test]
    public void LegacyProgressMapper_IgnoresSessionHistory_AndMapsLevels()
    {
        PlayerSave save = LegacyProgressMapper.Map(
            "uid",
            XogoPlatform.Flat,
            10,
            new List<string> { "a" },
            4,
            2,
            1,
            5,
            "2026-05-01T00:00:00.0000000Z",
            "en");

        Assert.AreEqual(10, save.xogold);
        Assert.AreEqual(4, save.games.monsterMash.currentLevel);
        Assert.AreEqual(2, save.games.musicCafe.currentLevel);
        Assert.AreEqual(1, save.games.musicCafe.levelVariant);
        Assert.AreEqual(5, save.games.cloudyGarden.currentLevel);
        Assert.AreEqual("en", save.settings.locale);
        Assert.AreEqual("a", save.unlockedItemIds[0]);
    }

    [Test]
    public void Session_DurationIsDerivedFromStartedAndEndedAt()
    {
        var identity = new TestPlayerIdentity();
        var store = new InMemoryAnalyticsStore();
        var clock = new MonotonicUtcClock();
        var tracker = new GameSessionTracker(identity, store, store, clock, () => XogoPlatform.Vr, () => "1.0");

        Assert.IsTrue(tracker.TryOpen(XogoGameId.MonsterMash, 1));
        GameSession open = store.Sessions[0];
        Assert.IsTrue(open.IsOpen);
        Assert.IsFalse(open.hasDuration);
        Assert.AreEqual(XogoPlatform.Vr, open.platform);

        tracker.SetGameplayInProgress(false);
        tracker.Close(2);

        GameSession closed = store.Sessions[0];
        Assert.IsFalse(closed.IsOpen);
        Assert.AreEqual(SessionResult.Ended, closed.result);
        Assert.IsTrue(XogoTime.TryParseIso(closed.startedAt, out DateTime started));
        Assert.IsTrue(XogoTime.TryParseIso(closed.endedAt, out DateTime ended));
        Assert.AreEqual((float)(ended - started).TotalSeconds, closed.durationSec, 0.0001f);
        Assert.AreEqual(2, closed.endLevel);
    }

    [Test]
    public void Session_AbandonedWhenGameplayInProgress()
    {
        var store = new InMemoryAnalyticsStore();
        var tracker = new GameSessionTracker(
            new TestPlayerIdentity(), store, store, new MonotonicUtcClock(),
            () => XogoPlatform.WebGL, () => "1.0");
        tracker.TryOpen(XogoGameId.MusicCafe, 0);
        tracker.SetGameplayInProgress(true);
        tracker.Close(0);
        Assert.AreEqual(SessionResult.Abandoned, store.Sessions[0].result);
        Assert.AreEqual(XogoPlatform.WebGL, store.Sessions[0].platform);
    }

    [Test]
    public void Session_SwitchingGamesClosesPreviousThenOpensNew()
    {
        var store = new InMemoryAnalyticsStore();
        var tracker = new GameSessionTracker(
            new TestPlayerIdentity(), store, store, new MonotonicUtcClock(),
            () => XogoPlatform.Vr, () => "1.0");
        tracker.TryOpen(XogoGameId.MonsterMash, 0);
        string firstId = tracker.Current.sessionId;
        tracker.TryOpen(XogoGameId.CloudyGarden, 1);
        Assert.AreEqual(2, store.Sessions.Count);
        Assert.AreEqual(firstId, store.Sessions[0].sessionId);
        Assert.IsFalse(store.Sessions[0].IsOpen);
        Assert.AreEqual(XogoGameId.CloudyGarden, tracker.Current.game);
        Assert.AreEqual(GameplayEventType.SessionStarted, store.Events[0].eventType);
        Assert.AreEqual(GameplayEventType.SessionEnded, store.Events[1].eventType);
        Assert.AreEqual(GameplayEventType.SessionStarted, store.Events[2].eventType);
        Assert.Less(store.Events[0].timestamp, store.Events[1].timestamp);
        Assert.Less(store.Events[1].timestamp, store.Events[2].timestamp);
        Assert.Less(store.Events[0].eventId, store.Events[1].eventId);
    }

    [Test]
    public void Record_WithoutActiveSession_DoesNotWriteEvent()
    {
        var store = new InMemoryAnalyticsStore();
        var tracker = new GameSessionTracker(
            new TestPlayerIdentity(), store, store, new MonotonicUtcClock(),
            () => XogoPlatform.Vr, () => "1.0");
        Assert.IsFalse(tracker.HasActiveSession);
        Assert.IsNull(tracker.Record(GameplayEventType.XogoldChanged, "", null, new XogoldChangedPayload
        {
            delta = 10,
            reason = XogoldChangeReason.StoreUnlock,
            xogoldAfter = 10
        }));
        Assert.AreEqual(0, store.Events.Count);
        Assert.AreEqual(0, store.Sessions.Count);
    }

    [Test]
    public void Guest_DoesNotOpenSessionOrWriteEvents()
    {
        var identity = new TestPlayerIdentity { IsAuthenticated = false, PlayerId = "" };
        var store = new InMemoryAnalyticsStore();
        var tracker = new GameSessionTracker(identity, store, store);
        Assert.IsFalse(tracker.TryOpen(XogoGameId.EndlessRunner, null));
        Assert.AreEqual(0, store.Sessions.Count);
        Assert.IsNull(tracker.Record(GameplayEventType.RunStarted, XogoGameId.EndlessRunner, null, null));
        Assert.AreEqual(0, store.Events.Count);
    }

    [Test]
    public void OpenSessionSurvivesMissingClose()
    {
        var store = new InMemoryAnalyticsStore();
        var tracker = new GameSessionTracker(
            new TestPlayerIdentity(), store, store, new MonotonicUtcClock(),
            () => XogoPlatform.Vr, () => "1.0");
        tracker.TryOpen(XogoGameId.EndlessRunner, null);
        Assert.IsTrue(store.Sessions[0].IsOpen);
        Assert.IsTrue(string.IsNullOrEmpty(store.Sessions[0].endedAt));
        Assert.IsFalse(store.Sessions[0].hasStartLevel);
    }

    [Test]
    public void LocalAnalyticsStore_AppendsEventsAndUpdatesSession()
    {
        string dir = NewTempDir();
        var files = new LocalAnalyticsStore(dir);
        var tracker = new GameSessionTracker(
            new TestPlayerIdentity { PlayerId = "p1" }, files, files,
            new MonotonicUtcClock(), () => XogoPlatform.Flat, () => "9");
        tracker.TryOpen(XogoGameId.MusicCafe, 1);
        tracker.Record(GameplayEventType.LevelCompleted, XogoGameId.MusicCafe, 1, new CafeLevelCompletedPayload
        {
            attempts = 4,
            hitGrades = new[] { 3, 2, 0, 1 },
            notesMissedWithoutTap = 2,
            noteCount = 3
        });
        tracker.Close(1);

        List<GameSession> sessions = files.ReadSessions("p1");
        List<GameplayEvent> events = files.ReadEvents("p1");
        Assert.AreEqual(1, sessions.Count);
        Assert.IsFalse(sessions[0].IsOpen);
        Assert.AreEqual(XogoPlatform.Flat, sessions[0].platform);
        Assert.GreaterOrEqual(events.Count, 3);
        CafeLevelCompletedPayload payload =
            JsonUtility.FromJson<CafeLevelCompletedPayload>(events[1].payloadJson);
        Assert.AreEqual(2, payload.notesMissedWithoutTap);
        Assert.AreEqual(4, payload.attempts);
    }

    [Test]
    public void MashPayload_CopiesFailedColorsIndependently()
    {
        var colors = new List<string> { "Orange", "Purple" };
        var payload = new MashLevelCompletedPayload
        {
            attempts = 3,
            failedMixCount = colors.Count,
            failedMixColors = colors.ToArray(),
            isTutorial = true,
            xogoldAwarded = 0
        };
        colors.Clear();
        Assert.AreEqual(2, payload.failedMixColors.Length);
        Assert.AreEqual("Orange", payload.failedMixColors[0]);
        Assert.IsTrue(payload.isTutorial);
    }

    [Test]
    public void MashAttempt_And_CafeNoteHit_RoundTripThroughEvents()
    {
        string dir = NewTempDir();
        var files = new LocalAnalyticsStore(dir);
        var tracker = new GameSessionTracker(
            new TestPlayerIdentity { PlayerId = "p1" }, files, files,
            new MonotonicUtcClock(), () => XogoPlatform.WebGL, () => "9");

        tracker.TryOpen(XogoGameId.MonsterMash, 1);
        tracker.Record(GameplayEventType.MashAttempt, XogoGameId.MonsterMash, 1, new MashAttemptPayload
        {
            attemptIndex = 2,
            firstColor = "Red",
            secondColor = "Yellow",
            resultColor = "Orange",
            targetColor = "Orange",
            isMatch = true,
            elapsedSinceLevelStartSec = 12.5f,
            elapsedSinceLastAttemptSec = 4f,
            navPressesSinceLastAttempt = 3
        });
        tracker.Close(1);

        tracker.TryOpen(XogoGameId.MusicCafe, 0);
        tracker.Record(GameplayEventType.CafeNoteHit, XogoGameId.MusicCafe, 0, new CafeNoteHitPayload
        {
            noteIndex = 5,
            noteType = "So",
            grade = 3,
            timingError = 0.05f,
            reactionTimeSec = 0.8f,
            wasPressed = true,
            requiredTimeSec = 1.2f
        });

        List<GameplayEvent> events = files.ReadEvents("p1");
        GameplayEvent mashEvent = events.Find(e => e.eventType == GameplayEventType.MashAttempt);
        GameplayEvent noteEvent = events.Find(e => e.eventType == GameplayEventType.CafeNoteHit);
        Assert.IsNotNull(mashEvent);
        Assert.IsNotNull(noteEvent);

        MashAttemptPayload mashPayload = JsonUtility.FromJson<MashAttemptPayload>(mashEvent.payloadJson);
        Assert.AreEqual(2, mashPayload.attemptIndex);
        Assert.AreEqual("Red", mashPayload.firstColor);
        Assert.AreEqual("Yellow", mashPayload.secondColor);
        Assert.IsTrue(mashPayload.isMatch);
        Assert.AreEqual(3, mashPayload.navPressesSinceLastAttempt);

        CafeNoteHitPayload notePayload = JsonUtility.FromJson<CafeNoteHitPayload>(noteEvent.payloadJson);
        Assert.AreEqual(5, notePayload.noteIndex);
        Assert.AreEqual("So", notePayload.noteType);
        Assert.AreEqual(3, notePayload.grade);
        Assert.IsTrue(notePayload.wasPressed);
    }

    [Test]
    public void GameSceneCatalog_TracksFourGames_NotWorldTour()
    {
        Assert.IsTrue(GameSceneCatalog.TryGetGame("Monster Mash Flat", out string mash));
        Assert.AreEqual(XogoGameId.MonsterMash, mash);
        Assert.IsTrue(GameSceneCatalog.TryGetGame("Endless Runner", out string runner));
        Assert.AreEqual(XogoGameId.EndlessRunner, runner);
        Assert.IsFalse(GameSceneCatalog.IsTrackedGameScene("World Tour"));
        Assert.IsFalse(GameSceneCatalog.IsTrackedGameScene("Main Menu"));
        Assert.IsFalse(GameSceneCatalog.IsTrackedGameScene("Calibration Flat"));
    }

    [Test]
    public void WebsiteSessionIdentity_IsAuthenticatedOnlyAfterWorkerPlayerId()
    {
        var identity = new WebsiteSessionIdentity();
        Assert.IsFalse(identity.IsAuthenticated);
        Assert.AreEqual("", identity.PlayerId);
        identity.SetFromWorker("TQxvczb0oWTTL2elUeWP0DSFGHD2");
        Assert.IsTrue(identity.IsAuthenticated);
        Assert.AreEqual("TQxvczb0oWTTL2elUeWP0DSFGHD2", identity.PlayerId);
        identity.Clear();
        Assert.IsFalse(identity.IsAuthenticated);
    }

    [Test]
    public void WorkerMeSaveParser_ReadsPlayerIdWithoutClientSuppliedUid()
    {
        Assert.IsTrue(WorkerMeSaveParser.TryParse(
            "{\"playerId\":\"uid-from-cookie\",\"save\":null}",
            out string emptyId,
            out PlayerSave emptySave,
            out bool emptyHasSave));
        Assert.AreEqual("uid-from-cookie", emptyId);
        Assert.IsFalse(emptyHasSave);
        Assert.IsNull(emptySave);

        var save = PlayerSave.CreateNew("uid-from-cookie", XogoPlatform.WebGL, new DateTime(2026, 9, 17, 5, 0, 0, DateTimeKind.Utc));
        save.xogold = 4;
        string json = "{\"playerId\":\"uid-from-cookie\",\"save\":" + JsonUtility.ToJson(save) + "}";
        Assert.IsTrue(WorkerMeSaveParser.TryParse(json, out string playerId, out PlayerSave parsed, out bool hasSave));
        Assert.AreEqual("uid-from-cookie", playerId);
        Assert.IsTrue(hasSave);
        Assert.AreEqual(4, parsed.xogold);
        Assert.AreEqual(XogoPlatform.WebGL, parsed.lastPlatform);
    }

    [Test]
    public void GardenLevelCompleted_UsesTheSharedAttemptsField()
    {
        // The Worker's attempts column and the website dashboard both read "attempts".
        string json = EventPayloadJson.From(new GardenLevelCompletedPayload { attempts = 3 });

        StringAssert.Contains("\"attempts\":3", json);
    }

    [Test]
    public void MonotonicClock_NeverGoesBackwards()
    {
        var clock = new MonotonicUtcClock();
        DateTime a = clock.UtcNow();
        DateTime b = clock.UtcNow();
        DateTime c = clock.UtcNow();
        Assert.Greater(b, a);
        Assert.Greater(c, b);
    }

    private static string NewTempDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xogo-phase1-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }
}
