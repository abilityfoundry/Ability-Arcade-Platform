using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public class PersistenceBootstrapTests
{
    private GameObject _host;

    [SetUp]
    public void SetUp()
    {
        PersistenceBootstrap.ResetForEditorTests();
        _host = new GameObject("PersistenceBootstrapTests-host");
    }

    [TearDown]
    public void TearDown()
    {
        if (_host != null)
        {
            UnityEngine.Object.DestroyImmediate(_host);
        }

        PersistenceBootstrap.ResetForEditorTests();
    }

    [Test]
    public void Configure_IsIdempotent_KeepsFirstIdentity()
    {
        var first = new BootstrapTestIdentity { PlayerId = "first", IsAuthenticated = true };
        PersistenceBootstrap.Configure(first, _host);
        Assert.IsTrue(PersistenceBootstrap.IsConfigured);
        Assert.AreSame(first, GameplayAnalytics.Identity);
        Assert.IsNotNull(CloudSyncHost.Instance);
        Assert.IsNotNull(GameplayAnalytics.Sessions);

        var second = new BootstrapTestIdentity { PlayerId = "second", IsAuthenticated = true };
        PersistenceBootstrap.Configure(second, _host);
        Assert.AreSame(first, GameplayAnalytics.Identity);
        Assert.AreNotSame(second, GameplayAnalytics.Identity);
    }

    [Test]
    public void LoadOrCreateCurrentSave_KeepsExistingNonZeroProgress()
    {
        ConfigureStores("hydrate-uid", out _);
        var save = PlayerSave.CreateNew("hydrate-uid", XogoPlatform.WebGL, new DateTime(2026, 9, 17, 6, 0, 0, DateTimeKind.Utc));
        save.xogold = 100;
        save.games.monsterMash.currentLevel = 3;
        GameplayAnalytics.Saves.Save(save);
        GameplayAnalytics.SetCurrentSave(save);

        PlayerSave resolved = PersistenceBootstrap.LoadOrCreateCurrentSave();
        Assert.AreEqual(100, resolved.xogold);
        Assert.AreEqual(3, resolved.games.monsterMash.currentLevel);
        Assert.AreSame(save, resolved);
    }

    [Test]
    public void ApplyPlayerSave_HydratesGameDataFromExistingSave()
    {
        var save = PlayerSave.CreateNew("hydrate-uid", XogoPlatform.WebGL, DateTime.UtcNow);
        save.xogold = 100;
        save.games.monsterMash.currentLevel = 3;
        var data = new GameData();

        GameDataPlayerSaveAdapter.ApplyToGameData(save, data);

        Assert.AreEqual(100, data.Xogold);
        Assert.AreEqual(3, data.MonsterMashData.CurrentLevel);
        Assert.AreEqual("hydrate-uid", data.UserId);
    }

    [Test]
    public void LoadOrCreateCurrentSave_LoadsStoreInsteadOfCreatingDefaults()
    {
        ConfigureStores("store-uid", out _);
        var save = PlayerSave.CreateNew("store-uid", XogoPlatform.Vr, new DateTime(2026, 9, 17, 6, 0, 0, DateTimeKind.Utc));
        save.xogold = 100;
        save.games.monsterMash.currentLevel = 3;
        GameplayAnalytics.Saves.Save(save);
        GameplayAnalytics.SetCurrentSave(null);

        PlayerSave resolved = PersistenceBootstrap.LoadOrCreateCurrentSave();
        Assert.AreEqual(100, resolved.xogold);
        Assert.AreEqual(3, resolved.games.monsterMash.currentLevel);
        Assert.AreEqual("store-uid", resolved.playerId);
        Assert.AreEqual(100, GameplayAnalytics.CurrentSave.xogold);
    }

    private static void ConfigureStores(string playerId, out string dir)
    {
        dir = Path.Combine(Path.GetTempPath(), "xogo-persist-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var identity = new BootstrapTestIdentity { PlayerId = playerId, IsAuthenticated = true };
        var store = new LocalJsonSaveStore(dir);
        var analytics = new LocalAnalyticsStore(dir);
        var sessions = new GameSessionTracker(identity, analytics, analytics);
        GameplayAnalytics.Configure(identity, store, analytics, sessions);
    }

    private sealed class BootstrapTestIdentity : IPlayerIdentity
    {
        public bool IsAuthenticated { get; set; }
        public string PlayerId { get; set; } = "";
    }
}
