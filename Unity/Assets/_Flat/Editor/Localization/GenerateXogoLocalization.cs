using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Builds Unity Localization locales and the Xogo string table from
/// <see cref="XogoCopyCatalog"/>. Menu: Xogo > Generate Localization Tables.
/// Also runnable from batchmode: -executeMethod GenerateXogoLocalization.Run
/// </summary>
public static class GenerateXogoLocalization
{
    private const string Root = "Assets/Localization";
    private const string SettingsPath = Root + "/Localization Settings.asset";
    private const string LocalesPath = Root + "/Locales";
    private const string TablesPath = Root + "/StringTables";
    private const string TableName = XogoCopy.Table;

    [MenuItem("Xogo/Generate Localization Tables")]
    public static void Run()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(LocalesPath);
        Directory.CreateDirectory(TablesPath);

        var settings = GetOrCreateSettings();
        var locales = CreateLocales();
        try
        {
            ConfigureStartup(settings);
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Xogo Localization] Startup locale selectors: " + ex.Message);
        }

        var existing = LocalizationEditorSettings.GetStringTableCollection(TableName);
        if (existing != null)
        {
            FillCollection(existing, locales);
        }
        else
        {
            var collection = LocalizationEditorSettings.CreateStringTableCollection(
                TableName, TablesPath, locales);
            FillCollection(collection, locales);
        }

        EditorUtility.SetDirty(settings);
        try
        {
            EnsureCjkFallbacks();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Xogo Localization] CJK font fallback: " + ex.Message);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Xogo Localization] String table '" + TableName + "' generated for " +
                  locales.Count + " locales, " + XogoCopyCatalog.Entries.Count + " keys.");
    }

    private static LocalizationSettings GetOrCreateSettings()
    {
        var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
        if (settings != null)
        {
            return settings;
        }

        settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<LocalizationSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }

        LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        return settings;
    }

    private static List<Locale> CreateLocales()
    {
        var list = new List<Locale>();
        for (int i = 0; i < XogoCopyCatalog.LocaleCodes.Length; i++)
        {
            string code = XogoCopyCatalog.LocaleCodes[i];
            var locale = LocalizationEditorSettings.GetLocale(code);
            if (locale == null)
            {
                locale = Locale.CreateLocale(new LocaleIdentifier(code));
                locale.name = XogoCopyCatalog.LocaleNativeNames[i] + " (" + code + ")";
                string path = LocalesPath + "/" + code + ".asset";
                AssetDatabase.CreateAsset(locale, path);
                LocalizationEditorSettings.AddLocale(locale);
            }
            list.Add(locale);
        }
        return list;
    }

    private static void ConfigureStartup(LocalizationSettings settings)
    {
        var selectors = settings.GetStartupLocaleSelectors();
        selectors.Clear();
        selectors.Add(new PlayerPrefLocaleSelector { PlayerPreferenceKey = XogoLocale.PlayerPrefKey });
        selectors.Add(new SpecificLocaleSelector { LocaleId = new LocaleIdentifier("en") });
    }

    private static void FillCollection(StringTableCollection collection, List<Locale> locales)
    {
        foreach (var pair in XogoCopyCatalog.Entries)
        {
            try
            {
                if (collection.SharedData.GetEntry(pair.Key) == null)
                {
                    collection.SharedData.AddKey(pair.Key);
                }
            }
            catch (System.Exception)
            {
                collection.SharedData.AddKey(pair.Key);
            }

            for (int i = 0; i < locales.Count; i++)
            {
                var table = collection.GetTable(locales[i].Identifier) as StringTable;
                if (table == null)
                {
                    continue;
                }
                string value = i < pair.Value.Length ? pair.Value[i] : pair.Value[0];
                table.AddEntry(pair.Key, value);
                EditorUtility.SetDirty(table);
            }
        }

        foreach (var table in collection.StringTables)
        {
            EditorUtility.SetDirty(table);
        }
        EditorUtility.SetDirty(collection.SharedData);
        EditorUtility.SetDirty(collection);
    }

    private static void EnsureCjkFallbacks()
    {
        string[] fonts =
        {
            "Assets/Fonts/NotoSansSC-Regular.otf",
            "Assets/Fonts/NotoSansJP-Regular.otf",
            "Assets/Fonts/NotoSansTC-Regular.otf",
        };
        var fallbacks = new List<TMP_FontAsset>();
        foreach (string path in fonts)
        {
            TMP_FontAsset tmp = LoadOrCreateDynamicFont(path);
            if (tmp != null)
            {
                fallbacks.Add(tmp);
            }
        }

        AttachFallbacks(
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Poppins SDF.asset"),
            fallbacks);

        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(
            "Assets/TextMesh Pro/Resources/TMP Settings.asset");
        if (settings != null)
        {
            var so = new SerializedObject(settings);
            SerializedProperty list = so.FindProperty("m_fallbackFontAssets");
            if (list != null)
            {
                foreach (var fb in fallbacks)
                {
                    bool already = false;
                    for (int i = 0; i < list.arraySize; i++)
                    {
                        if (list.GetArrayElementAtIndex(i).objectReferenceValue == fb)
                        {
                            already = true;
                            break;
                        }
                    }
                    if (already)
                    {
                        continue;
                    }
                    list.InsertArrayElementAtIndex(list.arraySize);
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = fb;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    private static TMP_FontAsset LoadOrCreateDynamicFont(string otfPath)
    {
        var source = AssetDatabase.LoadAssetAtPath<Font>(otfPath);
        if (source == null)
        {
            return null;
        }

        string tmpPath = otfPath.Replace(".otf", " SDF.asset");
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
        tmp.name = System.IO.Path.GetFileNameWithoutExtension(tmpPath);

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

        EditorUtility.SetDirty(tmp);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(tmpPath);
    }

    private static bool IsUsable(TMP_FontAsset font)
    {
        return font != null &&
               font.atlasTextures != null &&
               font.atlasTextures.Length > 0 &&
               font.atlasTextures[0] != null &&
               font.material != null;
    }

    private static void AttachFallbacks(TMP_FontAsset host, List<TMP_FontAsset> fallbacks)
    {
        if (host == null)
        {
            return;
        }
        if (host.fallbackFontAssetTable == null)
        {
            host.fallbackFontAssetTable = new List<TMP_FontAsset>();
        }

        host.fallbackFontAssetTable.RemoveAll(fb => !IsUsable(fb));
        foreach (var fb in fallbacks)
        {
            if (IsUsable(fb) && !host.fallbackFontAssetTable.Contains(fb))
            {
                host.fallbackFontAssetTable.Add(fb);
            }
        }
        EditorUtility.SetDirty(host);
    }
}
