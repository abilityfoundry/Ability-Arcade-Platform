// OpenBoardLoader.cs

using System.IO;
using UnityEngine;

/// <summary>
/// Responsible for locating and loading an OpenBoard .obf file from StreamingAssets/OpenBoardPackages.
/// </summary>
public class OpenBoardLoader : MonoBehaviour
{
    [Header("Optional: Relative path under StreamingAssets to a specific .obf")]
    [Tooltip("If empty or invalid, will fall back to the first available .obf under OpenBoardPackages.")]
    public string specifiedObfRelativePath = "";

    // Full filesystem path to the selected .obf file
    public string ChosenObfFullPath;

    // Holds the deserialized OpenBoard data
    private OpenBoard _loadedBoard;


    private void Start()
    {
         string packagesDir = OpenBoardPath.PackagesRoot;
       #if UNITY_EDITOR
       
        if (!Directory.Exists(packagesDir))
        {
            packagesDir = Path.Combine(Application.streamingAssetsPath, "OpenBoardPackages");
            Debug.Log($"[OpenBoardLoader] Package not found in persistent storage; using StreamingAssets: {packagesDir}");
        }
#endif

        
        if (!Directory.Exists(packagesDir))
        {
            Debug.LogError($"[OpenBoardLoader] Folder not found: {packagesDir}");
            return;
        }
        // Attempt to use the user-specified relative path
        if (!string.IsNullOrEmpty(specifiedObfRelativePath))
        {
            // For example, "quick-core-24/board_1_58.obf"
            string candidate = Path.Combine(packagesDir, specifiedObfRelativePath);
            if (File.Exists(candidate))
            {
                ChosenObfFullPath = candidate;
            }
            else
            {
                Debug.LogWarning($"[OpenBoardLoader] Specified .obf not found: {candidate}. Falling back.");
            }
        }

        // If no valid path from the previous step, search for the first available .obf
        if (string.IsNullOrEmpty(ChosenObfFullPath))
        {
            ChosenObfFullPath = FindFirstAvailableObf(packagesDir);
            if (string.IsNullOrEmpty(ChosenObfFullPath))
            {
                Debug.LogError($"[OpenBoardLoader] No .obf file found under any subfolder of {packagesDir}");
                return;
            }
        }

        Debug.Log($"[OpenBoardLoader] Loading board from: {ChosenObfFullPath}");

        // Read and deserialize the JSON .obf file
        LoadObfFile(ChosenObfFullPath);
    }

    /// <summary>
    /// Searches through each subfolder of 'packagesDir' to find the first valid .obf.
    /// Checks for manifest.json first; if manifest.root exists and is a valid .obf, uses that.
    /// Otherwise, returns the first .obf file found in the folder.
    /// </summary>
    private string FindFirstAvailableObf(string packagesDir)
    {
        // Iterate through all subdirectories under OpenBoardPackages
        string[] subfolders = Directory.GetDirectories(packagesDir);
        foreach (string folder in subfolders)
        {
            // Try to read manifest.json in this subfolder
            string manifestPath = Path.Combine(folder, "manifest.json");
            if (File.Exists(manifestPath))
            {
                try
                {
                    string manifestJson = File.ReadAllText(manifestPath);
                    // Deserialize a minimal manifest object
                    OpenBoardManifest manifest = JsonUtility.FromJson<OpenBoardManifest>(manifestJson);
                    if (!string.IsNullOrEmpty(manifest.root))
                    {
                        // manifest.root should be something like "board_1_58.obf"
                        string candidate = Path.Combine(folder, manifest.root);
                        if (File.Exists(candidate))
                        {
                            Debug.Log($"[OpenBoardLoader] Found root via manifest: {candidate}");
                            return candidate;
                        }
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[OpenBoardLoader] Failed to parse manifest.json at {manifestPath}: {e}");
                }
            }

            // If no valid manifest or the file pointed by manifest.root does not exist,
            // search for the first .obf file in this subfolder
            string[] obfFiles = Directory.GetFiles(folder, "*.obf");
            if (obfFiles.Length > 0)
            {
                Debug.Log($"[OpenBoardLoader] No valid manifest root; using first .obf in folder: {obfFiles[0]}");
                return obfFiles[0];
            }
        }

        // No .obf found in any subfolder
        return "";
    }

    /// <summary>
    /// Reads the .obf JSON file and parses it into an OpenBoard instance.
    /// </summary>
    private void LoadObfFile(string obfFullPath)
    {
        try
        {
            string json = File.ReadAllText(obfFullPath);
            _loadedBoard = JsonUtility.FromJson<OpenBoard>(json);

            if (_loadedBoard == null)
            {
                Debug.LogError($"[OpenBoardLoader] Deserialized board is null.");
                return;
            }

            // Log confirmation of loaded board
            Debug.Log($"[OpenBoardLoader] Board loaded: ID={_loadedBoard.id}, Name={_loadedBoard.name}, Buttons={_loadedBoard.buttons.Count}");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[OpenBoardLoader] Error loading .obf file: {ex}");
        }
    }
}
