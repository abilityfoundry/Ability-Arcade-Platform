using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Loads and displays an equirectangular (Latitude-Longitude) 360 image
/// into a Skybox using a material with shader "Skybox/Panoramic".
/// Works well with VR/XR because skybox is stereo-neutral.
/// </summary>
public class PanoramaViewer : MonoBehaviour
{
    [Header("Skybox (Shader: Skybox/Panoramic)")]
    [Tooltip("Assign a material that uses 'Skybox/Panoramic' shader.")]
    public Material skyboxPanoramic;

    [Header("Auto load on Start")]
    public bool autoLoadOnStart = true;

    [Header("Local file name inside StreamingAssets/panos (e.g., test360.jpg)")]
    public string localFileName = "test360.jpg";

    [Header("Remote full URL (http/https/file://). If set, it takes precedence")]
    [TextArea]
    public string remoteUrl = string.Empty;

    [Header("Optional: skybox exposure multiplier")]
    [Range(0.1f, 5f)]
    public float exposure = 1.0f;

    private Texture _currentTexture;

    private void Reset()
    {
        exposure = 1.0f;
    }

    private IEnumerator Start()
    {
        Debug.Log($"[PanoramaViewer] Starting on platform: {Application.platform}");
        Debug.Log($"[PanoramaViewer] StreamingAssets path: {Application.streamingAssetsPath}");
        
        if (!autoLoadOnStart)
        {
            Debug.Log("[PanoramaViewer] Auto load disabled");
            yield break;
        }

        // Direct loading without preloader
        if (!string.IsNullOrEmpty(remoteUrl))
        {
            Debug.Log($"[PanoramaViewer] Loading from remote URL: {remoteUrl}");
            yield return LoadFromUri(remoteUrl);
        }
        else if (!string.IsNullOrEmpty(localFileName))
        {
            Debug.Log($"[PanoramaViewer] Loading from StreamingAssets: {localFileName}");
            yield return LoadFromStreamingAssets(localFileName);
        }
        else
        {
            Debug.LogWarning("[PanoramaViewer] No file specified for loading!");
        }
    }

    /// <summary>
    /// Loads an image from Assets/StreamingAssets/panos/{fileName}.
    /// On most platforms, UnityWebRequest with a file:// URI works out-of-the-box.
    /// </summary>
    public IEnumerator LoadFromStreamingAssets(string fileName)
    {
        string uri;
        if (Application.platform == RuntimePlatform.Android)
        {
            // On Android, we need to construct the path differently
            // StreamingAssets path is like: jar:file:///path/to/base.apk!/assets
            // We need: jar:file:///path/to/base.apk!/assets/panos/filename.jpg
            string streamingPath = Application.streamingAssetsPath;
            uri = streamingPath + "/Panos/" + fileName;
        }
        else
        {
            // On other platforms, use standard file:// approach
            string dir = System.IO.Path.Combine(Application.streamingAssetsPath, "Panos");
            string path = System.IO.Path.Combine(dir, fileName).Replace("\\", "/");
            uri = "file://" + path;
        }
        
        Debug.Log($"[PanoramaViewer] Platform: {Application.platform}");
        Debug.Log($"[PanoramaViewer] StreamingAssets path: {Application.streamingAssetsPath}");
        Debug.Log($"[PanoramaViewer] Constructed URI: {uri}");
        
        yield return LoadFromUri(uri);
    }

    /// <summary>
    /// Loads an image from a given URI. Supports http/https/file schemes.
    /// </summary>
    public IEnumerator LoadFromUri(string uri)
    {
        Debug.Log($"[PanoramaViewer] Attempting to load URI: {uri}");
        
        // First try: direct texture request
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(uri))
        {
            yield return request.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
            bool ok = request.result == UnityWebRequest.Result.Success;
            Debug.Log($"[PanoramaViewer] Direct texture request result: {request.result}");
#else
            bool ok = !(request.isNetworkError || request.isHttpError);
            Debug.Log($"[PanoramaViewer] Direct texture request - NetworkError: {request.isNetworkError}, HttpError: {request.isHttpError}");
#endif
            if (ok)
            {
                Texture2D tex = DownloadHandlerTexture.GetContent(request);
                Debug.Log($"[PanoramaViewer] Successfully loaded texture: {tex.width}x{tex.height}");
                ApplyToSkybox(tex);
                yield break;
            }
            Debug.LogWarning($"[PanoramaViewer] Direct texture request failed: {request.error} | URI: {uri}");
        }

