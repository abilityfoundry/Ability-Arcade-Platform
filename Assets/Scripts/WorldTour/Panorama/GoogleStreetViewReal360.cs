using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// Real Google Street View 360° panorama loader using Static API.
/// Creates panoramic views by stitching multiple directional images.
/// </summary>

public class GoogleStreetViewReal360 : MonoBehaviour
{
    [Header("Google API Configuration")]
    [Tooltip("Your Google Maps Platform API Key with Street View enabled")]
    public string googleApiKey = "";
    
    [Header("Location Settings")]
    public double latitude = 40.7580; // Times Square
    public double longitude = -73.9855;
    public string address = ""; // Alternative to coordinates
    
    [Header("Panorama Type")]
    [Tooltip("Use Cubemap (6 faces) for perfect quality, or Equirectangular (3-6 images) for compatibility")]
    public bool useCubemap = true;
    
    [Header("Tiles API (Street View) Mode")]
    [Tooltip("Fetch high-res Street View tiles via Map Tiles API and stitch into an equirectangular image")] 
    public bool useTilesAPI = false;
    [Tooltip("Target zoom level for Street View tiles (tiles across = 2^z, tiles down = 2^(z-1)")]
    public int tilesZoom = 3; // tilesX=8, tilesY=4
    [Tooltip("Tile pixel size returned by the Map Tiles API for Street View (typically 512)")]
    public int tilePixelSize = 512;
    [Tooltip("Optional: Assign to push final panorama into existing PanoramaViewer skybox")]
    public PanoramaViewer panoramaViewer;

    [Header("Street View Preferences")]
    [Tooltip("Prefer outdoor (car-captured) panoramas when resolving pano id")] 
    public bool preferOutdoor = true;
    [Tooltip("Search radius in meters when resolving outdoor panoramas")] 
    public int metadataSearchRadiusMeters = 100;
    [Tooltip("If true, load random world locations instead of preset city list when requested")]
    public bool useRandomWorldLocations = true;
    [Tooltip("Max attempts when picking random coordinates to find a Google-owned pano")] 
    public int randomMaxAttempts = 10;
    [Tooltip("Constrain random sampling to whitelisted high-coverage rectangles")] 
    public bool useCoverageWhitelist = true;
    
    [Header("Content Filter")]
    [Tooltip("If enabled, only accept panoramas whose copyright string contains 'Google' (try expanding radius if not found)")]
    public bool requireGoogleCopyright = true;
    [Tooltip("Max radius (m) to expand when searching for a Google-copyright panorama")] 
    public int maxSearchRadiusMeters = 500;
    [Tooltip("Radius step (m) when expanding search")] 
    public int searchRadiusStepMeters = 100;
    
    [Header("Display")]
    public Material skyboxMaterial;
    public bool loadOnStart = true;
    
    [Header("Place Info (Reverse Geocoding)")]
    [Tooltip("Automatically resolve city/country from pano coordinates using Geocoding API")] 
    public bool autoResolvePlaceInfo = true;
    [Tooltip("Locale for reverse geocoding (e.g., en, zh-CN)")] 
    public string geocodeLanguage = "en";
    
    // Resolved place info (read-only at runtime)
    [NonSerialized] public string currentFormattedAddress = string.Empty;
    [NonSerialized] public string currentCountry = string.Empty;
    [NonSerialized] public string currentLocality = string.Empty; // city
    [NonSerialized] public string currentAdminArea = string.Empty; // state/province
    [NonSerialized] public double currentPanoLat = 0;
    [NonSerialized] public double currentPanoLng = 0;
    
    [Header("City Presets")] 
    [Tooltip("Use curated city coordinates across countries to avoid empty coverage")] 
    public bool useCityPresets = true;
    [Tooltip("Load a random preset city at start")] 
    public bool randomCityOnStart = true;
    [Serializable]
    public class CityLocation
    {
        public string name;
        public double latitude;
        public double longitude;
    }
    [Tooltip("Preset major cities (multi-country) for stable coverage")] 
    public List<CityLocation> cityPresets = new List<CityLocation>();
    
    // Left/Right are permanently flipped to match Google Street View orientation in this project
    
    // Private fields
    private int tilesPerRow;
    private int totalTiles;
    private List<Texture2D> downloadedTiles = new List<Texture2D>();
    private bool isLoading = false;
    
    // Map Tiles API session + pano id (for Street View tiles)
    private string tilesSessionToken = string.Empty;
    private string tilesPanoId = string.Empty;
    private int tilesImageWidth = 0;
    private int tilesImageHeight = 0;
    private int tilesTileWidth = 0;
    private int tilesTileHeight = 0;
    private int tilesMaxZoom = 5;
    // Internal: whether current load is random attempts (suppress hard errors)
    private bool isRandomLoading = false;

    [Serializable]
    public class LatLngRect
    {
        public string name;
        public float minLat;
        public float maxLat;
        public float minLng;
        public float maxLng;
    }

    [Header("Random Coverage Whitelist")]
    [Tooltip("Rectangles where Street View coverage is common. Random points will be sampled within these rectangles if enabled.")]
    public List<LatLngRect> coverageWhitelist = new List<LatLngRect>();

    // Serializable bodies for JSON requests (Unity JsonUtility requires concrete serializable types)
    [Serializable]
    private class CreateSessionBody
    {
        public string mapType;
        public string language;
        public string region;
    }

    [Serializable]
    private class CreateSessionResp
    {
        public string session;
        public int tileWidth;
        public int tileHeight;
    }
    
    [Serializable]
    private class StreetViewMetadataResponse
    {
        public string status;
        public string pano_id;
        public string panoId;
        public string copyright;
        // Optional: neighbors/links list (field names may vary depending on API version)
        public Link[] links;
        public CameraData camera;
    }

    [Serializable]
    private class Link
    {
        public string panoId;
        public string pano_id;
        public float heading; // yaw to neighbor, degrees
    }

    [Serializable]
    private class CameraData
    {
        public float yaw;
        public float pitch;
    }

    private void Start()
    {
        // 仅随机世界，不再使用预设城市
        if (loadOnStart && !string.IsNullOrEmpty(googleApiKey))
        {
            EnsureDefaultCityPresets();
            EnsureDefaultCoverageWhitelist();
            if (useCityPresets && randomCityOnStart)
            {
                LoadRandomCity();
            }
            else
            {
                LoadRandomPanorama();
            }
        }
        else if (string.IsNullOrEmpty(googleApiKey))
        {
            Debug.LogError("[GoogleStreetViewReal360] API Key is required!");
        }
    }

    private void EnsureDefaultCityPresets()
    {
        if (!useCityPresets) return;
        if (cityPresets == null) cityPresets = new List<CityLocation>();
        if (cityPresets.Count > 0) return;
        cityPresets.AddRange(new List<CityLocation>
        {
            new CityLocation { name = "New York, USA", latitude = 40.7580, longitude = -73.9855 },
            new CityLocation { name = "Los Angeles, USA", latitude = 34.0522, longitude = -118.2437 },
            new CityLocation { name = "San Francisco, USA", latitude = 37.8199, longitude = -122.4783 },
            new CityLocation { name = "Toronto, Canada", latitude = 43.6426, longitude = -79.3871 },
            new CityLocation { name = "London, UK", latitude = 51.5007, longitude = -0.1246 },
            new CityLocation { name = "Paris, France", latitude = 48.8584, longitude = 2.2945 },
            new CityLocation { name = "Berlin, Germany", latitude = 52.5163, longitude = 13.3777 },
            new CityLocation { name = "Rome, Italy", latitude = 41.8902, longitude = 12.4922 },
            new CityLocation { name = "Barcelona, Spain", latitude = 41.4036, longitude = 2.1744 },
            new CityLocation { name = "Amsterdam, Netherlands", latitude = 52.3731, longitude = 4.8922 },
            new CityLocation { name = "Zurich, Switzerland", latitude = 47.3667, longitude = 8.5500 },
            new CityLocation { name = "Vienna, Austria", latitude = 48.2082, longitude = 16.3738 },
            new CityLocation { name = "Tokyo, Japan", latitude = 35.6595, longitude = 139.7005 },
            new CityLocation { name = "Osaka, Japan", latitude = 34.6937, longitude = 135.5023 },
            new CityLocation { name = "Seoul, South Korea", latitude = 37.5665, longitude = 126.9780 },
            new CityLocation { name = "Taipei, Taiwan", latitude = 25.0330, longitude = 121.5654 },
            new CityLocation { name = "Singapore, Singapore", latitude = 1.2834, longitude = 103.8607 },
            new CityLocation { name = "Sydney, Australia", latitude = -33.8568, longitude = 151.2153 },
            new CityLocation { name = "Melbourne, Australia", latitude = -37.8136, longitude = 144.9631 },
            new CityLocation { name = "Auckland, New Zealand", latitude = -36.8485, longitude = 174.7633 },
            new CityLocation { name = "Dubai, UAE", latitude = 25.1972, longitude = 55.2744 },
            new CityLocation { name = "Istanbul, Türkiye", latitude = 41.0082, longitude = 28.9784 }
        });
    }

