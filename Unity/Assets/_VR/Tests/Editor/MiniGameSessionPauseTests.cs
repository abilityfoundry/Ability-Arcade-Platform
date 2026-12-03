using System.IO;
using NUnit.Framework;
using UnityEngine;
using static InputProfile;

public class MiniGameSessionPauseTests
{
    private GameObject host;
    private TestSession session;
    private GameSessionTracker tracker;
    private InMemoryAnalyticsStore store;

    [SetUp]
    public void SetUp()
    {
        store = new InMemoryAnalyticsStore();
        var identity = new TestIdentity();
        tracker = new GameSessionTracker(identity, store, store);
        GameplayAnalytics.Configure(identity, null, null, tracker);
        Assert.IsTrue(tracker.TryOpen(XogoGameId.CloudyGarden, 0));

        host = new GameObject("Session");
        session = host.AddComponent<TestSession>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(host);
        GameplayAnalytics.Configure(null, null, null, null);
    }

    [Test]
    public void LeavingWhilePaused_RecordsAbandoned()
    {
        session.Begin();
        session.Pause();
        Assert.IsFalse(session.Running);

        tracker.Close(0);

        Assert.AreEqual(SessionResult.Abandoned, store.Sessions[store.Sessions.Count - 1].result);
    }

    [Test]
    public void ResumingAfterPause_KeepsCountingTime()
    {
        session.Begin();
        session.Pause();
        session.Resume();

        Assert.IsTrue(session.Running);
    }

    [Test]
    public void LeavingAfterFinishingTheLevel_RecordsEnded()
    {
        session.Begin();
        session.Finish();

        tracker.Close(0);

        Assert.AreEqual(SessionResult.Ended, store.Sessions[store.Sessions.Count - 1].result);
    }

    [Test]
    public void ContinueWordArt_ExistsForEveryLocale()
    {
        Assert.IsTrue(File.Exists("Assets/Images/UI_Continue.png"));
        for (int i = 1; i < XogoCopyCatalog.LocaleCodes.Length; i++)
        {
            string path = XogoLocalizedSprite.Folder + "/ui_continue_" + XogoCopyCatalog.LocaleCodes[i] + ".png";
            Assert.IsTrue(File.Exists(path), path);
        }
    }

    private sealed class TestIdentity : IPlayerIdentity
    {
        public bool IsAuthenticated => true;
        public string PlayerId => "test-player";
    }

    private sealed class TestSession : MiniGameSession<TestSession>
    {
        protected override float? SceneOffsetScale => null;
        protected override GameInputMode StartingInputMode => GameInputMode.None;
        protected override string TrackedGameId => null;

        public override void QuitToMainMenu()
        {
        }

        public bool Running => isTimerRunning;
        public void Begin() => StartTimer();
        public void Pause() => PauseTimer();
        public void Resume() => ResumeTimer();
        public void Finish() => StopTimer();
    }
}
