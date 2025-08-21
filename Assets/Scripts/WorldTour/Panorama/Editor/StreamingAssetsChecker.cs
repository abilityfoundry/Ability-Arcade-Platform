using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;

/// <summary>
/// Editor utility to check and fix StreamingAssets structure for panorama files.
/// </summary>
public class StreamingAssetsChecker : EditorWindow
{
    [MenuItem("Tools/Panorama/Check StreamingAssets")]
    public static void ShowWindow()
    {
        GetWindow<StreamingAssetsChecker>("StreamingAssets Checker");
    }

    private void OnGUI()
    {
        GUILayout.Label("StreamingAssets Panorama Checker", EditorStyles.boldLabel);
        GUILayout.Space(10);

        if (GUILayout.Button("Check Current Structure"))
        {
            CheckCurrentStructure();
        }

        GUILayout.Space(5);
        if (GUILayout.Button("Create Missing Directories"))
        {
            CreateMissingDirectories();
        }

        GUILayout.Space(5);
        if (GUILayout.Button("List All Files in StreamingAssets"))
        {
            ListAllStreamingAssetsFiles();
        }

        GUILayout.Space(10);
        GUILayout.Label("Expected Structure:", EditorStyles.boldLabel);
        GUILayout.Label("Assets/StreamingAssets/panos/test360.jpg");
        GUILayout.Label("(or your panorama image file)");
    }

    private void CheckCurrentStructure()
    {
        string streamingAssetsPath = Application.streamingAssetsPath;
        string panosPath = Path.Combine(streamingAssetsPath, "panos");

        Debug.Log("=== StreamingAssets Structure Check ===");
        Debug.Log($"StreamingAssets path: {streamingAssetsPath}");
        Debug.Log($"StreamingAssets exists: {Directory.Exists(streamingAssetsPath)}");
        Debug.Log($"Panos directory path: {panosPath}");
        Debug.Log($"Panos directory exists: {Directory.Exists(panosPath)}");

        if (Directory.Exists(streamingAssetsPath))
        {
            var allFiles = Directory.GetFiles(streamingAssetsPath, "*", SearchOption.AllDirectories);
            Debug.Log($"Total files in StreamingAssets: {allFiles.Length}");
            
            foreach (var file in allFiles)
            {
                var relativePath = file.Replace(streamingAssetsPath, "").Replace("\\", "/");
                if (relativePath.StartsWith("/")) relativePath = relativePath.Substring(1);
                Debug.Log($"  File: {relativePath}");
            }
        }

        if (Directory.Exists(panosPath))
        {
            var panosFiles = Directory.GetFiles(panosPath, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => f.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) || 
                           f.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
                .ToArray();

            Debug.Log($"Image files in panos directory: {panosFiles.Length}");
            foreach (var file in panosFiles)
            {
                var fileName = Path.GetFileName(file);
                var fileInfo = new FileInfo(file);
                Debug.Log($"  - {fileName} ({fileInfo.Length} bytes)");
            }
        }

        // Check specifically for test360.jpg
        string testFilePath = Path.Combine(panosPath, "test360.jpg");
        Debug.Log($"test360.jpg exists: {File.Exists(testFilePath)}");
        if (File.Exists(testFilePath))
        {
            var fileInfo = new FileInfo(testFilePath);
            Debug.Log($"test360.jpg size: {fileInfo.Length} bytes");
        }
    }

    private void CreateMissingDirectories()
    {
        string streamingAssetsPath = Application.streamingAssetsPath;
        string panosPath = Path.Combine(streamingAssetsPath, "panos");

        if (!Directory.Exists(streamingAssetsPath))
        {
            Directory.CreateDirectory(streamingAssetsPath);
            Debug.Log($"Created directory: {streamingAssetsPath}");
        }

        if (!Directory.Exists(panosPath))
        {
            Directory.CreateDirectory(panosPath);
            Debug.Log($"Created directory: {panosPath}");
        }

        AssetDatabase.Refresh();
        Debug.Log("Directory creation complete. Please add your panorama images to Assets/StreamingAssets/panos/");
    }

    private void ListAllStreamingAssetsFiles()
    {
        string streamingAssetsPath = Application.streamingAssetsPath;
        
        if (!Directory.Exists(streamingAssetsPath))
        {
            Debug.LogWarning("StreamingAssets directory does not exist!");
            return;
        }

        Debug.Log("=== All Files in StreamingAssets ===");
        var allFiles = Directory.GetFiles(streamingAssetsPath, "*", SearchOption.AllDirectories);
        
        foreach (var file in allFiles.OrderBy(f => f))
        {
            var relativePath = file.Replace(streamingAssetsPath, "").Replace("\\", "/");
            if (relativePath.StartsWith("/")) relativePath = relativePath.Substring(1);
            var fileInfo = new FileInfo(file);
            Debug.Log($"{relativePath} ({fileInfo.Length} bytes)");
        }
        
        Debug.Log($"Total files: {allFiles.Length}");
    }
}

/// <summary>
/// Automatic processor to ensure StreamingAssets files are included in builds.
/// </summary>
public class StreamingAssetsProcessor : AssetPostprocessor
{
    static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        bool streamingAssetsChanged = importedAssets.Any(path => path.StartsWith("Assets/StreamingAssets/")) ||
                                      deletedAssets.Any(path => path.StartsWith("Assets/StreamingAssets/")) ||
                                      movedAssets.Any(path => path.StartsWith("Assets/StreamingAssets/"));

        if (streamingAssetsChanged)
        {
            Debug.Log("[StreamingAssetsProcessor] StreamingAssets content changed - files will be included in next build");
        }
    }
}
