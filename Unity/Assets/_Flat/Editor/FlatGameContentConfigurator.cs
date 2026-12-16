using System;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

/// <summary>
/// Keeps the three Flat game scenes in separate remote Addressables groups.
/// The WebGL builder calls this before every build so the checked-in settings
/// cannot silently drift from the staged-loading runtime.
/// </summary>
public static class FlatGameContentConfigurator
{
    public const string RemoteBuildPath = "ServerData/[BuildTarget]";
    public const string RemoteLoadPath = "https://assets.abilityarcade.com/Addressables/[BuildTarget]";

    [MenuItem("Xogo/Build/Configure Flat Staged Content")]
    public static void ConfigureFromMenu()
    {
        Configure();
        Debug.Log("[FlatGameContent] Staged game groups are configured.");
    }

    /// <param name="remoteLoadPath">
    /// Where the player downloads the game bundles from. Only the local test
    /// build passes anything other than the production address.
    /// </param>
    public static void Configure(string remoteLoadPath = RemoteLoadPath)
    {
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            throw new InvalidOperationException("Addressables settings were not found.");
        }

        settings.profileSettings.SetValue(
            settings.activeProfileId,
            AddressableAssetSettings.kRemoteBuildPath,
            RemoteBuildPath);
        settings.profileSettings.SetValue(
            settings.activeProfileId,
            AddressableAssetSettings.kRemoteLoadPath,
            remoteLoadPath);

        SelectPackedPlayerBuilder(settings);

        for (int i = 0; i < FlatGameContent.SceneNames.Length; i++)
        {
            ConfigureScene(
                settings,
                FlatGameContent.SceneNames[i],
                FlatGameContent.ScenePaths[i]);
        }

        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureScene(AddressableAssetSettings settings, string sceneName, string scenePath)
    {
        string guid = AssetDatabase.AssetPathToGUID(scenePath);
        if (string.IsNullOrEmpty(guid))
        {
            throw new InvalidOperationException("Flat game scene is missing: " + scenePath);
        }

        string groupName = FlatGameContent.GroupName(sceneName);
        AddressableAssetGroup group = settings.FindGroup(groupName);
        if (group == null)
        {
            group = settings.CreateGroup(
                groupName,
                false,
                false,
                false,
                null,
                typeof(BundledAssetGroupSchema),
                typeof(ContentUpdateGroupSchema));
        }

        BundledAssetGroupSchema bundle = group.GetSchema<BundledAssetGroupSchema>();
        if (bundle == null)
        {
            bundle = group.AddSchema<BundledAssetGroupSchema>();
        }

        bundle.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
        bundle.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
        bundle.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
        bundle.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
        bundle.IncludeInBuild = true;
        bundle.UseAssetBundleCache = true;
        bundle.UseAssetBundleCrc = true;
        bundle.UseAssetBundleCrcForCachedBundles = true;
        bundle.RetryCount = 2;
        bundle.Timeout = 30;

        ContentUpdateGroupSchema updates = group.GetSchema<ContentUpdateGroupSchema>();
        if (updates == null)
        {
            updates = group.AddSchema<ContentUpdateGroupSchema>();
        }
        updates.StaticContent = false;

        AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
        entry.SetAddress(sceneName, false);

        EditorUtility.SetDirty(group);
        EditorUtility.SetDirty(bundle);
        EditorUtility.SetDirty(updates);
    }

    private static void SelectPackedPlayerBuilder(AddressableAssetSettings settings)
    {
        for (int i = 0; i < settings.DataBuilders.Count; i++)
        {
            if (settings.DataBuilders[i] is BuildScriptPackedMode)
            {
                settings.ActivePlayerDataBuilderIndex = i;
                return;
            }
        }

        throw new InvalidOperationException("Addressables Packed Mode builder was not found.");
    }
}
