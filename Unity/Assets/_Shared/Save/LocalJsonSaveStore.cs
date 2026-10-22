using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Writes PlayerSave as pretty JSON under persistentDataPath.</summary>
public sealed class LocalJsonSaveStore : ISaveStore
{
    private readonly string _directory;

    public LocalJsonSaveStore(string directory = null)
    {
        _directory = string.IsNullOrEmpty(directory)
            ? Application.persistentDataPath
            : directory;
        Directory.CreateDirectory(_directory);
    }

    public static string FileName(string playerId)
    {
        return XogoFileNames.SafePlayerId(playerId) + ".playersave.json";
    }

    public string FilePath(string playerId)
    {
        return Path.Combine(_directory, FileName(playerId));
    }

    public bool Exists(string playerId)
    {
        return !string.IsNullOrEmpty(playerId) && File.Exists(FilePath(playerId));
    }

    public PlayerSave Load(string playerId)
    {
        if (string.IsNullOrEmpty(playerId))
        {
            return null;
        }

        string path = FilePath(playerId);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            string json = File.ReadAllText(path);
            PlayerSave save = JsonUtility.FromJson<PlayerSave>(json);
            if (save == null)
            {
                return null;
            }

            save.playerId = playerId;
            if (save.games == null)
            {
                save.games = new PlayerSaveGames();
            }

            if (save.settings == null)
            {
                save.settings = new PlayerSaveSettings();
            }

            if (save.inputCalibration == null)
            {
                save.inputCalibration = new PlayerSaveCalibration();
            }

            if (save.unlockedItemIds == null)
            {
                save.unlockedItemIds = new string[0];
            }

            return save;
        }
        catch (Exception e)
        {
            Debug.LogError($"[LocalJsonSaveStore] Failed to load {path}: {e.Message}");
            return null;
        }
    }

    public void Save(PlayerSave save)
    {
        if (save == null || string.IsNullOrEmpty(save.playerId))
        {
            return;
        }

        Directory.CreateDirectory(_directory);
        string path = FilePath(save.playerId);
        string json = JsonUtility.ToJson(save, true);
        File.WriteAllText(path, json);
    }
}

public static class XogoFileNames
{
    public static string SafePlayerId(string playerId)
    {
        if (string.IsNullOrEmpty(playerId))
        {
            return "unknown";
        }

        char[] invalid = Path.GetInvalidFileNameChars();
        var chars = playerId.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            for (int j = 0; j < invalid.Length; j++)
            {
                if (chars[i] == invalid[j])
                {
                    chars[i] = '_';
                    break;
                }
            }
        }

        return new string(chars);
    }
}

/// <summary>In-memory store for tests.</summary>
public sealed class InMemorySaveStore : ISaveStore
{
    public readonly Dictionary<string, string> Files = new Dictionary<string, string>();

    public bool Exists(string playerId)
    {
        return !string.IsNullOrEmpty(playerId) && Files.ContainsKey(playerId);
    }

    public PlayerSave Load(string playerId)
    {
        if (!Exists(playerId))
        {
            return null;
        }

        return JsonUtility.FromJson<PlayerSave>(Files[playerId]);
    }

    public void Save(PlayerSave save)
    {
        if (save == null || string.IsNullOrEmpty(save.playerId))
        {
            return;
        }

        Files[save.playerId] = JsonUtility.ToJson(save);
    }
}
