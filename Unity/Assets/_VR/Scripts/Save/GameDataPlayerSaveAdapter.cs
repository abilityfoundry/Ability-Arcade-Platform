using System.IO;
using UnityEngine;

/// <summary>Reads the legacy `{playerId}.json` GameData blob into a PlayerSave.</summary>
public static class GameDataPlayerSaveAdapter
{
    public static string LegacyFilePath(string directory, string playerId)
    {
        return Path.Combine(directory, playerId + ".json");
    }

    public static PlayerSave TryImport(string directory, string playerId, string platform, string locale)
    {
        if (string.IsNullOrEmpty(playerId))
        {
            return null;
        }

        string path = LegacyFilePath(directory, playerId);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            string json = File.ReadAllText(path);
            GameData data = JsonUtility.FromJson<GameData>(json);
            if (data == null)
            {
                return null;
            }

            return FromGameData(data, playerId, platform, locale);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[GameDataPlayerSaveAdapter] Could not import {path}: {e.Message}");
            return null;
        }
    }

    public static PlayerSave FromGameData(GameData data, string playerId, string platform, string locale)
    {
        if (data == null)
        {
            return null;
        }

        int monster = data.MonsterMashData != null ? data.MonsterMashData.CurrentLevel : 0;
        int cafe = data.MusicCafeData != null ? data.MusicCafeData.CurrentLevel : 0;
        int variant = data.MusicCafeData != null ? data.MusicCafeData.MusicLevelVariant : 0;
        int garden = data.CloudyGardenData != null ? data.CloudyGardenData.CurrentLevel : 0;

        return LegacyProgressMapper.Map(
            playerId,
            platform,
            data.Xogold,
            data.unlockedItems,
            monster,
            cafe,
            variant,
            garden,
            data.SaveTime,
            locale);
    }

    public static void ApplyToGameData(PlayerSave save, GameData data)
    {
        if (save == null || data == null)
        {
            return;
        }

        data.Xogold = save.xogold;
        data.unlockedItems = save.unlockedItemIds != null
            ? new System.Collections.Generic.List<string>(save.unlockedItemIds)
            : new System.Collections.Generic.List<string>();

        if (data.MonsterMashData == null)
        {
            data.MonsterMashData = new MonsterMashGameData();
        }

        if (data.MusicCafeData == null)
        {
            data.MusicCafeData = new MusicCafeGameData();
        }

        if (data.CloudyGardenData == null)
        {
            data.CloudyGardenData = new CloudyGardenGamedata();
        }

        data.MonsterMashData.CurrentLevel = save.games.monsterMash.currentLevel;
        data.MusicCafeData.CurrentLevel = save.games.musicCafe.currentLevel;
        data.MusicCafeData.MusicLevelVariant = save.games.musicCafe.levelVariant;
        data.CloudyGardenData.CurrentLevel = save.games.cloudyGarden.currentLevel;
        data.SaveTime = save.updatedAt;
        data.UserId = save.playerId;
    }
}
