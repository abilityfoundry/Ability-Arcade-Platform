#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections.Generic;

/// <summary>
/// Generate StreamingAssets/OpenBoardPackages/filelist.json
/// </summary>
public static class OBFileListBuilder
{
    private const string kFolderName = "OpenBoardPackages";
    private const string kFileList   = "filelist.json";


    [MenuItem("OpenBoard/Build File List")]
    public static void BuildFileListMenu() => BuildFileList();

    public static void BuildFileList()
    {
        
        string root = Path.Combine(Application.streamingAssetsPath, kFolderName);
        if (!Directory.Exists(root))
        {
            Debug.LogError($"[OBFileListBuilder] Source dir not found: {root}");
            return;
        }

       
        IEnumerable<string> relPaths = Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Where(p => !p.EndsWith(".meta") && !p.EndsWith(".DS_Store"))
            .Select(p => p.Substring(root.Length + 1).Replace("\\", "/"));

       
        var json = JsonUtility.ToJson(new FileList { files = relPaths.ToList() }, prettyPrint: true);

       
        string dst = Path.Combine(root, kFileList);
        File.WriteAllText(dst, json);

        
        AssetDatabase.Refresh();

        Debug.Log($"[OBFileListBuilder] File list generated: {dst}\nContains {relPaths.Count()} files");
    }

    // Used for serialization
    [System.Serializable]
    private class FileList { public List<string> files; }

 
    class PreBuildHook : UnityEditor.Build.IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            BuildFileList();
        }
    }
}
#endif
