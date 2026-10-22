using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Recreates Noto CJK TMP fallbacks so atlas textures are real sub-assets.
/// CreateFontAsset alone leaves m_AtlasTextures as a destroyed 0×0 reference,
/// which throws MissingReferenceException in TMP_MaterialManager.GetFallbackMaterial.
/// Menu: Xogo > Repair CJK TMP Fonts
/// </summary>
public static class EnsureCjkTmpFonts
{
    private static readonly string[] OtfPaths =
    {
        "Assets/Fonts/NotoSansSC-Regular.otf",
        "Assets/Fonts/NotoSansJP-Regular.otf",
        "Assets/Fonts/NotoSansTC-Regular.otf",
    };

    [MenuItem("Xogo/Repair CJK TMP Fonts")]
    public static void Run()
    {
        var fallbacks = new List<TMP_FontAsset>();
        foreach (string otfPath in OtfPaths)
        {
            TMP_FontAsset tmp = LoadOrCreateDynamicFont(otfPath);
            if (tmp != null)
            {
                fallbacks.Add(tmp);
            }
        }

        AttachFallbacksToSettings(fallbacks);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Xogo] CJK TMP fallbacks repaired: " + fallbacks.Count);
    }

    private static TMP_FontAsset LoadOrCreateDynamicFont(string otfPath)
    {
        var source = AssetDatabase.LoadAssetAtPath<Font>(otfPath);
        if (source == null)
        {
            Debug.LogWarning("[Xogo] Missing source font: " + otfPath);
            return null;
        }

        string tmpPath = otfPath.Replace(".otf", " SDF.asset");
        string metaPath = tmpPath + ".meta";
        string meta = File.Exists(metaPath) ? File.ReadAllText(metaPath) : null;

        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(tmpPath);
        if (IsUsable(existing))
        {
            return existing;
        }

        if (existing != null)
        {
            AssetDatabase.DeleteAsset(tmpPath);
        }

        var tmp = TMP_FontAsset.CreateFontAsset(
            source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);
        tmp.name = Path.GetFileNameWithoutExtension(tmpPath);

        Texture2D atlas = tmp.atlasTexture;
        Material mat = tmp.material;

        AssetDatabase.CreateAsset(tmp, tmpPath);
        if (atlas != null)
        {
            atlas.name = tmp.name + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, tmp);
        }
        if (mat != null)
        {
            mat.name = tmp.name + " Atlas Material";
            AssetDatabase.AddObjectToAsset(mat, tmp);
        }

        if (!string.IsNullOrEmpty(meta))
        {
            File.WriteAllText(metaPath, meta);
        }

        tmp.HasCharacters("仓颉倉頡あア", out uint[] _, false, true);
        EditorUtility.SetDirty(tmp);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(tmpPath);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(tmpPath);
    }

    private static bool IsUsable(TMP_FontAsset font)
    {
        if (font == null || font.material == null)
        {
            return false;
        }
        Texture2D[] atlases = font.atlasTextures;
        if (atlases == null || atlases.Length == 0 || atlases[0] == null)
        {
            return false;
        }
        if (atlases[0].width < 64 || atlases[0].height < 64)
        {
            return false;
        }
        if (font.glyphTable != null)
        {
            for (int i = 0; i < font.glyphTable.Count; i++)
            {
                int index = font.glyphTable[i].atlasIndex;
                if (index < 0 || index >= atlases.Length || atlases[index] == null)
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static void AttachFallbacksToSettings(List<TMP_FontAsset> fallbacks)
    {
        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(
            "Assets/All Assets/TextMesh Pro/Resources/TMP Settings.asset");
        if (settings == null)
        {
            settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(
                "Assets/TextMesh Pro/Resources/TMP Settings.asset");
        }
        if (settings == null)
        {
            return;
        }

        var so = new SerializedObject(settings);
        SerializedProperty list = so.FindProperty("m_fallbackFontAssets");
        if (list == null)
        {
            return;
        }

        list.arraySize = fallbacks.Count;
        for (int i = 0; i < fallbacks.Count; i++)
        {
            list.GetArrayElementAtIndex(i).objectReferenceValue = fallbacks[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
    }
}
