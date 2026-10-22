using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor tool to optimize panorama images for faster loading on Quest.
/// </summary>
public class PanoramaPerformanceOptimizer : EditorWindow
{
    [MenuItem("Tools/Panorama/Performance Optimizer")]
    public static void ShowWindow()
    {
        GetWindow<PanoramaPerformanceOptimizer>("Panorama Optimizer");
    }

    private void OnGUI()
    {
        GUILayout.Label("Panorama Performance Optimizer", EditorStyles.boldLabel);
        GUILayout.Space(10);

        GUILayout.Label("Optimization Tips:", EditorStyles.boldLabel);
        GUILayout.Label("• Use 2048x1024 or 4096x2048 resolution (2:1 ratio)");
        GUILayout.Label("• JPG format is faster to load than PNG");
        GUILayout.Label("• Compress images to reduce file size");
        GUILayout.Label("• Consider using FastPanoramaLoader for better performance");
        
        GUILayout.Space(10);

        if (GUILayout.Button("Optimize StreamingAssets Images"))
        {
            OptimizeStreamingAssetsImages();
        }

        GUILayout.Space(5);
        if (GUILayout.Button("Set Recommended Import Settings"))
        {
            SetRecommendedImportSettings();
        }

        GUILayout.Space(5);
        if (GUILayout.Button("Check Current Image Sizes"))
        {
            CheckImageSizes();
        }
    }

    private void OptimizeStreamingAssetsImages()
    {
        string panosPath = Path.Combine(Application.streamingAssetsPath, "Panos");
        
        if (!Directory.Exists(panosPath))
        {
            Debug.LogWarning("Panos directory not found: " + panosPath);
            return;
        }

        var imageFiles = Directory.GetFiles(panosPath, "*.jpg");
        imageFiles = System.Array.FindAll(imageFiles, file => !file.EndsWith(".meta"));

        Debug.Log($"Found {imageFiles.Length} JPG files to analyze");

        foreach (string file in imageFiles)
        {
            var fileInfo = new FileInfo(file);
            string fileName = Path.GetFileName(file);
            
            Debug.Log($"Image: {fileName}");
            Debug.Log($"  Size: {fileInfo.Length / 1024}KB");
            
            // Suggest optimizations based on file size
            if (fileInfo.Length > 2 * 1024 * 1024) // > 2MB
            {
                Debug.LogWarning($"  ⚠️ {fileName} is large ({fileInfo.Length / 1024}KB). Consider reducing resolution or compression.");
            }
            else if (fileInfo.Length > 1024 * 1024) // > 1MB
            {
                Debug.Log($"  ✓ {fileName} size is acceptable.");
            }
            else
            {
                Debug.Log($"  ✓ {fileName} is well optimized.");
            }
        }
    }

    private void SetRecommendedImportSettings()
    {
        // Find all texture assets in the project
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            
            // Skip if not a panorama-like image (check naming or size)
            if (!IsPanoramaTexture(path)) continue;
            
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            
            // Set recommended settings for panoramas
            importer.textureType = TextureImporterType.Default;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = true;
            importer.compressionQuality = 75; // Balance between quality and size
            
            // Platform-specific settings for Android (Quest)
            TextureImporterPlatformSettings androidSettings = new TextureImporterPlatformSettings();
            androidSettings.name = "Android";
            androidSettings.overridden = true;
            androidSettings.maxTextureSize = 2048; // Smaller for Quest
            androidSettings.format = TextureImporterFormat.ETC2_RGBA8Crunched;
            androidSettings.compressionQuality = 75;
            importer.SetPlatformTextureSettings(androidSettings);
            
            AssetDatabase.ImportAsset(path);
            Debug.Log($"Optimized import settings for: {Path.GetFileName(path)}");
        }
        
        AssetDatabase.Refresh();
        Debug.Log("Import settings optimization complete!");
    }

    private bool IsPanoramaTexture(string path)
    {
        string fileName = Path.GetFileName(path).ToLower();
        
        // Check for panorama-related keywords
        return fileName.Contains("360") || 
               fileName.Contains("panorama") || 
               fileName.Contains("pano") ||
               fileName.Contains("equirect") ||
               path.Contains("Panos") ||
               path.Contains("StreamingAssets");
    }

    private void CheckImageSizes()
    {
        string panosPath = Path.Combine(Application.streamingAssetsPath, "Panos");
        
        if (!Directory.Exists(panosPath))
        {
            Debug.LogWarning("Panos directory not found: " + panosPath);
            return;
        }

        var imageFiles = Directory.GetFiles(panosPath, "*.*");
        imageFiles = System.Array.FindAll(imageFiles, file => 
            file.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) || 
            file.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase));

        Debug.Log("=== Image Size Analysis ===");
        
        long totalSize = 0;
        foreach (string file in imageFiles)
        {
            var fileInfo = new FileInfo(file);
            string fileName = Path.GetFileName(file);
            long sizeKB = fileInfo.Length / 1024;
            totalSize += fileInfo.Length;
            
            string sizeCategory = sizeKB > 2048 ? "LARGE" : sizeKB > 1024 ? "MEDIUM" : "SMALL";
            Debug.Log($"{fileName}: {sizeKB}KB ({sizeCategory})");
        }
        
        Debug.Log($"Total size: {totalSize / 1024}KB ({imageFiles.Length} files)");
        Debug.Log("Recommended: Keep individual files under 1-2MB for faster Quest loading");
    }
}
