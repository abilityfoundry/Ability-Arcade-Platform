using System.Collections.Generic;

/// <summary>
/// Maps a legacy GameData-shaped snapshot onto PlayerSave without depending
/// on the GameData type (so it can live in Xogo.Shared and be unit-tested).
/// SessionRecords are ignored: they are not current player state.
/// </summary>
public static class LegacyProgressMapper
{
    public static PlayerSave Map(
        string playerId,
        string platform,
        int xogold,
        IList<string> unlockedItems,
        int monsterLevel,
        int cafeLevel,
        int cafeVariant,
        int gardenLevel,
        string saveTime,
        string locale)
    {
        var now = System.DateTime.UtcNow;
        string created = now.ToString("o");
        if (XogoTime.TryParseIso(saveTime, out var parsed))
        {
            created = XogoTime.ToIso(parsed);
        }

        var save = PlayerSave.CreateNew(playerId, platform, now);
        save.createdAt = created;
        save.updatedAt = created;
        save.lastPlayedAt = created;
        save.xogold = xogold < 0 ? 0 : xogold;
        save.unlockedItemIds = unlockedItems != null
            ? new List<string>(unlockedItems).ToArray()
            : new string[0];
        save.games.monsterMash.currentLevel = monsterLevel;
        save.games.musicCafe.currentLevel = cafeLevel;
        save.games.musicCafe.levelVariant = cafeVariant;
        save.games.cloudyGarden.currentLevel = gardenLevel;
        if (!string.IsNullOrEmpty(locale))
        {
            save.settings.locale = locale;
        }

        return save;
    }
}