    /// <summary>
    /// Load a random city from presets
    /// </summary>
    public void LoadRandomCity()
    {
        if (!useCityPresets || cityPresets == null || cityPresets.Count == 0)
        {
            LoadRandomPanorama();
            return;
        }
        int index = UnityEngine.Random.Range(0, cityPresets.Count);
        var city = cityPresets[index];
        latitude = city.latitude;
        longitude = city.longitude;
        address = string.Empty;
        // 使用 Tiles 或 Static，遵循当前配置
        if (useTilesAPI)
            StartCoroutine(DownloadAndBuildTilesPanorama());
        else
            StartCoroutine(LoadPanoramaCoroutine());
    }

    /// <summary>
    /// Unified next random provider for external callers (e.g., WorldTourManager)
    /// </summary>
    public void LoadNextRandom()
    {
        if (useCityPresets)
            LoadRandomCity();
        else
            LoadRandomPanorama();
    }

    /// <summary>
    /// Load 360° panorama for current location
    /// </summary>
    public void LoadStreetViewPanorama()
    {
        if (isLoading)
        {
            Debug.LogWarning("[GoogleStreetViewReal360] Already loading panorama...");
            return;
        }
        
        StartCoroutine(LoadPanoramaCoroutine());
    }
    
    /// <summary>
    /// Load 360° panorama for specific coordinates
    /// </summary>
    public void LoadStreetViewPanorama(double lat, double lng)
    {
        latitude = lat;
        longitude = lng;
        address = ""; // Clear address when using coordinates
        LoadStreetViewPanorama();
    }
    
    /// <summary>
    /// Load 360° panorama for specific address
    /// </summary>
    public void LoadStreetViewPanorama(string addr)
    {
        address = addr;
        LoadStreetViewPanorama();
    }

    private IEnumerator LoadPanoramaCoroutine()
    {
        isLoading = true;
        float startTime = Time.realtimeSinceStartup;
        // Ensure we have a baseline lat/lng for reverse geocoding when not using Tiles
        if (!useTilesAPI && autoResolvePlaceInfo)
        {
            currentPanoLat = latitude;
            currentPanoLng = longitude;
            StartCoroutine(ReverseGeocode(currentPanoLat, currentPanoLng));
        }
        if (useTilesAPI)
        {
            yield return StartCoroutine(DownloadAndBuildTilesPanorama());
        }
        else
        {
            // Static API 路径：先解析 panoId，避免按 location 直接取图造成 404
            yield return StartCoroutine(ResolveStreetViewPanoId());
            if (string.IsNullOrEmpty(tilesPanoId))
            {
                Debug.LogError("[GoogleStreetViewReal360] Static API: no panoId near location");
            }
            else
            {
                // Step 1: Calculate tile grid (simplified - just horizontal segments)
                CalculateTileGrid();
                // Step 2: Download all images from different angles
                yield return StartCoroutine(DownloadAllTiles());
                // Step 3: Stitch images into panorama
                if (downloadedTiles.Count > 0)
                {
                    yield return StartCoroutine(StitchPanorama());
                }
                else
                {
                    Debug.LogError($"[GoogleStreetViewReal360] No images downloaded successfully!");
                }
            }
        }
        
        float totalTime = Time.realtimeSinceStartup - startTime;
        
        isLoading = false;
    }

    // Metadata methods removed - using Static API directly now

    private void CalculateTileGrid()
    {
        if (useCubemap)
        {
            // Cubemap: 6 faces (Front, Back, Left, Right, Up, Down)
            totalTiles = 6;
            
            
        }
        else
        {
            // Legacy equirectangular mode
            tilesPerRow = 4; // Default to 4 for 90° each
            totalTiles = tilesPerRow + 2; // horizontal + up + down
            
            
        }
    }

    private IEnumerator DownloadAllTiles()
    {
        downloadedTiles.Clear();
        downloadedTiles.AddRange(new Texture2D[totalTiles]); // Pre-allocate with nulls
        
        if (useCubemap)
        {
            // Download 6 cubemap faces
            string[] faceNames = { "Front", "Right", "Back", "Left", "Up", "Down" };
            int[] headings = { 0, 90, 180, 270, 0, 0 }; // Up/Down heading doesn't matter
            int[] pitches = { 0, 0, 0, 0, 90, -90 };
            
            for (int i = 0; i < 6; i++)
            {
                
                
                yield return StartCoroutine(DownloadCubemapFace(headings[i], pitches[i], i));
                yield return new WaitForSeconds(0.1f);
            }
        }
        else
        {
            // Legacy equirectangular download (keep old logic)
            for (int x = 0; x < tilesPerRow; x++)
            {
                yield return StartCoroutine(DownloadTile(x, 0, x));
                yield return new WaitForSeconds(0.1f);
            }
            
            yield return StartCoroutine(DownloadTile(-1, 90, tilesPerRow)); 
            yield return new WaitForSeconds(0.1f);
            
            yield return StartCoroutine(DownloadTile(-1, -90, tilesPerRow + 1));
            yield return new WaitForSeconds(0.1f);
        }
    }

