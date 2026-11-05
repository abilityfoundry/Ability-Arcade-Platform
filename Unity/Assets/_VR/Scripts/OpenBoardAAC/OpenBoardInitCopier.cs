using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;


public class OpenBoardInitCopier : MonoBehaviour
{
    const string kFolder = "OpenBoardPackages";
    static bool   _done;                     
    public static bool IsInitialized { get; private set; } = false;

    // Reset static state for debugging or reinitialization
    public static void ResetState()
    {
        _done = false;
        IsInitialized = false;
        Debug.Log("[OpenBoardInitCopier] Static state reset");
    }

    IEnumerator Start()
    {
        if (_done) yield break;
        _done = true;

        Debug.Log("[OpenBoardInitCopier] Starting initialization...");

#if UNITY_ANDROID && !UNITY_EDITOR
        string dstRoot = Path.Combine(Application.persistentDataPath, kFolder);
        Debug.Log($"[OpenBoardInitCopier] Android platform, dstRoot: {dstRoot}");
        
        // Check whether files need to be copied
        bool needCopy = !Directory.Exists(dstRoot) || !IsFilesComplete(dstRoot);
        
        if (needCopy)
        {
            Debug.Log("[OpenBoardInitCopier] Files need to be copied (directory missing or incomplete)");
            yield return StartCoroutine(CopyStreamingAssetsTo(dstRoot));
        }
        else
        {
            Debug.Log("[OpenBoardInitCopier] Files already exist and are complete");
        }

        OpenBoardPath.PackagesRoot = dstRoot;             
#else
        OpenBoardPath.PackagesRoot = Path.Combine(Application.streamingAssetsPath, kFolder);
        Debug.Log($"[OpenBoardInitCopier] Non-Android platform, PackagesRoot: {OpenBoardPath.PackagesRoot}");
#endif
        
        Debug.Log($"[OpenBoardInitCopier] Final PackagesRoot = {OpenBoardPath.PackagesRoot}");
        
        // Validate the path
        if (!Directory.Exists(OpenBoardPath.PackagesRoot))
        {
            Debug.LogError($"[OpenBoardInitCopier] Final PackagesRoot does not exist: {OpenBoardPath.PackagesRoot}");
        }
        else
        {
            IsInitialized = true;
            Debug.Log("[OpenBoardInitCopier] Initialization completed successfully");
        }
    }

    IEnumerator CopyStreamingAssetsTo(string dstRoot)
    {
        string srcRoot  = Path.Combine(Application.streamingAssetsPath, kFolder);
        string listUrl  = Path.Combine(srcRoot, "filelist.json");  
        
        Debug.Log($"[OpenBoardInitCopier] Copying from {srcRoot} to {dstRoot}");
        Debug.Log($"[OpenBoardInitCopier] Reading filelist from: {listUrl}");
        
        // Ensure the destination directory exists
        Directory.CreateDirectory(dstRoot);
        
        var listReq = UnityWebRequest.Get(listUrl);
        yield return listReq.SendWebRequest();
        if (listReq.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[OpenBoardInitCopier] Failed to read filelist.json: {listReq.error}");
            Debug.LogError($"[OpenBoardInitCopier] URL: {listUrl}");
            yield break;
        }

        Debug.Log($"[OpenBoardInitCopier] Successfully read filelist.json");
        
        var fileList = JsonUtility.FromJson<FileList>(listReq.downloadHandler.text);
        Debug.Log($"[OpenBoardInitCopier] Found {fileList.files.Count} files to copy");
        
        int copied = 0;
        int failed = 0;
        int retryCount = 0;
        const int maxRetries = 3;

        foreach (string rel in fileList.files)
        {
            string src = Path.Combine(srcRoot, rel);
            string dst = Path.Combine(dstRoot, rel);
            
            Debug.Log($"[OpenBoardInitCopier] Copying {rel}...");
            
            Directory.CreateDirectory(Path.GetDirectoryName(dst));

            bool copySuccess = false;
            retryCount = 0;
            
            while (!copySuccess && retryCount < maxRetries)
            {
                var fReq = UnityWebRequest.Get(src);
                yield return fReq.SendWebRequest();
                if (fReq.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        File.WriteAllBytes(dst, fReq.downloadHandler.data);
                        copied++;
                        copySuccess = true;
                        Debug.Log($"[OpenBoardInitCopier] Successfully copied: {rel}");
                    }
                    catch (System.Exception e)
                    {
                        retryCount++;
                        Debug.LogWarning($"[OpenBoardInitCopier] Write failed for {rel}, retry {retryCount}: {e.Message}");
                        if (retryCount >= maxRetries)
                        {
                            failed++;
                            Debug.LogError($"[OpenBoardInitCopier] Failed to write {rel} after {maxRetries} retries");
                        }
                    }
                }
                else
                {
                    retryCount++;
                    Debug.LogWarning($"[OpenBoardInitCopier] Download failed for {rel}, retry {retryCount}: {fReq.error}");
                    if (retryCount >= maxRetries)
                    {
                        failed++;
                        Debug.LogError($"[OpenBoardInitCopier] Failed to download {rel} after {maxRetries} retries");
                    }
                }
            }
        }
        
        Debug.Log($"[OpenBoardInitCopier] Copy completed. Success: {copied}, Failed: {failed}");
        
        // Verify that required files exist
        string manifestPath = Path.Combine(dstRoot, "quick-core-24/manifest.json");
        if (File.Exists(manifestPath))
        {
            Debug.Log($"[OpenBoardInitCopier] Verification successful: manifest.json exists at {manifestPath}");
        }
        else
        {
            Debug.LogError($"[OpenBoardInitCopier] Verification failed: manifest.json not found at {manifestPath}");
        }
        
        // Validate the image directory
        string imagesPath = Path.Combine(dstRoot, "quick-core-24/images");
        if (Directory.Exists(imagesPath))
        {
            string[] pngFiles = Directory.GetFiles(imagesPath, "*.png");
            string[] svgFiles = Directory.GetFiles(imagesPath, "*.svg");
            Debug.Log($"[OpenBoardInitCopier] Images folder verification: {pngFiles.Length} PNG files, {svgFiles.Length} SVG files");
            
            if (pngFiles.Length > 0)
            {
                Debug.Log($"[OpenBoardInitCopier] Sample PNG file: {Path.GetFileName(pngFiles[0])}");
            }
        }
        else
        {
            Debug.LogError($"[OpenBoardInitCopier] Images folder not found at {imagesPath}");
        }
    }

    // Check file integrity
    private bool IsFilesComplete(string dstRoot)
    {
        try
        {
            // Check whether required files exist
            string manifestPath = Path.Combine(dstRoot, "quick-core-24/manifest.json");
            string boardPath = Path.Combine(dstRoot, "quick-core-24/board_1_403.obf");
            string filelistPath = Path.Combine(dstRoot, "filelist.json");
            
            bool hasManifest = File.Exists(manifestPath);
            bool hasBoard = File.Exists(boardPath);
            bool hasFilelist = File.Exists(filelistPath);
            
            Debug.Log($"[OpenBoardInitCopier] File check - manifest: {hasManifest}, board: {hasBoard}, filelist: {hasFilelist}");
            
            return hasManifest && hasBoard && hasFilelist;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[OpenBoardInitCopier] Error checking files: {e.Message}");
            return false;
        }
    }

    [System.Serializable] class FileList { public List<string> files; }
}

public static class OpenBoardPath
{
    public static string PackagesRoot { get; internal set; }
}
