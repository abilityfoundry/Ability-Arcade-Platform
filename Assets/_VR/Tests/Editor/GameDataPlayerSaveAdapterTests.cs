using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class GameDataPlayerSaveAdapterTests
{
    [Test]
    public void FromGameData_MapsProgressAndXogold()
    {
        var data = new GameData
        {
            xogold = 15,
            unlockedItems = new List<string> { "item-1" },
            SaveTime = "2026-02-01T12:00:00.0000000Z"
        };
        data.MonsterMashData.CurrentLevel = 2;
        data.MusicCafeData.CurrentLevel = 1;
        data.MusicCafeData.MusicLevelVariant = 1;
        data.CloudyGardenData.CurrentLevel = 3;

        PlayerSave save = GameDataPlayerSaveAdapter.FromGameData(data, "uid-1", XogoPlatform.Vr, "fr");
        Assert.AreEqual(15, save.xogold);
        Assert.AreEqual(2, save.games.monsterMash.currentLevel);
        Assert.AreEqual(1, save.games.musicCafe.currentLevel);
        Assert.AreEqual(1, save.games.musicCafe.levelVariant);
        Assert.AreEqual(3, save.games.cloudyGarden.currentLevel);
        Assert.AreEqual("fr", save.settings.locale);
        Assert.AreEqual("item-1", save.unlockedItemIds[0]);
        Assert.AreEqual("uid-1", save.playerId);
    }

    [Test]
    public void GameData_JsonUtilitySerializesXogoldAndNestedLevels()
    {
        var data = new GameData { xogold = 7 };
        data.MusicCafeData.CurrentLevel = 2;
        data.CloudyGardenData.CurrentLevel = 1;
        string json = JsonUtility.ToJson(data);
        GameData loaded = JsonUtility.FromJson<GameData>(json);
        Assert.AreEqual(7, loaded.Xogold);
        Assert.AreEqual(2, loaded.MusicCafeData.CurrentLevel);
        Assert.AreEqual(1, loaded.CloudyGardenData.CurrentLevel);
    }

    [Test]
    public void ApplyToGameData_WritesCurrentLevelsBack()
    {
        var save = PlayerSave.CreateNew("u", XogoPlatform.Flat, System.DateTime.UtcNow);
        save.xogold = 9;
        save.games.monsterMash.currentLevel = 6;
        save.unlockedItemIds = new[] { "x" };
        var data = new GameData();
        GameDataPlayerSaveAdapter.ApplyToGameData(save, data);
        Assert.AreEqual(9, data.Xogold);
        Assert.AreEqual(6, data.MonsterMashData.CurrentLevel);
        Assert.AreEqual("x", data.unlockedItems[0]);
        Assert.AreEqual("u", data.UserId);
    }
}