    private IEnumerator DownloadCubemapFace(int heading, int pitch, int faceIndex)
    {
        string url = BuildCubemapFaceUrl(heading, pitch);
        
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            request.timeout = 15;
            yield return request.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            if (request.result == UnityWebRequest.Result.Success)
#else
            if (!request.isNetworkError && !request.isHttpError)
#endif
            {
                Texture2D texture = DownloadHandlerTexture.GetContent(request);
                downloadedTiles[faceIndex] = texture;
                
                
            }
            else
            {
                Debug.LogError($"[GoogleStreetViewReal360] Failed to download cubemap face {faceIndex}: {request.error}");
            }
        }
    }

    private IEnumerator DownloadTile(int x, int y, int tileIndex)
    {
        string tileUrl = BuildTileUrl(x, y);
        
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(tileUrl))
        {
            request.timeout = 15;
            yield return request.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            if (request.result == UnityWebRequest.Result.Success)
#else
            if (!request.isNetworkError && !request.isHttpError)
#endif
            {
                Texture2D tile = DownloadHandlerTexture.GetContent(request);
                downloadedTiles[tileIndex] = tile;
                
                
            }
            else
            {
                Debug.LogError($"[GoogleStreetViewReal360] Failed to download tile {x},{y}: {request.error}");
            }
        }
    }

    private string BuildTileUrl(int x, int y)
    {
        float heading;
        int fov;
        int pitch;
        
        // Check if this is a vertical image (x = -1 is our flag)
        if (x == -1)
        {
            // Vertical images: up (y=90) or down (y=-90)
            heading = 0; // Heading doesn't matter for straight up/down
            pitch = y;   // y contains the pitch value
            fov = 120;   // Use maximum FOV for vertical coverage
            
            
        }
        else
        {
            // Horizontal images
            pitch = 0; // Keep level for horizon
            
            if (tilesPerRow == 3)
            {
                // For 3 images with 120° FOV each, they must cover exactly 360° with no gaps or overlaps
                float[] headings = { 60f, 180f, 300f };
                heading = headings[x];
                fov = 120;
            }
            else
            {
                // For other counts, distribute evenly with appropriate FOV
                heading = (float)x / tilesPerRow * 360f;
                
                // Calculate exact FOV needed for perfect coverage
                float degreesPerImage = 360f / tilesPerRow;
                fov = Mathf.Min(120, Mathf.RoundToInt(degreesPerImage));
            }
            
            
        }
        
        // 优先使用 pano 参数，避免 location 在某些随机点无可用图导致 404
        string panoParam = !string.IsNullOrEmpty(tilesPanoId)
            ? $"pano={UnityWebRequest.EscapeURL(tilesPanoId)}"
            : (!string.IsNullOrEmpty(address)
                ? $"location={UnityWebRequest.EscapeURL(address)}"
                : $"location={latitude:F6},{longitude:F6}");

        // Add return_error_code to avoid generic gray images; use scale=2 for higher DPI
        return $"https://maps.googleapis.com/maps/api/streetview?size=640x640&scale=2&{panoParam}&heading={heading:F0}&pitch={pitch}&fov={fov}&return_error_code=true&key={googleApiKey}";
    }

    private string BuildCubemapFaceUrl(int heading, int pitch)
    {
        string panoParam = !string.IsNullOrEmpty(tilesPanoId)
            ? $"pano={UnityWebRequest.EscapeURL(tilesPanoId)}"
            : (!string.IsNullOrEmpty(address)
                ? $"location={UnityWebRequest.EscapeURL(address)}"
                : $"location={latitude:F6},{longitude:F6}");

        // Use 90° FOV for perfect cubemap faces
        int fov = 90;
        
        return $"https://maps.googleapis.com/maps/api/streetview?size=640x640&scale=2&{panoParam}&heading={heading}&pitch={pitch}&fov={fov}&return_error_code=true&key={googleApiKey}";
    }

    private IEnumerator StitchPanorama()
    {
        if (useTilesAPI)
        {
            yield return StartCoroutine(DownloadAndBuildTilesPanorama());
        }
        else if (useCubemap)
        {
            yield return StartCoroutine(CreateCubemap());
        }
        else
        {
            yield return StartCoroutine(CreateEquirectangularPanorama());
        }
    }

    // Tiles API: download pano tiles and stitch into a single equirectangular texture, then push to PanoramaViewer
    private IEnumerator DownloadAndBuildTilesPanorama()
    {
        // 1) Create session (mapType: streetview) if needed
        if (string.IsNullOrEmpty(tilesSessionToken))
        {
            yield return StartCoroutine(CreateTilesSession());
            if (string.IsNullOrEmpty(tilesSessionToken))
            {
                var msg = "[GoogleStreetViewReal360] Tiles session creation failed";
                if (isRandomLoading) Debug.LogWarning(msg); else Debug.LogError(msg);
                yield break;
            }
        }

        // 2) Resolve panoId for current location
        yield return StartCoroutine(ResolveStreetViewPanoId());
        if (string.IsNullOrEmpty(tilesPanoId))
        {
            var msg = "[GoogleStreetViewReal360] Failed to resolve Street View panoId for current location";
            if (isRandomLoading) Debug.LogWarning(msg); else Debug.LogError(msg);
            yield break;
        }

        // Compute target pano dimensions from zoom and tile size
        // Clamp zoom and adopt tile size from metadata
        if (tilesZoom > tilesMaxZoom) tilesZoom = tilesMaxZoom;
        int tileW = tilesTileWidth > 0 ? tilesTileWidth : tilePixelSize;
        int tileH = tilesTileHeight > 0 ? tilesTileHeight : tilePixelSize;

        // Per docs: full-resolution image is at maxZoom (0..5). For lower zoom, effective image dims are downscaled by 2^(maxZoom - z)
        int downScale = Mathf.Max(0, tilesMaxZoom - tilesZoom);
        int effWidth = tilesImageWidth > 0 ? Mathf.Max(1, tilesImageWidth >> downScale) : ((1 << tilesZoom) * tileW);
        int effHeight = tilesImageHeight > 0 ? Mathf.Max(1, tilesImageHeight >> downScale) : (Mathf.Max(1, 1 << (tilesZoom - 1)) * tileH);

        int tilesX = Mathf.CeilToInt(effWidth / (float)tileW);
        int tilesY = Mathf.CeilToInt(effHeight / (float)tileH);
        int panoWidth = tilesX * tileW;
        int panoHeight = tilesY * tileH;

        // Disable mipmaps to avoid seam re-introduction during downsampling (no padding between tiles)
        Texture2D pano = new Texture2D(panoWidth, panoHeight, TextureFormat.RGBA32, false);
        // For equirectangular, horizontal should wrap, vertical should clamp
#if UNITY_2021_2_OR_NEWER
        pano.wrapModeU = TextureWrapMode.Repeat;
        pano.wrapModeV = TextureWrapMode.Clamp;
#else
        pano.wrapMode = TextureWrapMode.Repeat; // fallback: better to repeat than clamp to avoid longitude seam
#endif
        pano.filterMode = FilterMode.Bilinear;
        // Clear to black to avoid uninitialized wedges if some tiles fail
        var clearPixels = new Color[panoWidth * panoHeight];
        for (int i = 0; i < clearPixels.Length; i++) clearPixels[i] = Color.black;
        pano.SetPixels(0, 0, panoWidth, panoHeight, clearPixels);

        int failedTiles = 0;
        for (int ty = 0; ty < tilesY; ty++)
        {
            for (int tx = 0; tx < tilesX; tx++)
            {
                string url = BuildStreetViewTileUrl(tilesZoom, tx, ty);
                using (UnityWebRequest req = UnityWebRequestTexture.GetTexture(url))
                {
                    req.timeout = 20;
                    yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
                    if (req.result != UnityWebRequest.Result.Success)
#else
                    if (req.isNetworkError || req.isHttpError)
#endif
                    {
                        Debug.LogWarning($"[GoogleStreetViewReal360] Tile z={tilesZoom} x={tx} y={ty} failed: {req.error}");
                        failedTiles++;
                        continue;
                    }
                    Texture2D tile = DownloadHandlerTexture.GetContent(req);
                    if (tile == null)
                    {
                        continue;
                    }
                    // Place tile at (tx, ty). Unity Texture2D uses bottom-left origin, but we treat coordinates consistently per loaded texture data.
                    int dstX = tx * tileW;
                    int dstY = (tilesY - 1 - ty) * tileH; // invert Y so (0,0) is top-left logically
                    int copyW = Mathf.Min(tile.width, panoWidth - dstX);
                    int copyH = Mathf.Min(tile.height, panoHeight - dstY);
                    if (copyW > 0 && copyH > 0)
                    {
                        Color[] pixels = tile.GetPixels(0, 0, copyW, copyH);
                        pano.SetPixels(dstX, dstY, copyW, copyH, pixels);
                    }
                }
                yield return null;
            }
        }

        // 如果失败瓦片比例过高，回退
        int totalTiles = tilesX * tilesY;
        if (failedTiles >= Mathf.Max(1, totalTiles / 10))
        {
            yield return StartCoroutine(FallbackStaticAPICubemap());
            yield break;
        }

        // Lightly smooth the internal tile seams (2px blend on grid lines)
        FixInternalTileSeams(pano, tileW, tileH, tilesX, tilesY, 2);
        // Ensure the meridian seam (first/last column) is continuous
        FixLongitudeSeam(pano);
        pano.Apply(false);

        // 若最终拼接纹理不是标准2:1，按用户要求强制拉伸为2:1再显示
        float finalRatio = pano.height > 0 ? (pano.width / (float)pano.height) : 2f;
        if (Mathf.Abs(finalRatio - 2f) > 0.02f)
        {
            Texture2D normalized = ResampleToTwoByOne(pano);
            if (normalized != null)
            {
                Destroy(pano);
                pano = normalized;
            }
        }

        if (panoramaViewer != null)
        {
            panoramaViewer.ApplyToSkybox(pano);
        }
        else
        {
            // Fallback: apply directly using our internal method
            ApplyToSkybox(pano);
        }

        yield break;
    }

    private string BuildStreetViewTileUrl(int z, int x, int y)
    {
        // Map Tiles API Street View tile URL with session + panoId
        return $"https://tile.googleapis.com/v1/streetview/tiles/{z}/{x}/{y}?panoId={tilesPanoId}&session={tilesSessionToken}&key={googleApiKey}";
    }

    private IEnumerator FallbackStaticAPICubemap()
    {
        // Use Static API path to avoid Tiles扭曲/缺块（常见于UGC室内）
        useTilesAPI = false;
        useCubemap = true;
        CalculateTileGrid();
        yield return StartCoroutine(DownloadAllTiles());
        if (downloadedTiles.Count > 0)
        {
            yield return StartCoroutine(CreateCubemap());
        }
    }

    // Resample any assembled panorama to strict 2:1 aspect by stretching with bilinear sampling
    private static Texture2D ResampleToTwoByOne(Texture2D src)
    {
        if (src == null) return null;
        int srcW = src.width;
        int srcH = src.height;
        if (srcH <= 0) return null;
        float ratio = srcW / (float)srcH;
        int dstW, dstH;
        if (ratio > 2f)
        {
            // Too wide → scale height up to make 2:1
            dstW = srcW;
            dstH = Mathf.Max(1, dstW / 2);
        }
        else
        {
            // Too tall or narrow → scale width to 2:1
            dstH = srcH;
            dstW = Mathf.Max(2, dstH * 2);
        }

        Texture2D dst = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
#if UNITY_2021_2_OR_NEWER
        dst.wrapModeU = TextureWrapMode.Repeat;
        dst.wrapModeV = TextureWrapMode.Clamp;
#else
        dst.wrapMode = TextureWrapMode.Repeat;
#endif
        dst.filterMode = FilterMode.Bilinear;

        // Use bilinear sampling from src
        src.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < dstH; y++)
        {
            float v = dstH > 1 ? (y / (float)(dstH - 1)) : 0f;
            for (int x = 0; x < dstW; x++)
            {
                float u = dstW > 1 ? (x / (float)(dstW - 1)) : 0f;
                Color c = src.GetPixelBilinear(u, v);
                dst.SetPixel(x, y, c);
            }
        }
        dst.Apply(false);
        return dst;
    }

    // Blend a 1-pixel line across tile boundaries to hide ultra-thin seams from filtering
    private static void FixInternalTileSeams(Texture2D pano, int tileW, int tileH, int tilesX, int tilesY, int blendWidth)
    {
        if (pano == null || tileW <= 0 || tileH <= 0 || tilesX <= 0 || tilesY <= 0) return;
        if (blendWidth < 1) blendWidth = 1;

        int width = pano.width;
        int height = pano.height;

        // Vertical boundaries between columns
        for (int c = 1; c < tilesX; c++)
        {
            int xStart = c * tileW - blendWidth;
            int xEnd = c * tileW + blendWidth - 1;
            xStart = Mathf.Clamp(xStart, 0, width - 1);
            xEnd = Mathf.Clamp(xEnd, 0, width - 1);
            for (int x = xStart; x <= xEnd; x++)
            {
                float t = (x - xStart) / (float)Mathf.Max(1, xEnd - xStart);
                for (int y = 0; y < height; y++)
                {
                    Color a = pano.GetPixel(xStart, y);
                    Color b = pano.GetPixel(xEnd, y);
                    Color mix = Color.Lerp(a, b, t);
                    pano.SetPixel(x, y, mix);
                }
            }
        }

        // Horizontal boundaries between rows
        for (int r = 1; r < tilesY; r++)
        {
            int yStart = r * tileH - blendWidth;
            int yEnd = r * tileH + blendWidth - 1;
            yStart = Mathf.Clamp(yStart, 0, height - 1);
            yEnd = Mathf.Clamp(yEnd, 0, height - 1);
            for (int y = yStart; y <= yEnd; y++)
            {
                float t = (y - yStart) / (float)Mathf.Max(1, yEnd - yStart);
                for (int x = 0; x < width; x++)
                {
                    Color a = pano.GetPixel(x, yStart);
                    Color b = pano.GetPixel(x, yEnd);
                    Color mix = Color.Lerp(a, b, t);
                    pano.SetPixel(x, y, mix);
                }
            }
        }
    }

    // Make first and last columns identical to avoid seam at 0°/360° meridian
    private static void FixLongitudeSeam(Texture2D pano)
    {
        int width = pano.width;
        int height = pano.height;
        int x0 = 0;
        int x1 = width - 1;
        for (int y = 0; y < height; y++)
        {
            Color a = pano.GetPixel(x0, y);
            Color b = pano.GetPixel(x1, y);
            Color avg = (a + b) * 0.5f;
            pano.SetPixel(x0, y, avg);
            pano.SetPixel(x1, y, avg);
        }
    }

    // Create Map Tiles API session for streetview tiles
    private IEnumerator CreateTilesSession()
    {
        tilesSessionToken = string.Empty;
        string url = $"https://tile.googleapis.com/v1/createSession?key={googleApiKey}";
        var payload = new CreateSessionBody { mapType = "streetview", language = "en-US", region = "US" };
        string json = JsonUtility.ToJson(payload);
        using (UnityWebRequest req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("X-Goog-Api-Key", googleApiKey);
            // Ask only for needed fields to avoid 400 per Map Tiles API field mask rules
            req.SetRequestHeader("X-Goog-FieldMask", "session,tileWidth,tileHeight");
            yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
            if (req.result != UnityWebRequest.Result.Success)
#else
            if (req.isNetworkError || req.isHttpError)
#endif
            {
                Debug.LogError($"[GoogleStreetViewReal360] createSession failed: {req.error} (HTTP {req.responseCode})\n{req.downloadHandler.text}");
                yield break;
            }
            // Expect a JSON with a session token field, e.g., { "session": "...", "tileWidth":512, ... }
            var resp = req.downloadHandler.text;
            // Prefer strong typed parsing
            CreateSessionResp data = null;
            try { data = JsonUtility.FromJson<CreateSessionResp>(resp); } catch {}
            if (data != null && !string.IsNullOrEmpty(data.session))
            {
                tilesSessionToken = data.session;
                tilesTileWidth = data.tileWidth;
                tilesTileHeight = data.tileHeight;
            }
            else
            {
                // fallback simple extraction
                tilesSessionToken = ExtractJsonStringField(resp, "session");
                int.TryParse(ExtractJsonStringField(resp, "tileWidth"), out tilesTileWidth);
                int.TryParse(ExtractJsonStringField(resp, "tileHeight"), out tilesTileHeight);
            }
            if (string.IsNullOrEmpty(tilesSessionToken))
            {
                Debug.LogError($"[GoogleStreetViewReal360] createSession succeeded but no session field in response. Body= {resp}");
                yield break;
            }
        }
    }

    // Resolve panoId for current location
    private IEnumerator ResolveStreetViewPanoId()
    {
        tilesPanoId = string.Empty;
        string locationParam = !string.IsNullOrEmpty(address)
            ? UnityWebRequest.EscapeURL(address)
            : $"{latitude:F6},{longitude:F6}";
        // Prefer outdoor car-captured pano by using source=outdoor and radius
        string url = $"https://maps.googleapis.com/maps/api/streetview/metadata?location={locationParam}&key={googleApiKey}";
        if (preferOutdoor)
        {
            url += "&source=outdoor";
        }
        if (metadataSearchRadiusMeters > 0)
        {
            url += $"&radius={metadataSearchRadiusMeters}";
        }
        // Expand radius loop if requireGoogleCopyright
        int startRadius = metadataSearchRadiusMeters > 0 ? metadataSearchRadiusMeters : 50;
        int maxRadius = Mathf.Max(startRadius, maxSearchRadiusMeters);
        bool accepted = false;
        for (int r = startRadius; r <= maxRadius && !accepted; r += Mathf.Max(10, searchRadiusStepMeters))
        {
            string query = url;
            if (preferOutdoor) query += "&source=outdoor";
            query += $"&radius={r}";
            using (UnityWebRequest req = UnityWebRequest.Get(query))
            {
                req.timeout = 15;
                yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
                if (req.result != UnityWebRequest.Result.Success)
#else
                if (req.isNetworkError || req.isHttpError)
#endif
                {
                    Debug.LogError($"[GoogleStreetViewReal360] Street View metadata failed: {req.error}\n{req.downloadHandler.text}");
                    yield break;
                }
                string resp = req.downloadHandler.text;
                StreetViewMetadataResponse meta = null;
                try { meta = JsonUtility.FromJson<StreetViewMetadataResponse>(resp); } catch {}
                string status = meta != null ? meta.status : ExtractJsonStringField(resp, "status");
                if (string.IsNullOrEmpty(status) || !string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string pano = meta != null ? (!string.IsNullOrEmpty(meta.pano_id) ? meta.pano_id : meta.panoId) : ExtractJsonStringField(resp, "pano_id");
                string copy = meta != null ? meta.copyright : ExtractJsonStringField(resp, "copyright");
                bool copyrightOk = !requireGoogleCopyright || (!string.IsNullOrEmpty(copy) && copy.IndexOf("Google", StringComparison.OrdinalIgnoreCase) >= 0);
                if (string.IsNullOrEmpty(pano) || !copyrightOk)
                {
                    continue; // try next radius
                }
                tilesPanoId = pano;
                accepted = true;
            }
        }
        if (!accepted)
        {
            if (requireGoogleCopyright)
            {
                // 严格要求 Google 版权时，不回退到 UGC，直接结束，外层可做随机重试
                yield break;
            }
            Debug.LogWarning("[GoogleStreetViewReal360] No Google-copyright pano found within radius; falling back to first metadata result (UGC allowed)");
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                req.timeout = 15;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var resp = req.downloadHandler.text;
                    tilesPanoId = ExtractJsonStringField(resp, "pano_id");
                    if (string.IsNullOrEmpty(tilesPanoId)) tilesPanoId = ExtractJsonStringField(resp, "panoId");
                }
            }
            if (string.IsNullOrEmpty(tilesPanoId))
            {
                yield break;
            }
        }

        // Fetch tiles metadata (image size, maxZoom, tile dimensions) via Map Tiles API
        yield return StartCoroutine(FetchStreetViewTilesMetadata());
    }

    // 公有方法：随机坐标处加载街景（优先 Google 版权+outdoor）
    public void LoadRandomPanorama()
    {
        if (isLoading) return;
        StartCoroutine(LoadRandomPanoramaCoroutine());
    }

    private IEnumerator LoadRandomPanoramaCoroutine()
    {
        isLoading = true;
        isRandomLoading = true;
        int attempts = 0;
        string lastError = string.Empty;
        while (attempts < Mathf.Max(1, randomMaxAttempts))
        {
            attempts++;
            // 随机生成可用的经纬度（优先覆盖白名单）
            Vector2 latLng = PickRandomCoveredLatLng();
            double lat = latLng.x;
            double lng = latLng.y;
            latitude = lat;
            longitude = lng;
            address = string.Empty;

            if (useTilesAPI)
            {
                // 执行 Tiles 管线（CreateSession -> Resolve panoId -> Fetch metadata -> Download tiles）
                yield return StartCoroutine(DownloadAndBuildTilesPanorama());
                if (!string.IsNullOrEmpty(tilesPanoId))
                {
                    isLoading = false;
                    isRandomLoading = false;
                    yield break;
                }
            }
            else
            {
                // 执行 Static API 管线（6 面立方体贴图）
                CalculateTileGrid();
                yield return StartCoroutine(DownloadAllTiles());
                if (downloadedTiles != null && downloadedTiles.Count > 0)
                {
                    // 仅当至少有一面成功时再尝试生成
                    bool any = false;
                    for (int i = 0; i < downloadedTiles.Count; i++) { if (downloadedTiles[i] != null) { any = true; break; } }
                    if (any)
                    {
                        if (useCubemap)
                        {
                            yield return StartCoroutine(CreateCubemap());
                        }
                        else
                        {
                            yield return StartCoroutine(CreateEquirectangularPanorama());
                        }
                        isLoading = false;
                        isRandomLoading = false;
                        yield break;
                    }
                }
            }
            yield return null;
        }
        isLoading = false;
        isRandomLoading = false;
        Debug.LogWarning("[GoogleStreetViewReal360] Random world attempts exhausted; no Google-owned pano found in allotted tries");
    }

    private void EnsureDefaultCoverageWhitelist()
    {
        if (!useCoverageWhitelist) return;
        if (coverageWhitelist == null) coverageWhitelist = new List<LatLngRect>();
        if (coverageWhitelist.Count > 0) return;
        coverageWhitelist.AddRange(new List<LatLngRect>
        {
            new LatLngRect { name = "USA East", minLat = 25f, maxLat = 45f, minLng = -85f, maxLng = -70f },
            new LatLngRect { name = "USA West", minLat = 32f, maxLat = 49f, minLng = -125f, maxLng = -114f },
            new LatLngRect { name = "Western Europe", minLat = 41f, maxLat = 55f, minLng = -5f, maxLng = 15f },
            new LatLngRect { name = "Central Europe", minLat = 45f, maxLat = 55f, minLng = 8f, maxLng = 25f },
            new LatLngRect { name = "UK/Ireland", minLat = 50f, maxLat = 57f, minLng = -10f, maxLng = 2f },
            new LatLngRect { name = "Japan", minLat = 31f, maxLat = 43.5f, minLng = 130f, maxLng = 141.5f },
            new LatLngRect { name = "South Korea", minLat = 34f, maxLat = 38f, minLng = 126f, maxLng = 129f },
            new LatLngRect { name = "Taiwan", minLat = 21.8f, maxLat = 25.5f, minLng = 120f, maxLng = 122.1f },
            new LatLngRect { name = "Australia East", minLat = -38f, maxLat = -27f, minLng = 144f, maxLng = 153.6f },
            new LatLngRect { name = "New Zealand North", minLat = -39f, maxLat = -35f, minLng = 174f, maxLng = 177.5f }
        });
    }

    private Vector2 PickRandomCoveredLatLng()
    {
        if (!useCoverageWhitelist || coverageWhitelist == null || coverageWhitelist.Count == 0)
        {
            // 回退：全球采样但避免极地
            return new Vector2(UnityEngine.Random.Range(-60f, 75f), UnityEngine.Random.Range(-180f, 180f));
        }
        // 随机挑选一个矩形，再在该矩形内均匀采样
        int idx = UnityEngine.Random.Range(0, coverageWhitelist.Count);
        var rect = coverageWhitelist[idx];
        float lat = UnityEngine.Random.Range(rect.minLat, rect.maxLat);
        float lng = UnityEngine.Random.Range(rect.minLng, rect.maxLng);
        return new Vector2(lat, lng);
    }

    private IEnumerator FetchStreetViewTilesMetadata()
    {
        string url = $"https://tile.googleapis.com/v1/streetview/metadata?panoId={tilesPanoId}&session={tilesSessionToken}&key={googleApiKey}";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 15;
            req.SetRequestHeader("X-Goog-Api-Key", googleApiKey);
            // Request fields including neighbor links; omit location if not supported
            req.SetRequestHeader("X-Goog-FieldMask", "imageWidth,imageHeight,tileWidth,tileHeight,links,links.heading,links.panoId");
            yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
            if (req.result != UnityWebRequest.Result.Success)
#else
            if (req.isNetworkError || req.isHttpError)
#endif
            {
                Debug.LogError($"[GoogleStreetViewReal360] Street View tiles metadata failed: {req.error}\n{req.downloadHandler.text}");
                yield break;
            }
            string resp = req.downloadHandler.text;
            int.TryParse(ExtractJsonStringField(resp, "imageWidth"), out tilesImageWidth);
            int.TryParse(ExtractJsonStringField(resp, "imageHeight"), out tilesImageHeight);
            int.TryParse(ExtractJsonStringField(resp, "tileWidth"), out tilesTileWidth);
            int.TryParse(ExtractJsonStringField(resp, "tileHeight"), out tilesTileHeight);
            // Parse neighbor links to public list
            ParseNeighborLinks(resp);
            // Tiles metadata may not include lat/lng → fetch via Static Metadata
            yield return StartCoroutine(FetchLatLngFromStaticMetadata(tilesPanoId));
            // Street View tiles documented zoom range is [0,5]; clamp later using this constant
            tilesMaxZoom = 5;
        }
    }

    [Serializable]
    public class NeighborLink
    {
        public string panoId;
        public float heading;
    }

    // Exposed list of neighbor links for UI to use
    public List<NeighborLink> neighborLinks = new List<NeighborLink>();

    private void ParseNeighborLinks(string json)
    {
        neighborLinks.Clear();
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            // Very light extraction: find occurrences of panoId and heading pairs
            // Prefer strong JSON model, but keep tolerant to field presence
            // Split by 'links' array segments
            if (json.IndexOf("links", StringComparison.OrdinalIgnoreCase) < 0) return;
            // Rough parse: look for {"panoId":"...","heading":number}
            var panoIdMatches = Regex.Matches(json, "\\\"panoId\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"");
            var headingMatches = Regex.Matches(json, "\\\"heading\\\"\\s*:\\s*([0-9\\.\\-]+)");
            int count = Math.Min(panoIdMatches.Count, headingMatches.Count);
            for (int i = 0; i < count; i++)
            {
                string pid = panoIdMatches[i].Groups[1].Value;
                float h = 0f; float.TryParse(headingMatches[i].Groups[1].Value, out h);
                if (!string.IsNullOrEmpty(pid))
                {
                    neighborLinks.Add(new NeighborLink { panoId = pid, heading = h });
                }
            }
        }
        catch {}
    }

    private void ParseLatLng(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            // Support both flattened and nested latLng
            var latMatch = Regex.Match(json, "\\\"latitude\\\"\\s*:\\s*([0-9\\.\\-]+)");
            var lngMatch = Regex.Match(json, "\\\"longitude\\\"\\s*:\\s*([0-9\\.\\-]+)");
            if (latMatch.Success && lngMatch.Success)
            {
                double.TryParse(latMatch.Groups[1].Value, out currentPanoLat);
                double.TryParse(lngMatch.Groups[1].Value, out currentPanoLng);
                Debug.Log($"[StreetView] Pano LatLng: {currentPanoLat:F6}, {currentPanoLng:F6} (panoId={tilesPanoId})");
                if (autoResolvePlaceInfo)
                {
                    StartCoroutine(ReverseGeocode(currentPanoLat, currentPanoLng));
                }
            }
        }
        catch {}
    }

    private IEnumerator FetchLatLngFromStaticMetadata(string panoId)
    {
        if (string.IsNullOrEmpty(panoId)) yield break;
        string url = $"https://maps.googleapis.com/maps/api/streetview/metadata?pano={UnityWebRequest.EscapeURL(panoId)}&key={googleApiKey}";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 15;
            yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
            if (req.result != UnityWebRequest.Result.Success)
#else
            if (req.isNetworkError || req.isHttpError)
#endif
            {
                yield break;
            }
            string resp = req.downloadHandler.text;
            var latMatch = Regex.Match(resp, "\\\"lat\\\"\\s*:\\s*([0-9\\.\\-]+)");
            var lngMatch = Regex.Match(resp, "\\\"lng\\\"\\s*:\\s*([0-9\\.\\-]+)");
            if (latMatch.Success && lngMatch.Success)
            {
                double.TryParse(latMatch.Groups[1].Value, out currentPanoLat);
                double.TryParse(lngMatch.Groups[1].Value, out currentPanoLng);
                Debug.Log($"[StreetView] Pano LatLng: {currentPanoLat:F6}, {currentPanoLng:F6} (panoId={tilesPanoId})");
                if (autoResolvePlaceInfo)
                {
                    StartCoroutine(ReverseGeocode(currentPanoLat, currentPanoLng));
                }
            }
        }
    }

    private IEnumerator ReverseGeocode(double lat, double lng)
    {
        string url = $"https://maps.googleapis.com/maps/api/geocode/json?latlng={lat:F6},{lng:F6}&language={UnityWebRequest.EscapeURL(geocodeLanguage)}&key={googleApiKey}";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 15;
            yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
            if (req.result != UnityWebRequest.Result.Success)
#else
            if (req.isNetworkError || req.isHttpError)
#endif
            {
                yield break;
            }
            string resp = req.downloadHandler.text;
            ExtractPlaceInfo(resp);
        }
    }

    private void ExtractPlaceInfo(string json)
    {
        // Reset
        currentFormattedAddress = string.Empty;
        currentCountry = string.Empty;
        currentLocality = string.Empty;
        currentAdminArea = string.Empty;
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            // 1) 尝试强类型解析（JsonUtility 支持该结构）
            GeocodeResponse model = null;
            try { model = JsonUtility.FromJson<GeocodeResponse>(json); } catch {}
            if (model != null && model.results != null && model.results.Length > 0)
            {
                var r = model.results[0];
                currentFormattedAddress = r.formatted_address ?? string.Empty;
                if (r.address_components != null)
                {
                    foreach (var c in r.address_components)
                    {
                        if (c?.types == null) continue;
                        string name = c.long_name ?? string.Empty;
                        // country
                        if (string.IsNullOrEmpty(currentCountry) && HasType(c.types, "country"))
                        {
                            currentCountry = name;
                            continue;
                        }
                        // locality or fallbacks（postal_town/administrative_area_level_2/sublocality/ward 等地区会做城市兜底）
                        if (string.IsNullOrEmpty(currentLocality))
                        {
                            if (HasType(c.types, "locality") || HasType(c.types, "postal_town") || HasType(c.types, "administrative_area_level_2") || HasType(c.types, "sublocality") || HasType(c.types, "sublocality_level_1") || HasType(c.types, "ward"))
                            {
                                currentLocality = name;
                                continue;
                            }
                        }
                        // state/province
                        if (string.IsNullOrEmpty(currentAdminArea) && HasType(c.types, "administrative_area_level_1"))
                        {
                            currentAdminArea = name;
                            continue;
                        }
                    }
                }
            }

            // 2) 回退：若强类型失败或未填到，则保持 formatted_address 同时尽量用之前的简单 regex 提取
            if (string.IsNullOrEmpty(currentFormattedAddress))
            {
                var addr = Regex.Match(json, "\\\"formatted_address\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"");
                if (addr.Success) currentFormattedAddress = addr.Groups[1].Value;
            }

            Debug.Log($"[StreetView] Place: {currentFormattedAddress} | City={currentLocality} | State={currentAdminArea} | Country={currentCountry}");
        }
        catch {}
    }

    [Serializable]
    private class GeocodeResponse { public GeocodeResult[] results; public string status; }
    [Serializable]
    private class GeocodeResult { public GeocodeAddressComponent[] address_components; public string formatted_address; }
    [Serializable]
    private class GeocodeAddressComponent { public string long_name; public string short_name; public string[] types; }

    private static bool HasType(string[] types, string key)
    {
        if (types == null || types.Length == 0) return false;
        for (int i = 0; i < types.Length; i++)
        {
            if (string.Equals(types[i], key, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    // Helper for external UI to navigate to a neighbor by index
    public void NavigateToNeighbor(int index)
    {
        if (neighborLinks == null || neighborLinks.Count == 0) return;
        if (index < 0 || index >= neighborLinks.Count) return;
        string nextPano = neighborLinks[index].panoId;
        StartCoroutine(LoadByPanoId(nextPano));
    }

    private IEnumerator LoadByPanoId(string panoId)
    {
        if (string.IsNullOrEmpty(panoId)) yield break;
        // Use current session; if none, create one
        if (string.IsNullOrEmpty(tilesSessionToken))
        {
            yield return StartCoroutine(CreateTilesSession());
            if (string.IsNullOrEmpty(tilesSessionToken)) yield break;
        }
        tilesPanoId = panoId;
        yield return StartCoroutine(FetchStreetViewTilesMetadata());
        useTilesAPI = true;
        yield return StartCoroutine(DownloadAndBuildTilesPanorama());
    }

    private static string ExtractJsonStringField(string json, string field)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(field)) return string.Empty;
        // Simple non-regex search for pattern: "field":"value"
        string needle = $"\"{field}\":\"";
        int i = json.IndexOf(needle, StringComparison.Ordinal);
        if (i < 0) return string.Empty;
        int start = i + needle.Length;
        int end = json.IndexOf('"', start);
        if (end < 0 || end <= start) return string.Empty;
        return json.Substring(start, end - start);
    }

    private IEnumerator CreateCubemap()
    {
        
        
        // Check if we have all 6 faces
        int validFaces = 0;
        for (int i = 0; i < 6; i++)
        {
            if (downloadedTiles[i] != null) validFaces++;
        }
        
        if (validFaces == 0)
        {
            Debug.LogError("[GoogleStreetViewReal360] No valid cubemap faces downloaded!");
            yield break;
        }
        
        
        
        // Get face size from first valid image
        int faceSize = 640;
        for (int i = 0; i < 6; i++)
        {
            if (downloadedTiles[i] != null)
            {
                faceSize = downloadedTiles[i].width;
                break;
            }
        }
        
        // Create cubemap (enable mipmaps to reduce seams)
        Cubemap cubemap = new Cubemap(faceSize, TextureFormat.RGB24, true);
        cubemap.name = "GoogleStreetViewCubemap";
        
        // Unity Cubemap faces in standard orientation:
        // PositiveX = Right, NegativeX = Left
        // PositiveY = Up,    NegativeY = Down  
        // PositiveZ = Front, NegativeZ = Back
        
        // Our download order: Front(0°), Right(90°), Back(180°), Left(270°), Up(90°), Down(-90°)
        // Unity 6-sided skybox expects: Front=+Z, Back=-Z, Right=+X, Left=-X, Up=+Y, Down=-Y
        // Always store cubemap faces in standard mapping. Any optional flip will be applied at skybox assignment stage only.
        CubemapFace[] unityFaces = {
            CubemapFace.PositiveZ,  // Front(0°)
            CubemapFace.PositiveX,  // Right(90°)
            CubemapFace.NegativeZ,  // Back(180°)
            CubemapFace.NegativeX,  // Left(270°)
            CubemapFace.PositiveY,  // Up(90°)
            CubemapFace.NegativeY   // Down(-90°)
        };
        string[] faceNames = { "Front", "Right", "Back", "Left", "Up", "Down" };
        
        for (int i = 0; i < 6; i++)
        {
            if (downloadedTiles[i] != null)
            {
                Color[] pixels = downloadedTiles[i].GetPixels();
                // Flip vertical for all faces (including Up/Down) per user's orientation requirement
                var face = unityFaces[i];
                FlipPixelsVertical(pixels, faceSize);
                cubemap.SetPixels(pixels, face);
                
                
                
                // Clean up source image
                Destroy(downloadedTiles[i]);
            }
            else
            {
                // Fill missing face with black
                Color[] blackPixels = new Color[faceSize * faceSize];
                for (int j = 0; j < blackPixels.Length; j++)
                {
                    blackPixels[j] = Color.black;
                }
                cubemap.SetPixels(blackPixels, unityFaces[i]);
                
                Debug.LogWarning($"[GoogleStreetViewReal360] Missing {faceNames[i]} face, filled with black");
            }
            
            yield return null; // Yield for each face
        }
        
        // Reduce seams: smooth face borders, clamp sampling, trilinear filtering
        cubemap.SmoothEdges(2);
        cubemap.wrapMode = TextureWrapMode.Clamp;
        cubemap.filterMode = FilterMode.Trilinear;
        cubemap.Apply(true);
        downloadedTiles.Clear();
        
        // Apply cubemap to skybox
        ApplyCubemapToSkybox(cubemap);
        
        
    }

    private static void FlipPixelsVertical(Color[] pixels, int size)
    {
        // In-place vertical flip for square image stored in row-major order
        int rowLength = size;
        for (int yTop = 0, yBottom = size - 1; yTop < yBottom; yTop++, yBottom--)
        {
            int topIndex = yTop * rowLength;
            int bottomIndex = yBottom * rowLength;
            for (int x = 0; x < rowLength; x++)
            {
                Color tmp = pixels[topIndex + x];
                pixels[topIndex + x] = pixels[bottomIndex + x];
                pixels[bottomIndex + x] = tmp;
            }
        }
    }

    private IEnumerator CreateEquirectangularPanorama()
    {
        
        
        // Count valid images and get dimensions
        int validImages = 0;
        int imageWidth = 640;
        int imageHeight = 640;
        
        for (int i = 0; i < downloadedTiles.Count; i++)
        {
            if (downloadedTiles[i] != null)
            {
                validImages++;
                imageWidth = downloadedTiles[i].width;
                imageHeight = downloadedTiles[i].height;
            }
        }
        
        if (validImages == 0)
        {
            Debug.LogError("[GoogleStreetViewReal360] No valid images to stitch!");
            yield break;
        }
        
        
        
        // Create standard equirectangular panorama (2:1 aspect ratio)
        int panoramaWidth = 2048;  // Standard width
        int panoramaHeight = 1024; // Standard height (2:1 ratio)
        
        Texture2D panorama = new Texture2D(panoramaWidth, panoramaHeight, TextureFormat.RGB24, false);
        panorama.name = "GoogleStreetView360Panorama";
        
        
        
        // Convert each pixel from equirectangular to perspective projection
        for (int y = 0; y < panoramaHeight; y++)
        {
            for (int x = 0; x < panoramaWidth; x++)
            {
                // Convert equirectangular coordinates to spherical coordinates
                float u = (float)x / panoramaWidth;        // 0 to 1 (longitude)
                float v = (float)y / panoramaHeight;       // 0 to 1 (latitude)
                
                // Convert to spherical coordinates
                float longitude = u * 2.0f * Mathf.PI;    // 0 to 2π (horizontal)
                float latitude = v * Mathf.PI;             // 0 to π (vertical: 0=top/north, π=bottom/south)
                
                // Convert to 3D unit vector
                float sinLat = Mathf.Sin(latitude);
                float cosLat = Mathf.Cos(latitude);
                float sinLon = Mathf.Sin(longitude);
                float cosLon = Mathf.Cos(longitude);
                
                Vector3 direction = new Vector3(
                    sinLat * cosLon,  // X
                    cosLat,           // Y (up)
                    sinLat * sinLon   // Z
                );
                
                // Calculate which source image this direction belongs to
                float heading = Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg;
                if (heading < 0) heading += 360f;
                
                // Determine which type of image to use based on the direction
                int sourceImageIndex = -1;
                bool useVerticalImage = false;
                
                // Check if we should use vertical images (near top or bottom)
                float verticalAngle = Mathf.Abs(direction.y); // How much pointing up/down
                
                if (verticalAngle > 0.7f) // About 45° from horizontal
                {
                    // Use vertical images for top/bottom regions
                    useVerticalImage = true;
                    
                    if (direction.y > 0) // Looking up (sky) - use DOWN image (pitch=-90°)
                    {
                        sourceImageIndex = tilesPerRow + 1; // Down image index (pitch=-90°) - SWAPPED
                    }
                    else // Looking down (ground) - use UP image (pitch=90°)
                    {
                        sourceImageIndex = tilesPerRow; // Up image index (pitch=90°) - SWAPPED
                    }
                }
                else
                {
                    // Use horizontal images for side regions
                    float minAngleDiff = float.MaxValue;
                    
                    for (int i = 0; i < tilesPerRow; i++)
                    {
                        if (downloadedTiles[i] != null)
                        {
                            float imageHeading;
                            if (tilesPerRow == 3)
                            {
                                float[] headings = { 60f, 180f, 300f };
                                imageHeading = headings[i];
                            }
                            else
                            {
                                imageHeading = (float)i / tilesPerRow * 360f;
                            }
                            
                            float angleDiff = Mathf.Abs(Mathf.DeltaAngle(heading, imageHeading));
                            if (angleDiff < minAngleDiff)
                            {
                                minAngleDiff = angleDiff;
                                sourceImageIndex = i;
                            }
                        }
                    }
                }
                
                Color pixelColor = Color.black;
                
                if (sourceImageIndex >= 0 && downloadedTiles[sourceImageIndex] != null)
                {
                    Texture2D sourceImage = downloadedTiles[sourceImageIndex];
                    
                    if (useVerticalImage)
                    {
                        // Handle vertical images (up/down)
                        bool isUpImage = direction.y > 0;
                        
                        // For vertical images, use different coordinate system
                        Vector3 forward, right, up;
                        
                        if (isUpImage)
                        {
                            // Looking UP (sky) - pitch=90° image
                            // Camera is pointing up, so forward=up, right=east, up=north
                            forward = Vector3.up;
                            right = Vector3.right;   // East
                            up = Vector3.forward;    // North
                        }
                        else
                        {
                            // Looking DOWN (ground) - pitch=-90° image  
                            // Camera is pointing down, so forward=down, right=east, up=south
                            forward = Vector3.down;
                            right = Vector3.right;   // East
                            up = Vector3.back;       // South (flipped from North)
                        }
                        
                        // Project direction onto the vertical image plane
                        float dotForward = Vector3.Dot(direction, forward);
                        float dotRight = Vector3.Dot(direction, right);
                        float dotUp = Vector3.Dot(direction, up);
                        
                        // Only sample if the direction is within the FOV of this image
                        if (dotForward > 0) // In the right direction (up or down)
                        {
                            // Convert to perspective projection coordinates
                            float fovRad = 120f * Mathf.Deg2Rad; // FOV in radians
                            float scale = Mathf.Tan(fovRad * 0.5f);
                            
                            float projX = dotRight / dotForward * scale;
                            float projY = dotUp / dotForward * scale;
                            
                            // Convert to image coordinates (0 to 1)
                            float imgU = (projX / scale + 1.0f) * 0.5f;
                            float imgV = (projY / scale + 1.0f) * 0.5f;
                            
                            // Check if within image bounds
                            if (imgU >= 0 && imgU <= 1 && imgV >= 0 && imgV <= 1)
                            {
                                int srcX = Mathf.RoundToInt(imgU * (imageWidth - 1));
                                int srcY = Mathf.RoundToInt((1.0f - imgV) * (imageHeight - 1)); // Flip Y
                                
                                srcX = Mathf.Clamp(srcX, 0, imageWidth - 1);
                                srcY = Mathf.Clamp(srcY, 0, imageHeight - 1);
                                
                                pixelColor = sourceImage.GetPixel(srcX, srcY);
                            }
                        }
                    }
                    else
                    {
                        // Handle horizontal images (original code)
                        float sourceHeading;
                        if (tilesPerRow == 3)
                        {
                            float[] headings = { 60f, 180f, 300f };
                            sourceHeading = headings[sourceImageIndex];
                        }
                        else
                        {
                            sourceHeading = (float)sourceImageIndex / tilesPerRow * 360f;
                        }
                        
                        // Convert direction to the source image's local coordinate system
                        float headingRad = sourceHeading * Mathf.Deg2Rad;
                        Vector3 forward = new Vector3(Mathf.Cos(headingRad), 0, Mathf.Sin(headingRad));
                        Vector3 right = new Vector3(-Mathf.Sin(headingRad), 0, Mathf.Cos(headingRad));
                        Vector3 up = Vector3.up;
                        
                        // Project direction onto the source image plane
                        float dotForward = Vector3.Dot(direction, forward);
                        float dotRight = Vector3.Dot(direction, right);
                        float dotUp = Vector3.Dot(direction, up);
                        
                        // Only sample if the direction is within the FOV of this image
                        if (dotForward > 0) // In front of the camera
                        {
                            // Convert to perspective projection coordinates
                            float fovRad = 120f * Mathf.Deg2Rad; // FOV in radians
                            float scale = Mathf.Tan(fovRad * 0.5f);
                            
                            float projX = dotRight / dotForward * scale;
                            float projY = dotUp / dotForward * scale;
                            
                            // Convert to image coordinates (0 to 1)
                            float imgU = (projX / scale + 1.0f) * 0.5f;
                            float imgV = (projY / scale + 1.0f) * 0.5f;
                            
                            // Check if within image bounds
                            if (imgU >= 0 && imgU <= 1 && imgV >= 0 && imgV <= 1)
                            {
                                int srcX = Mathf.RoundToInt(imgU * (imageWidth - 1));
                                int srcY = Mathf.RoundToInt((1.0f - imgV) * (imageHeight - 1)); // Flip Y
                                
                                srcX = Mathf.Clamp(srcX, 0, imageWidth - 1);
                                srcY = Mathf.Clamp(srcY, 0, imageHeight - 1);
                                
                                pixelColor = sourceImage.GetPixel(srcX, srcY);
                            }
                        }
                    }
                }
                
                panorama.SetPixel(x, y, pixelColor);
            }
            
            // Yield every few rows to prevent frame drops
            if (y % 20 == 0)
            {
                
                yield return null;
            }
        }
        
        panorama.Apply();
        
        // Clean up source images
        foreach (var tile in downloadedTiles)
        {
            if (tile != null) Destroy(tile);
        }
        downloadedTiles.Clear();
        
        // Apply to skybox
        ApplyToSkybox(panorama);
        
        
        
        
    }

    private void ApplyToSkybox(Texture2D texture)
    {
        if (skyboxMaterial == null)
        {
            Debug.LogError("[GoogleStreetViewReal360] No skybox material assigned!");
            return;
        }

        // Ensure proper skybox settings
        skyboxMaterial.SetFloat("_Mapping", 1);      // Latitude-Longitude Layout
        skyboxMaterial.SetFloat("_ImageType", 0);    // 360 Degrees
        skyboxMaterial.SetFloat("_MirrorOnBack", 0); // No mirroring
        skyboxMaterial.SetFloat("_Layout", 0);       // None (single eye)
        skyboxMaterial.SetFloat("_Exposure", 1.0f);
        skyboxMaterial.SetFloat("_Rotation", 0);
        
        skyboxMaterial.SetTexture("_MainTex", texture);
        RenderSettings.skybox = skyboxMaterial;
        DynamicGI.UpdateEnvironment();
        
        
    }

    private void ApplyCubemapToSkybox(Cubemap cubemap)
    {
        if (skyboxMaterial == null)
        {
            Debug.LogError("[GoogleStreetViewReal360] No skybox material assigned!");
            return;
        }

        // Check if material uses 6-Sided shader
        if (skyboxMaterial.shader.name != "Skybox/6 Sided")
        {
            Debug.LogWarning($"[GoogleStreetViewReal360] Skybox material uses {skyboxMaterial.shader.name}, switching to Skybox/6 Sided for Cubemap");
            skyboxMaterial.shader = Shader.Find("Skybox/6 Sided");
        }

        // Prefer using Skybox/Cubemap material with single cubemap to avoid seam from per-face sampling
        if (skyboxMaterial.shader.name != "Skybox/Cubemap")
        {
            skyboxMaterial.shader = Shader.Find("Skybox/Cubemap");
        }
        
        // Build a temporary Cubemap asset with left/right flipped sampling by remapping faces in data layer
        // Here we already wrote pixels into cubemap with standard mapping; create a view that flips L/R at shader level via rotation
        // For Skybox/Cubemap, we can rotate environment instead of swapping faces
        skyboxMaterial.SetTexture("_Tex", cubemap);
        skyboxMaterial.SetFloat("_Rotation", 0f);
        
        skyboxMaterial.SetFloat("_Exposure", 1.0f);
        skyboxMaterial.SetFloat("_Rotation", 0);
        
        RenderSettings.skybox = skyboxMaterial;
        DynamicGI.UpdateEnvironment();
        
        
    }

    // No per-face extraction needed when using Skybox/Cubemap

    /// <summary>
    /// Clean up downloaded tiles to free memory
    /// </summary>
    public void ClearTiles()
    {
        foreach (var tile in downloadedTiles)
        {
            if (tile != null) Destroy(tile);
        }
        downloadedTiles.Clear();
    }

    private void OnDestroy()
    {
        ClearTiles();
    }

    // Quick test methods
    
    
    
}