        // Android/Quest fallback: read raw bytes (works with jar:file://) then LoadImage
        if (Application.platform == RuntimePlatform.Android)
        {
            Debug.Log("[PanoramaViewer] Trying Android fallback method (raw bytes + LoadImage)");
            using (UnityWebRequest bytesReq = UnityWebRequest.Get(uri))
            {
                yield return bytesReq.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
                if (bytesReq.result != UnityWebRequest.Result.Success)
#else
                if (bytesReq.isNetworkError || bytesReq.isHttpError)
#endif
                {
                    Debug.LogError($"[PanoramaViewer] Bytes request failed: {bytesReq.error} | URI: {uri}");
                    yield break;
                }

                byte[] data = bytesReq.downloadHandler.data;
                Debug.Log($"[PanoramaViewer] Downloaded {data?.Length ?? 0} bytes");
                if (data == null || data.Length == 0)
                {
                    Debug.LogError("[PanoramaViewer] Bytes request returned empty data.");
                    yield break;
                }
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(data))
                {
                    Debug.LogError("[PanoramaViewer] LoadImage failed - data may not be a valid image format.");
                    yield break;
                }
                Debug.Log($"[PanoramaViewer] LoadImage successful: {tex.width}x{tex.height}");
                ApplyToSkybox(tex);
                yield break;
            }
        }

        Debug.LogError($"[PanoramaViewer] All load methods failed. Platform: {Application.platform}, URI: {uri}");
    }

    /// <summary>
    /// Applies the provided texture to the Skybox/Panoramic material and sets it as current skybox.
    /// </summary>
    public void ApplyToSkybox(Texture texture)
    {
        if (skyboxPanoramic == null)
        {
            Debug.LogError("[PanoramaViewer] skyboxPanoramic material is null! Please assign a Skybox/Panoramic material.");
            return;
        }

        // Ensure correct shader
        if (skyboxPanoramic.shader == null || skyboxPanoramic.shader.name != "Skybox/Panoramic")
        {
            Debug.LogWarning($"[PanoramaViewer] Material shader is {skyboxPanoramic.shader?.name ?? "<null>"}, switching to Skybox/Panoramic");
            skyboxPanoramic.shader = Shader.Find("Skybox/Panoramic");
        }

        Debug.Log($"[PanoramaViewer] Applying texture to skybox material: {skyboxPanoramic.name}");
        Debug.Log($"[PanoramaViewer] Material shader: {skyboxPanoramic.shader.name}");
        Debug.Log($"[PanoramaViewer] Texture size: {texture.width}x{texture.height}, aspect ratio: {(float)texture.width/texture.height:F2}");

        // Ensure proper skybox settings for equirectangular panorama
        skyboxPanoramic.SetFloat("_Mapping", 1);      // Latitude-Longitude Layout
        skyboxPanoramic.SetFloat("_ImageType", 0);    // 360 Degrees
        skyboxPanoramic.SetFloat("_MirrorOnBack", 0); // No mirroring
        skyboxPanoramic.SetFloat("_Layout", 0);       // None (single eye)
        
        _currentTexture = texture;
        skyboxPanoramic.SetTexture("_MainTex", texture);
        skyboxPanoramic.SetFloat("_Exposure", exposure);
        skyboxPanoramic.SetFloat("_Rotation", 0);
        
        RenderSettings.skybox = skyboxPanoramic;

        Debug.Log($"[PanoramaViewer] Skybox applied successfully. Current RenderSettings.skybox: {RenderSettings.skybox?.name ?? "null"}");

        // Refresh environment lighting for Reflection Probes / GI if needed
        DynamicGI.UpdateEnvironment();
    }

    /// <summary>
    /// Adjusts exposure on the assigned Skybox/Panoramic material at runtime.
    /// </summary>
    public void SetExposure(float value)
    {
        exposure = Mathf.Max(0.01f, value);
        if (skyboxPanoramic != null)
        {
            skyboxPanoramic.SetFloat("_Exposure", exposure);
        }
    }

    /// <summary>
    /// Clears the active skybox assignment. Does not destroy the material.
    /// </summary>
    public void ClearSkybox()
    {
        RenderSettings.skybox = null;
        _currentTexture = null;
    }
}


