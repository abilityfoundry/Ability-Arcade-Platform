using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps a <see cref="LocalizedWordArt"/> in every scene that uses word art, listing
/// exactly the sprites that scene uses in every language. Which sprites count as
/// word art, and their file names, come from <see cref="XogoLocalizedSprite"/>.
/// </summary>
public static class LocalizedWordArtConfigurator
{
    private const string TableObjectName = "Localized Word Art";
    private static readonly string[] SceneFolders = { "Assets/_Flat/Scenes", "Assets/_VR/Scenes" };

    [MenuItem("Xogo/Localization/Update word art in scenes")]
    public static void UpdateAllScenes()
    {
        foreach (string scenePath in AllScenes())
        {
            UpdateScene(scenePath);
        }
    }

    public static IEnumerable<string> AllScenes()
    {
        return AssetDatabase.FindAssets("t:Scene", SceneFolders).Select(AssetDatabase.GUIDToAssetPath);
    }

    /// <summary>English word-art sprite paths the scene depends on, sorted.</summary>
    public static List<string> WordArtUsedBy(string scenePath)
    {
        return AssetDatabase.GetDependencies(scenePath, true)
            .Where(path => path.EndsWith(".png") &&
                           XogoLocalizedSprite.StemBySpriteName.ContainsKey(Path.GetFileNameWithoutExtension(path)) &&
                           !path.StartsWith(XogoLocalizedSprite.Folder))
            .OrderBy(path => path)
            .ToList();
    }

    /// <summary>Variant path for an English word-art sprite in one locale.</summary>
    public static string VariantPath(string englishPath, int localeIndex)
    {
        string stem = XogoLocalizedSprite.StemBySpriteName[Path.GetFileNameWithoutExtension(englishPath)];
        return XogoLocalizedSprite.Folder + "/" + stem + "_" + XogoCopyCatalog.LocaleCodes[localeIndex] + ".png";
    }

    private static void UpdateScene(string scenePath)
    {
        List<string> used = WordArtUsedBy(scenePath);
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        LocalizedWordArt table = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<LocalizedWordArt>(true))
            .FirstOrDefault();

        if (used.Count == 0)
        {
            if (table != null)
            {
                Object.DestroyImmediate(table.gameObject);
                EditorSceneManager.SaveScene(scene);
            }
            return;
        }

        var entries = new List<LocalizedWordArt.Entry>();
        foreach (string englishPath in used)
        {
            var entry = new LocalizedWordArt.Entry
            {
                english = AssetDatabase.LoadAssetAtPath<Sprite>(englishPath),
                byLocale = new Sprite[XogoCopyCatalog.LocaleCodes.Length]
            };
            for (int i = 1; i < entry.byLocale.Length; i++)
            {
                entry.byLocale[i] = AssetDatabase.LoadAssetAtPath<Sprite>(VariantPath(englishPath, i));
                if (entry.byLocale[i] == null)
                {
                    Debug.LogWarning("[WordArt] Missing " + VariantPath(englishPath, i) + " for " + scenePath);
                }
            }
            entries.Add(entry);
        }

        if (table != null && SameEntries(table.entries, entries))
        {
            return;
        }
        if (table == null)
        {
            table = new GameObject(TableObjectName).AddComponent<LocalizedWordArt>();
            SceneManager.MoveGameObjectToScene(table.gameObject, scene);
        }
        table.entries = entries;
        EditorUtility.SetDirty(table);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[WordArt] " + scenePath + ": " + entries.Count + " word art sprite(s).");
    }

    private static bool SameEntries(List<LocalizedWordArt.Entry> a, List<LocalizedWordArt.Entry> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i].english != b[i].english || !a[i].byLocale.SequenceEqual(b[i].byLocale)) return false;
        }
        return true;
    }

    /// <summary>Unity batchmode: -executeMethod LocalizedWordArtConfigurator.BatchUpdateAndQuit</summary>
    public static void BatchUpdateAndQuit()
    {
        try
        {
            UpdateAllScenes();
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[WordArt] " + e);
            EditorApplication.Exit(1);
        }
    }
}
