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

 
    // Most board pictures aren't in git (the repository ignores *.png).
    // Unity/Tools/fetch-aac-board-images.mjs downloads any that are missing
    // from the address each board lists for them; the website build runs the
    // same script.
    private const string kFetchScript = "Tools/fetch-aac-board-images.mjs";

    // Unity started from the Hub doesn't get the shell's PATH on macOS.
    private static readonly string[] kNodeLocations =
        { "node", "/opt/homebrew/bin/node", "/usr/local/bin/node" };

    public static void FetchMissingImages()
    {
        string script = Path.GetFullPath(Path.Combine(Application.dataPath, "..", kFetchScript));
        foreach (string node in kNodeLocations)
        {
            var start = new System.Diagnostics.ProcessStartInfo(node, $"\"{script}\"")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            System.Diagnostics.Process process;
            try { process = System.Diagnostics.Process.Start(start); }
            catch (System.ComponentModel.Win32Exception) { continue; } // not at this location

            var stderr = process.StandardError.ReadToEndAsync();
            string stdout = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new UnityEditor.Build.BuildFailedException(
                    $"[OBFileListBuilder] AAC board pictures could not be downloaded:\n{stdout}{stderr.Result}");
            Debug.Log($"[OBFileListBuilder] {stdout.Trim()}");
            AssetDatabase.Refresh();
            return;
        }
        throw new UnityEditor.Build.BuildFailedException(
            "[OBFileListBuilder] Node.js is needed to download the AAC board pictures, and it wasn't found. "
            + "Install it from nodejs.org, or run `node Unity/Tools/fetch-aac-board-images.mjs` before building.");
    }

    class PreBuildHook : UnityEditor.Build.IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            FetchMissingImages();
            BuildFileList();
        }
    }
}
#endif
