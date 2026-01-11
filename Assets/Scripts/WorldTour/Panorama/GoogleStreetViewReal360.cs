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
    [NonSerialized] public float currentPanoHeadingDeg = float.NaN;
    [NonSerialized] public AudioClip currentAmbienceClip; // Selected city's ambience
    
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
        public AudioClip ambienceClip; // Ambience for this city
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
    // Read-only current panoId for external (Inspector/other scripts)
    public string CurrentPanoId { get { return tilesPanoId; } }
    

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

    [Header("Neighbor Preload (Tiles & Cubemap)")]
    [Tooltip("Preload neighbor panoramas after current pano loads")] 
    public bool preloadNeighbors = true;
    [Tooltip("How many neighbors to preload (based on heading proximity)")] 
    public int neighborPreloadCount = 2;
    
    [Tooltip("Max cached preloaded panoramas for quick reuse")] 
    public int preloadCacheCapacity = 3;

    [Header("Tiles Quality")]
    [Tooltip("If enabled, ignore tilesZoom and always request the lowest tiles resolution (z=0)")] 
    public bool forceLowestTilesResolution = false;

    [Header("Tiles Progressive Refinement")]
    [Tooltip("Progressively refine from a low-res baseline (z=0) to tilesZoom focusing on camera FOV")] 
    public bool progressiveTiles = true;
    [Tooltip("Horizontal FOV (degrees) used to prioritize columns for refinement")] 
    public float progressiveFovDegrees = 100f;
    [Tooltip("Max columns to refine per cycle")] 
    public int progressiveColumnsPerCycle = 2;
    [Tooltip("Call Texture.Apply() after downloading this many tiles (to reduce stalls)")] 
    public int progressiveApplyEveryTiles = 2;
    [Tooltip("Yaw-to-column mapping offset in degrees (fixes forward/left mismatch). Typical 90 or 180 depending on skybox mapping.")]
    public float progressiveYawOffsetDeg = 90f;

    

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

    // Fired when neighbor links are (re)parsed/updated
    public event Action OnNeighborsUpdated;
    public event Action OnPanoramaApplied;

    // Simple caches for preloaded neighbors
    private readonly Dictionary<string, Texture2D> tilesPanoCache = new Dictionary<string, Texture2D>();
    private readonly Dictionary<string, Cubemap> cubemapPanoCache = new Dictionary<string, Cubemap>();
    private readonly Queue<string> tilesCacheOrder = new Queue<string>();
    private readonly Queue<string> cubemapCacheOrder = new Queue<string>();

    [Header("Hi-Res Cache")]
    [Tooltip("Cache fully refined hi-res panoramas to avoid re-downloading when toggling neighbors")] 
    public bool cacheHiRes = true;
    [Tooltip("Max cached hi-res panoramas (equirectangular)")] 
    public int hiResCacheCapacity = 2;
    private readonly Dictionary<string, Texture2D> tilesHiResCache = new Dictionary<string, Texture2D>();
    private readonly Queue<string> tilesHiResOrder = new Queue<string>();
    [Tooltip("Max cached hi-res cubemaps")] 
    public int hiResCubemapCapacity = 2;
    private readonly Dictionary<string, Cubemap> cubemapHiResCache = new Dictionary<string, Cubemap>();
    private readonly Queue<string> cubemapHiResOrder = new Queue<string>();
    
    private int currentCityIndex = -1;
    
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
        if (loadOnStart && !string.IsNullOrEmpty(googleApiKey))
        {
            EnsureDefaultCityPresets();
            if (cityPresets != null && cityPresets.Count > 0)
            {
                currentCityIndex = Mathf.Clamp(currentCityIndex, -1, cityPresets.Count - 1);
                LoadNextCity();
            }
            else
            {
               
                StartCoroutine(LoadPanoramaCoroutine());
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
    

    /// <summary>
    /// Unified next random provider for external callers (e.g., WorldTourManager)
    /// </summary>
    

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
        Debug.Log("[StreetView] LoadPanoramaCoroutine started");
        float startTime = Time.realtimeSinceStartup;
        // Reset heading at the start of each load
        currentPanoHeadingDeg = float.NaN;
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
        Debug.Log("[StreetView] LoadPanoramaCoroutine finished");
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
        
        // Prefer using pano parameter to avoid 404 at random locations without imagery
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
                Debug.LogError(msg);
                yield break;
            }
        }

        // 2) Resolve panoId for current location (only if panoId is not specified)
        if (string.IsNullOrEmpty(tilesPanoId))
        {
            yield return StartCoroutine(ResolveStreetViewPanoId());
            if (string.IsNullOrEmpty(tilesPanoId))
            {
                var msg = "[GoogleStreetViewReal360] Failed to resolve Street View panoId for current location";
                Debug.LogError(msg);
                yield break;
            }
        }

        // Compute target pano dimensions from zoom and tile size
        // Clamp zoom and adopt tile size from metadata
        if (tilesZoom > tilesMaxZoom) tilesZoom = tilesMaxZoom;
        int tileW = tilesTileWidth;
        int tileH = tilesTileHeight;
        if (tileW <= 0 || tileH <= 0)
        {
            Debug.LogError("[GoogleStreetViewReal360] Invalid tile size from metadata. tileWidth/tileHeight must be > 0");
            yield break;
        }
        int assembleTileW = tileW;
        int assembleTileH = tileH;

        // Per docs: full-resolution image is at maxZoom (0..5). For lower zoom, effective image dims are downscaled by 2^(maxZoom - z)
        int requestZoom = forceLowestTilesResolution ? 0 : tilesZoom;
        if (requestZoom > tilesMaxZoom) requestZoom = tilesMaxZoom;
        int downScale = Mathf.Max(0, tilesMaxZoom - requestZoom);
        int effWidth = tilesImageWidth > 0 ? Mathf.Max(1, tilesImageWidth >> downScale) : ((1 << requestZoom) * tileW);
        int effHeight = tilesImageHeight > 0 ? Mathf.Max(1, tilesImageHeight >> downScale) : (Mathf.Max(1, 1 << (requestZoom - 1)) * tileH);

        int tilesX = Mathf.CeilToInt(effWidth / (float)tileW);
        int tilesY = Mathf.CeilToInt(effHeight / (float)tileH);
        // Assemble tile size reflects effective resolution at this zoom level to avoid padding/black areas
        assembleTileW = Mathf.Max(1, Mathf.CeilToInt(effWidth / (float)Mathf.Max(1, tilesX)));
        assembleTileH = Mathf.Max(1, Mathf.CeilToInt(effHeight / (float)Mathf.Max(1, tilesY)));
        int panoWidth = Mathf.Max(1, assembleTileW * Mathf.Max(1, tilesX));
        int panoHeight = Mathf.Max(1, assembleTileH * Mathf.Max(1, tilesY));

        // If a cached preview for this pano exists and progressive refinement is enabled,
        // use the preview as the base and skip rebuilding the low-res baseline
        if (!string.IsNullOrEmpty(tilesPanoId) && tilesPanoCache.TryGetValue(tilesPanoId, out var cachedPreview) && cachedPreview != null)
        {
            if (progressiveTiles)
            {
                // Show low-res preview first; prepare hi-res and start refinement in background to avoid main-thread stall
                if (panoramaViewer != null) { panoramaViewer.ApplyToSkybox(cachedPreview); if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke(); } else { ApplyToSkybox(cachedPreview); }
                StartCoroutine(PrepareHiResAndRefine(cachedPreview, requestZoom, tilesX, tilesY, panoWidth, panoHeight));
                yield break;
            }
            else
            {
                if (panoramaViewer != null) { panoramaViewer.ApplyToSkybox(cachedPreview); if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke(); } else ApplyToSkybox(cachedPreview);
                Debug.Log("[Tiles] Non-progressive mode: showing cached preview temporarily, will assemble full-res next");
            }
        }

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
        if (!progressiveTiles || requestZoom == 0)
        {
            // NEW: variable-size grid assembly (non-progressive path)
            GridPlan grid = PlanGrid(effWidth, effHeight, tileW, tileH, false);
            int panoWidthNP = grid.panoW;
            int panoHeightNP = grid.panoH;

            // Recreate pano with accurate size
            if (pano != null) Destroy(pano);
            pano = new Texture2D(panoWidthNP, panoHeightNP, TextureFormat.RGBA32, false);
#if UNITY_2021_2_OR_NEWER
            pano.wrapModeU = TextureWrapMode.Repeat;
            pano.wrapModeV = TextureWrapMode.Clamp;
#else
            pano.wrapMode = TextureWrapMode.Repeat;
#endif
            pano.filterMode = FilterMode.Bilinear;
            var clear = new Color[panoWidthNP * panoHeightNP];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.black;
            pano.SetPixels(0, 0, panoWidthNP, panoHeightNP, clear);

            int[] xOffset = new int[grid.tilesX];
            int[] yOffset = new int[grid.tilesY];
            PrefixSums(grid.colW, xOffset);
            PrefixSums(grid.rowH, yOffset);

            for (int ty = 0; ty < grid.tilesY; ty++)
            {
                for (int tx = 0; tx < grid.tilesX; tx++)
                {
                    int dstW = grid.colW[tx];
                    int dstH = grid.rowH[ty];
                    int dstX = xOffset[tx];
                    int dstY = panoHeightNP - (yOffset[ty] + dstH); // bottom aligned
                    float uScale = grid.uScale[tx];
                    float vScaleLocal = grid.vScale[ty];

                    yield return StartCoroutine(DownloadAndBlitTileRect(pano, requestZoom, tx, ty, dstX, dstY, dstW, dstH, uScale, vScaleLocal, () => { failedTiles++; }));
                }
            }
        }
        else
        {
           
            int baseZ = 0;
            
            int baseShift = Mathf.Max(0, tilesMaxZoom - baseZ);
            int baseEffW = tilesImageWidth > 0 ? Mathf.Max(1, tilesImageWidth >> baseShift) : Mathf.Max(1, (1 << baseZ) * tilesTileWidth);
            int baseEffH = tilesImageHeight > 0 ? Mathf.Max(1, tilesImageHeight >> baseShift) : Mathf.Max(1, (1 << Mathf.Max(0, baseZ - 1)) * tilesTileHeight);
         
            GridPlan baseGrid = PlanGrid(baseEffW, baseEffH, tilesTileWidth, tilesTileHeight, false);
         
            float sXb = panoWidth / (float)Mathf.Max(1, baseGrid.panoW);
            float sYb = panoHeight / (float)Mathf.Max(1, baseGrid.panoH);
            int[] xOffB = new int[baseGrid.tilesX];
            int[] yOffB = new int[baseGrid.tilesY];
            int[] colWB = new int[baseGrid.tilesX];
            int[] rowHB = new int[baseGrid.tilesY];
            for (int i = 0; i < baseGrid.tilesX; i++) colWB[i] = Mathf.Max(1, Mathf.RoundToInt(baseGrid.colW[i] * sXb));
            for (int j = 0; j < baseGrid.tilesY; j++) rowHB[j] = Mathf.Max(1, Mathf.RoundToInt(baseGrid.rowH[j] * sYb));
            PrefixSums(colWB, xOffB);
            PrefixSums(rowHB, yOffB);
        
            int sumWb = 0; for (int i = 0; i < colWB.Length; i++) sumWb += colWB[i];
            int sumHb = 0; for (int j = 0; j < rowHB.Length; j++) sumHb += rowHB[j];
            if (sumWb != panoWidth) colWB[colWB.Length - 1] = Mathf.Max(1, colWB[colWB.Length - 1] + (panoWidth - sumWb));
            if (sumHb != panoHeight) rowHB[rowHB.Length - 1] = Mathf.Max(1, rowHB[rowHB.Length - 1] + (panoHeight - sumHb));
            Debug.Log($"[TilesMeta] Baseline z={baseZ} tilesX={baseGrid.tilesX} tilesY={baseGrid.tilesY} effW={baseEffW} effH={baseEffH}");
            for (int ty = 0; ty < baseGrid.tilesY; ty++)
            {
                for (int tx = 0; tx < baseGrid.tilesX; tx++)
                {
                    int dstWb = colWB[tx];
                    int dstHb = rowHB[ty];
                    int dstXb = xOffB[tx];
                    int dstYb = panoHeight - (yOffB[ty] + dstHb);
                    float baseUScale = baseGrid.uScale[tx];
                    float baseVScaleLocal = baseGrid.vScale[ty];
                    yield return StartCoroutine(DownloadAndBlitTileRect(pano, baseZ, tx, ty, dstXb, dstYb, dstWb, dstHb, baseUScale, baseVScaleLocal, () => { failedTiles++; }));
                }
            }
            pano.Apply(false);

           
            float baseRatio = pano.height > 0 ? (pano.width / (float)pano.height) : 2f;
            if (Mathf.Abs(baseRatio - 2f) > 0.02f)
            {
                Texture2D normalizedBase = ResampleToTwoByOne(pano);
                if (normalizedBase != null)
                {
                    Destroy(pano);
                    pano = normalizedBase;
                }
            }

            // Show the base first
            if (panoramaViewer != null)
            {
                panoramaViewer.ApplyToSkybox(pano);
                if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke();
            }
            else
            {
                ApplyToSkybox(pano);
            }

          
            int refineAssembleW = Mathf.Max(1, pano.width / Mathf.Max(1, tilesX));
            int refineAssembleH = Mathf.Max(1, pano.height / Mathf.Max(1, tilesY));
            StartCoroutine(ProgressivelyRefineTiles(pano, requestZoom, tilesX, tilesY, refineAssembleW, refineAssembleH, pano.width, pano.height));
        
            yield break;
        }

        int totalTiles = tilesX * tilesY;
        if (failedTiles >= Mathf.Max(1, totalTiles / 10))
        {
            yield return StartCoroutine(FallbackStaticAPICubemap());
            yield break;
        }

        // Lightly smooth the internal tile seams (2px blend on grid lines)
        FixInternalTileSeams(pano, assembleTileW, assembleTileH, tilesX, tilesY, 2);
        // Ensure the meridian seam (first/last column) is continuous
        FixLongitudeSeam(pano);
        pano.Apply(false);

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
            if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke();
        }
        else
        {
          
            ApplyToSkybox(pano);
        }

    
        if (cacheHiRes && !string.IsNullOrEmpty(tilesPanoId))
        {
            AddToHiResTilesCache(tilesPanoId, pano);
        }

        yield break;
    }

    private IEnumerator PrepareHiResAndRefine(Texture2D cachedPreview, int requestZoom, int tilesX, int tilesY, int panoWidth, int panoHeight)
    {
        RenderTexture rt = RenderTexture.GetTemporary(panoWidth, panoHeight, 0, RenderTextureFormat.ARGB32);
        rt.filterMode = FilterMode.Bilinear;
        RenderTexture activeOld = RenderTexture.active;
        Graphics.Blit(cachedPreview, rt);
        RenderTexture.active = rt;

        Texture2D panoHi = new Texture2D(panoWidth, panoHeight, TextureFormat.RGBA32, false);
#if UNITY_2021_2_OR_NEWER
        panoHi.wrapModeU = TextureWrapMode.Repeat;
        panoHi.wrapModeV = TextureWrapMode.Clamp;
#else
        panoHi.wrapMode = TextureWrapMode.Repeat;
#endif
        panoHi.filterMode = FilterMode.Bilinear;
        panoHi.ReadPixels(new Rect(0, 0, panoWidth, panoHeight), 0, 0, false);
        panoHi.Apply(false);

        RenderTexture.active = activeOld;
        RenderTexture.ReleaseTemporary(rt);

        // Switch to hi-res base (initially upscaled low-res), then progressively refine on top
        if (panoramaViewer != null)
        {
            panoramaViewer.ApplyToSkybox(panoHi);
            if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke();
        }
        else
        {
            ApplyToSkybox(panoHi);
        }

        int refineAssembleW = Mathf.Max(1, panoHi.width / Mathf.Max(1, tilesX));
        int refineAssembleH = Mathf.Max(1, panoHi.height / Mathf.Max(1, tilesY));
        yield return StartCoroutine(ProgressivelyRefineTiles(panoHi, requestZoom, tilesX, tilesY, refineAssembleW, refineAssembleH, panoHi.width, panoHi.height));
    }

    private string BuildStreetViewTileUrl(int z, int x, int y)
    {
        // Map Tiles API Street View tile URL with session + panoId
        return $"https://tile.googleapis.com/v1/streetview/tiles/{z}/{x}/{y}?panoId={tilesPanoId}&session={tilesSessionToken}&key={googleApiKey}";
    }

    // --- NEW: per-tile grid plan based on effective pano size ---
    private struct GridPlan
    {
        public int tilesX, tilesY;
        public int[] colW;      // each column target pixel width
        public int[] rowH;      // each row target pixel height
        public float[] uScale;  // per-column content scale in X (<=1 on last col)
        public float[] vScale;  // per-row content scale in Y (<=1 on last row)
        public int panoW, panoH; // sum(colW), sum(rowH)
        public float lambdaX, lambdaY; // outer-frame scale factors (1 if disabled)
    }

    // Compute variable-size grid + optional outer frame fit
    private GridPlan PlanGrid(int effWidth, int effHeight, int tileW, int tileH, bool fitOuterFrame)
    {
        GridPlan g = new GridPlan();
        g.tilesX = Mathf.Max(1, Mathf.CeilToInt(effWidth / (float)tileW));
        g.tilesY = Mathf.Max(1, Mathf.CeilToInt(effHeight / (float)tileH));

        g.colW = new int[g.tilesX];
        g.rowH = new int[g.tilesY];
        g.uScale = new float[g.tilesX];
        g.vScale = new float[g.tilesY];

        for (int cx = 0; cx < g.tilesX - 1; cx++) { g.colW[cx] = tileW; g.uScale[cx] = 1f; }
        int wLast = effWidth - (g.tilesX - 1) * tileW;
        wLast = Mathf.Clamp(wLast, 1, tileW);
        g.colW[g.tilesX - 1] = wLast;
        g.uScale[g.tilesX - 1] = Mathf.Clamp01(wLast / (float)tileW);

        for (int ry = 0; ry < g.tilesY - 1; ry++) { g.rowH[ry] = tileH; g.vScale[ry] = 1f; }
        int hLast = effHeight - (g.tilesY - 1) * tileH;
        hLast = Mathf.Clamp(hLast, 1, tileH);
        g.rowH[g.tilesY - 1] = hLast;
        g.vScale[g.tilesY - 1] = Mathf.Clamp01(hLast / (float)tileH);

        g.panoW = 0; for (int i = 0; i < g.tilesX; i++) g.panoW += g.colW[i];
        g.panoH = 0; for (int j = 0; j < g.tilesY; j++) g.panoH += g.rowH[j];

        g.lambdaX = 1f; g.lambdaY = 1f;
        if (fitOuterFrame)
        {
            int outerW = g.tilesX * tileW;
            int outerH = g.tilesY * tileH;
            g.lambdaX = outerW / (float)g.panoW;
            g.lambdaY = outerH / (float)g.panoH;

            int accumW = 0;
            for (int i = 0; i < g.tilesX; i++) { g.colW[i] = Mathf.Max(1, Mathf.RoundToInt(g.colW[i] * g.lambdaX)); accumW += g.colW[i]; }
            int accumH = 0;
            for (int j = 0; j < g.tilesY; j++) { g.rowH[j] = Mathf.Max(1, Mathf.RoundToInt(g.rowH[j] * g.lambdaY)); accumH += g.rowH[j]; }
            int wDelta = outerW - accumW;
            int hDelta = outerH - accumH;
            if (wDelta != 0) g.colW[g.tilesX - 1] = Mathf.Max(1, g.colW[g.tilesX - 1] + wDelta);
            if (hDelta != 0) g.rowH[g.tilesY - 1] = Mathf.Max(1, g.rowH[g.tilesY - 1] + hDelta);

            g.panoW = outerW;
            g.panoH = outerH;
        }
        return g;
    }

    private static void PrefixSums(int[] a, int[] prefix)
    {
        if (a == null || prefix == null || a.Length == 0 || prefix.Length != a.Length) return;
        prefix[0] = 0;
        for (int i = 1; i < a.Length; i++) prefix[i] = prefix[i - 1] + a[i - 1];
    }

   
    private IEnumerator DownloadAndBlitTileRect(Texture2D pano, int z, int tx, int ty,
        int dstX, int dstY, int dstW, int dstH, float uContentScale, float vContentScale, Action onFail)
    {
        string url = BuildStreetViewTileUrl(z, tx, ty);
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
                
                onFail?.Invoke();
                yield break;
            }
            Texture2D tile = DownloadHandlerTexture.GetContent(req);
            if (tile == null) yield break;
            if (dstW > 0 && dstH > 0)
            {
                bool needResample = (tile.width != dstW || tile.height != dstH) || (vContentScale < 0.999f) || (uContentScale < 0.999f);
                if (needResample)
                {
                    BlitResampled(tile, pano, dstX, dstY, dstW, dstH, uContentScale, vContentScale);
                }
                else
                {
                    Color[] pixels = tile.GetPixels(0, 0, dstW, dstH);
                    pano.SetPixels(dstX, dstY, dstW, dstH, pixels);
                }
                
            }
        }
        yield return null;
    }

    private HashSet<long> refinedHiResTiles = new HashSet<long>();

    private IEnumerator ProgressivelyRefineTiles(Texture2D pano, int z,
        int tilesX, int tilesY, int assembleTileW, int assembleTileH, int panoWidth, int panoHeight)
    {
        refinedHiResTiles.Clear();
        int totalHiRes = tilesX * tilesY;
        int perCycleLimit = Mathf.Max(1, progressiveColumnsPerCycle * tilesY);
        // Compute effective dimensions at this zoom, plan variable grid, and map target rectangles to current pano size
        int downScale = Mathf.Max(0, tilesMaxZoom - z);
        int effW = tilesImageWidth > 0 ? Mathf.Max(1, tilesImageWidth >> downScale) : Mathf.Max(1, (1 << z) * tilesTileWidth);
        int effH = tilesImageHeight > 0 ? Mathf.Max(1, tilesImageHeight >> downScale) : Mathf.Max(1, (1 << Mathf.Max(0, z - 1)) * tilesTileHeight);
        GridPlan grid = PlanGrid(effW, effH, tilesTileWidth, tilesTileHeight, false);
        float sX = panoWidth / (float)Mathf.Max(1, grid.panoW);
        float sY = panoHeight / (float)Mathf.Max(1, grid.panoH);
        int[] xOff = new int[grid.tilesX];
        int[] yOff = new int[grid.tilesY];
        int[] colWArr = new int[grid.tilesX];
        int[] rowHArr = new int[grid.tilesY];
        for (int i = 0; i < grid.tilesX; i++) colWArr[i] = Mathf.Max(1, Mathf.RoundToInt(grid.colW[i] * sX));
        for (int j = 0; j < grid.tilesY; j++) rowHArr[j] = Mathf.Max(1, Mathf.RoundToInt(grid.rowH[j] * sY));
        PrefixSums(colWArr, xOff);
        PrefixSums(rowHArr, yOff);

        while (refinedHiResTiles.Count < totalHiRes)
        {
            Transform cam = Camera.main != null ? Camera.main.transform : null;
            float camYaw = cam != null ? cam.eulerAngles.y : 0f;
            float mappedYaw = (camYaw + progressiveYawOffsetDeg) % 360f;
            if (mappedYaw < 0f) mappedYaw += 360f;
            float halfFov = Mathf.Clamp(progressiveFovDegrees * 0.5f, 10f, 179f);

            // Gather visible columns in current FOV
            List<int> targetCols = new List<int>();
            for (int cx = 0; cx < tilesX; cx++)
            {
                float colAngle = (cx / (float)tilesX) * 360f;
                float delta = Mathf.DeltaAngle(mappedYaw, colAngle);
                if (Mathf.Abs(delta) <= halfFov)
                {
                    targetCols.Add(cx);
                }
            }
            // Prioritize by angular distance to center
            targetCols.Sort((a, b) =>
            {
                float aAng = Mathf.Abs(Mathf.DeltaAngle(mappedYaw, (a / (float)tilesX) * 360f));
                float bAng = Mathf.Abs(Mathf.DeltaAngle(mappedYaw, (b / (float)tilesX) * 360f));
                return aAng.CompareTo(bAng);
            });

            int downloadedThisCycle = 0;
            for (int i = 0; i < targetCols.Count && downloadedThisCycle < perCycleLimit; i++)
            {
                int tx = targetCols[i];
                for (int ty = 0; ty < tilesY && downloadedThisCycle < perCycleLimit; ty++)
                {
                    long key = ((long)tx << 16) | (long)ty;
                    if (refinedHiResTiles.Contains(key)) continue;
                    int dW = colWArr[tx];
                    int dH = rowHArr[ty];
                    int dX = xOff[tx];
                    int dY = panoHeight - (yOff[ty] + dH);
                    float uScaleHi = grid.uScale[tx];
                    float vScaleHi = grid.vScale[ty];
                    yield return StartCoroutine(DownloadAndBlitTileRect(pano, z, tx, ty, dX, dY, dW, dH, uScaleHi, vScaleHi, null));
                    refinedHiResTiles.Add(key);
                    downloadedThisCycle++;
                    if (downloadedThisCycle % Mathf.Max(1, progressiveApplyEveryTiles) == 0)
                    {
                        pano.Apply(false);
                    }
                }
            }
            if (downloadedThisCycle == 0)
            {
                // Nothing to download this frame; wait a bit or FOV too narrow
                yield return new WaitForSeconds(0.1f);
            }
            else
            {
                // Stabilize meridian seam
                FixLongitudeSeam(pano);
                pano.Apply(false);
                yield return null;
            }
        }
        
        yield break;
    }

    private IEnumerator FallbackStaticAPICubemap()
    {
        // Use Static API path to avoid Tiles distortion/missing tiles (common for UGC indoor scenes)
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
           
            dstW = srcW;
            dstH = Mathf.Max(1, dstW / 2);
        }
        else
        {
          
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

    
    private static void FixInternalTileSeams(Texture2D pano, int tileW, int tileH, int tilesX, int tilesY, int blendWidth)
    {
        if (pano == null || tileW <= 0 || tileH <= 0 || tilesX <= 0 || tilesY <= 0) return;
        if (blendWidth < 1) blendWidth = 1;

        int width = pano.width;
        int height = pano.height;

        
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

    
    private static void BlitResampled(Texture2D src, Texture2D dst, int dstX, int dstY, int dstW, int dstH, float uContentScale = 1f, float vContentScale = 1f)
    {
        if (src == null || dst == null || dstW <= 0 || dstH <= 0) return;
        int srcW = src.width;
        int srcH = src.height;
        if (srcW <= 0 || srcH <= 0) return;
        // Ensure bilinear on source
        var old = src.filterMode;
        src.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < dstH; y++)
        {
            float v = dstH > 1 ? (y / (float)(dstH - 1)) : 0f;
           
            float vSample = Mathf.Clamp01((1f - vContentScale) + vContentScale * v);
            for (int x = 0; x < dstW; x++)
            {
                float u = dstW > 1 ? (x / (float)(dstW - 1)) : 0f;
             
                float uSample = Mathf.Clamp01(uContentScale * u);
                Color c = src.GetPixelBilinear(uSample, vSample);
                dst.SetPixel(dstX + x, dstY + y, c);
            }
        }
        src.filterMode = old;
    }

    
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
          
            var resp = req.downloadHandler.text;
            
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

        // Only fetch Tiles metadata when using Tiles API.
        // Otherwise calling without a session will cause 400 ("session is a required URL parameter").
        if (useTilesAPI)
        {
            if (string.IsNullOrEmpty(tilesSessionToken))
            {
                yield return StartCoroutine(CreateTilesSession());
            }
            if (!string.IsNullOrEmpty(tilesSessionToken))
            {
                yield return StartCoroutine(FetchStreetViewTilesMetadata());
            }
        }
    }

    
    public void LoadNextCity()
    {
        EnsureDefaultCityPresets();
        if (cityPresets == null || cityPresets.Count == 0)
        {
            Debug.LogWarning("[GoogleStreetViewReal360] cityPresets is empty; loading current location instead.");
            StartCoroutine(LoadPanoramaCoroutine());
            return;
        }
      
        StopAllCoroutines();
        isLoading = false;
        currentCityIndex = (currentCityIndex + 1) % cityPresets.Count;
        var city = cityPresets[currentCityIndex];
        currentAmbienceClip = city != null ? city.ambienceClip : null; // Capture ambience for WorldTour
        latitude = city.latitude;
        longitude = city.longitude;
        address = string.Empty;
        tilesPanoId = string.Empty;
        StartCoroutine(LoadPanoramaCoroutine());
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
            // Fallback: sample globally but avoid polar regions
            return new Vector2(UnityEngine.Random.Range(-60f, 75f), UnityEngine.Random.Range(-180f, 180f));
        }
        // Randomly pick a rectangle, then sample uniformly within it
        int idx = UnityEngine.Random.Range(0, coverageWhitelist.Count);
        var rect = coverageWhitelist[idx];
        float lat = UnityEngine.Random.Range(rect.minLat, rect.maxLat);
        float lng = UnityEngine.Random.Range(rect.minLng, rect.maxLng);
        return new Vector2(lat, lng);
    }

    private IEnumerator FetchStreetViewTilesMetadata()
    {
        if (string.IsNullOrEmpty(tilesSessionToken))
        {
            Debug.LogError("[GoogleStreetViewReal360] FetchStreetViewTilesMetadata called without session. Aborting to avoid 400.");
            yield break;
        }
        string url = $"https://tile.googleapis.com/v1/streetview/metadata?panoId={tilesPanoId}&session={tilesSessionToken}&key={googleApiKey}";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 15;
            req.SetRequestHeader("X-Goog-Api-Key", googleApiKey);
            // Request fields including top-level heading for pano, and neighbor link headings
            req.SetRequestHeader(
        "X-Goog-FieldMask",
        "panoId,lat,lng,imageWidth,imageHeight,tileWidth,tileHeight,heading,tilt,roll,imageryType,date,copyright,links,links.panoId,links.heading,addressComponents"
    );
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
            Debug.Log($"[TilesMeta][RAW] {resp}");
            tilesImageWidth = ExtractJsonIntField(resp, "imageWidth", tilesImageWidth);
            tilesImageHeight = ExtractJsonIntField(resp, "imageHeight", tilesImageHeight);
            tilesTileWidth = ExtractJsonIntField(resp, "tileWidth", tilesTileWidth);
            tilesTileHeight = ExtractJsonIntField(resp, "tileHeight", tilesTileHeight);
            Debug.Log($"[TilesMeta] panoId={tilesPanoId} imageWidth={tilesImageWidth} imageHeight={tilesImageHeight} tileWidth={tilesTileWidth} tileHeight={tilesTileHeight}");
            // Try to extract the panorama's initial heading from Tiles metadata
            float tilesHeading;
            if (TryExtractHeadingFromTilesMetadata(resp, out tilesHeading))
            {
                currentPanoHeadingDeg = tilesHeading;
                Debug.Log($"[StreetView] Pano heading: {currentPanoHeadingDeg:F1}° (Tiles metadata)");
            }
            else
            {
                Debug.Log("[StreetView] Tiles metadata did not return panorama heading");
            }
            // Parse neighbor links to public list
            ParseNeighborLinks(resp);
            if (OnNeighborsUpdated != null) OnNeighborsUpdated.Invoke();
            if (preloadNeighbors)
            {
                // Begin background neighbor preload (does not block main load)
                StartCoroutine(PreloadNeighborPanoramas());
            }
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

    private void ParseNeighborLinks(string json, bool clearFirst = true)
    {
        if (clearFirst) neighborLinks.Clear();
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            // Parse only the links array to avoid treating the top-level panoId as a neighbor
            int linksIdx = json.IndexOf("\"links\"", StringComparison.OrdinalIgnoreCase);
            if (linksIdx < 0) return;
            int arrayStart = json.IndexOf('[', linksIdx);
            if (arrayStart < 0) return;
            int depth = 0;
            int end = -1;
            for (int i = arrayStart; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '[') depth++;
                else if (c == ']')
                {
                    depth--;
                    if (depth == 0) { end = i; break; }
                }
            }
            if (end < 0) return;
            string linksJson = json.Substring(arrayStart, end - arrayStart + 1);

            
            var panoIdMatches = Regex.Matches(linksJson, "\\\"pano(Id|_id)\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"");
            var headingMatches = Regex.Matches(linksJson, "\\\"heading\\\"\\s*:\\s*([0-9\\.\\-]+)");
            int count = Math.Min(panoIdMatches.Count, headingMatches.Count);
            for (int i = 0; i < count; i++)
            {
                string pid = panoIdMatches[i].Groups[2].Value;
                if (string.IsNullOrEmpty(pid)) continue;
                if (!string.IsNullOrEmpty(tilesPanoId) && string.Equals(pid, tilesPanoId, StringComparison.Ordinal)) continue;
                float h = 0f; float.TryParse(headingMatches[i].Groups[1].Value, out h);
                bool exists = false;
                for (int k = 0; k < neighborLinks.Count; k++)
                {
                    if (string.Equals(neighborLinks[k].panoId, pid, StringComparison.Ordinal)) { exists = true; break; }
                }
                if (!exists)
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
            // Fallback heading from Static metadata if Tiles did not provide
            if (float.IsNaN(currentPanoHeadingDeg))
            {
                var yawMatch = Regex.Match(resp, "\\\"pano_yaw_deg\\\"\\s*:\\s*([0-9\\.\\-]+)");
                if (yawMatch.Success)
                {
                    float raw;
                    if (float.TryParse(yawMatch.Groups[1].Value, out raw))
                    {
                        float deg = raw % 360f;
                        if (deg < 0f) deg += 360f;
                        currentPanoHeadingDeg = deg;
                        Debug.Log($"[StreetView] Pano heading: {currentPanoHeadingDeg:F1}° (Static metadata)");
                    }
                }
                else
                {
                    Debug.Log("[StreetView] Static metadata did not return panorama heading");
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
            // 1) Try strong-typed parsing (JsonUtility supports this schema)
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
                        // locality or fallbacks (postal_town/administrative_area_level_2/sublocality/ward are used as city fallback)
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
        // Stop all ongoing loading coroutines of this component to avoid old flows overwriting
        StopAllCoroutines();
        isLoading = false;
        StartCoroutine(LoadByPanoId(nextPano));
    }

    private IEnumerator LoadByPanoId(string panoId)
    {
        if (string.IsNullOrEmpty(panoId)) yield break;
        // Cancel any background progressive refinement if running
        refinedHiResTiles.Clear();
        // Use current session; if none, create one
        if (string.IsNullOrEmpty(tilesSessionToken))
        {
            yield return StartCoroutine(CreateTilesSession());
            if (string.IsNullOrEmpty(tilesSessionToken)) yield break;
        }
        tilesPanoId = panoId;
        // Fetch metadata first to update neighbors and heading, avoiding early return on cache which would skip neighbor update
        yield return StartCoroutine(FetchStreetViewTilesMetadata());
        // If we have a cached preview, apply immediately while high-res loads
        if (useTilesAPI)
        {
            // Hi-res cache first
            if (cacheHiRes && tilesHiResCache.TryGetValue(panoId, out var hiTex) && hiTex != null)
            {
                if (panoramaViewer != null) { panoramaViewer.ApplyToSkybox(hiTex); if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke(); } else ApplyToSkybox(hiTex);
                yield break; // Already have hi-res; neighbors updated; no further download needed
            }
            if (tilesPanoCache.TryGetValue(panoId, out var cachedPano) && cachedPano != null)
            {
                if (panoramaViewer != null) { panoramaViewer.ApplyToSkybox(cachedPano); if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke(); } else ApplyToSkybox(cachedPano);
            }
        }
        else if (useCubemap)
        {
            if (cacheHiRes && cubemapHiResCache.TryGetValue(panoId, out var hiCube) && hiCube != null)
            {
                ApplyCubemapToSkybox(hiCube);
                yield break;
            }
            if (cubemapPanoCache.TryGetValue(panoId, out var cachedCube) && cachedCube != null)
            {
                ApplyCubemapToSkybox(cachedCube);
            }
        }
        useTilesAPI = true;
        // When a panoId is specified, avoid re-resolving current location which would overwrite it
        // DownloadAndBuildTilesPanorama only resolves when tilesPanoId is empty now
        yield return StartCoroutine(DownloadAndBuildTilesPanorama());
    }

    private IEnumerator PreloadNeighborPanoramas()
    {
        if (neighborLinks == null || neighborLinks.Count == 0) yield break;
        // Make a local copy to avoid races
        var neighbors = new List<NeighborLink>(neighborLinks);
        // Sort by closeness to camera forward yaw if available
        float camYaw = 0f;
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        if (cam != null) camYaw = cam.eulerAngles.y;
        neighbors.Sort((a, b) =>
        {
            float da = Mathf.Abs(Mathf.DeltaAngle(camYaw, a.heading));
            float db = Mathf.Abs(Mathf.DeltaAngle(camYaw, b.heading));
            return da.CompareTo(db);
        });
        int count = Mathf.Min(neighborPreloadCount, neighbors.Count);
        for (int i = 0; i < count; i++)
        {
            string np = !string.IsNullOrEmpty(neighbors[i].panoId) ? neighbors[i].panoId : string.Empty;
            if (string.IsNullOrEmpty(np)) continue;
            if (useTilesAPI)
            {
                if (!tilesPanoCache.ContainsKey(np))
                {
                    int z = 0; // Preload uses fixed z=0 as the base
                    yield return StartCoroutine(PreloadTilesPano(np, z));
                }
            }
            else if (useCubemap)
            {
                if (!cubemapPanoCache.ContainsKey(np))
                {
                    yield return StartCoroutine(PreloadCubemapPano(np));
                }
            }
            yield return null;
        }
    }

    private IEnumerator PreloadTilesPano(string panoId, int z)
    {
        if (string.IsNullOrEmpty(panoId)) yield break;
        if (string.IsNullOrEmpty(tilesSessionToken))
        {
            yield return StartCoroutine(CreateTilesSession());
            if (string.IsNullOrEmpty(tilesSessionToken)) yield break;
        }
        // Clamp
        z = Mathf.Clamp(z, 0, tilesMaxZoom);
        // Fetch neighbor metadata to obtain imageWidth/Height and tile size for this pano
        int nImageW = 0, nImageH = 0, nTileW = tilesTileWidth, nTileH = tilesTileHeight;
        string metaUrl = $"https://tile.googleapis.com/v1/streetview/metadata?panoId={UnityWebRequest.EscapeURL(panoId)}&session={tilesSessionToken}&key={googleApiKey}";
        using (UnityWebRequest metaReq = UnityWebRequest.Get(metaUrl))
        {
            metaReq.timeout = 10;
            metaReq.SetRequestHeader("X-Goog-Api-Key", googleApiKey);
            metaReq.SetRequestHeader(
                "X-Goog-FieldMask",
                "panoId,lat,lng,imageWidth,imageHeight,tileWidth,tileHeight,heading,tilt,roll,imageryType,date,copyright,links,links.panoId,links.heading,addressComponents"
            );
            yield return metaReq.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
            if (metaReq.result == UnityWebRequest.Result.Success)
#else
            if (!metaReq.isNetworkError && !metaReq.isHttpError)
#endif
            {
                string resp = metaReq.downloadHandler.text;
                nImageW = ExtractJsonIntField(resp, "imageWidth", 0);
                nImageH = ExtractJsonIntField(resp, "imageHeight", 0);
                nTileW = ExtractJsonIntField(resp, "tileWidth", nTileW);
                nTileH = ExtractJsonIntField(resp, "tileHeight", nTileH);
            }
        }
        int tileW = nTileW;
        int tileH = nTileH;
        if (tileW <= 0 || tileH <= 0) yield break;
        int tilesX = Mathf.Max(1, 1 << z);
        int tilesY = Mathf.Max(1, 1 << Mathf.Max(0, z - 1));
        // Effective pano size at this zoom (consistent with the main path)
        int downScale = Mathf.Max(0, tilesMaxZoom - z);
        int effWidth = nImageW > 0 ? Mathf.Max(1, nImageW >> downScale) : Mathf.Max(1, (1 << z) * tileW);
        int effHeight = nImageH > 0 ? Mathf.Max(1, nImageH >> downScale) : Mathf.Max(1, (1 << Mathf.Max(0, z - 1)) * tileH);
        // Plan variable-size grid
        GridPlan grid = PlanGrid(effWidth, effHeight, tileW, tileH, false);
        // Use equally divided pano size as the target canvas (compatible with main path)
        int assembleW = Mathf.Max(1, Mathf.CeilToInt(effWidth / (float)tilesX));
        int assembleH = Mathf.Max(1, Mathf.CeilToInt(effHeight / (float)tilesY));
        int panoWidth = assembleW * tilesX;
        int panoHeight = assembleH * tilesY;
        Texture2D pano = new Texture2D(panoWidth, panoHeight, TextureFormat.RGBA32, false);
#if UNITY_2021_2_OR_NEWER
        pano.wrapModeU = TextureWrapMode.Repeat;
        pano.wrapModeV = TextureWrapMode.Clamp;
#else
        pano.wrapMode = TextureWrapMode.Repeat;
#endif
        pano.filterMode = FilterMode.Bilinear;
        var clear = new Color[panoWidth * panoHeight];
        for (int i = 0; i < clear.Length; i++) clear[i] = Color.black;
        pano.SetPixels(0, 0, panoWidth, panoHeight, clear);

        // Map PlanGrid target rectangles to current canvas size
        float sX = panoWidth / (float)Mathf.Max(1, grid.panoW);
        float sY = panoHeight / (float)Mathf.Max(1, grid.panoH);
        int[] colWArr = new int[grid.tilesX];
        int[] rowHArr = new int[grid.tilesY];
        for (int i = 0; i < grid.tilesX; i++) colWArr[i] = Mathf.Max(1, Mathf.RoundToInt(grid.colW[i] * sX));
        for (int j = 0; j < grid.tilesY; j++) rowHArr[j] = Mathf.Max(1, Mathf.RoundToInt(grid.rowH[j] * sY));
        int[] xOff = new int[grid.tilesX];
        int[] yOff = new int[grid.tilesY];
        PrefixSums(colWArr, xOff);
        PrefixSums(rowHArr, yOff);

        for (int ty = 0; ty < grid.tilesY; ty++)
        {
            for (int tx = 0; tx < grid.tilesX; tx++)
            {
                string url = BuildStreetViewTileUrlForPano(z, tx, ty, panoId);
                using (UnityWebRequest req = UnityWebRequestTexture.GetTexture(url))
                {
                    req.timeout = 15;
                    yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
                    if (req.result != UnityWebRequest.Result.Success)
#else
                    if (req.isNetworkError || req.isHttpError)
#endif
                    {
                        continue;
                    }
                    Texture2D tile = DownloadHandlerTexture.GetContent(req);
                    if (tile == null) continue;
                    int dstW = colWArr[tx];
                    int dstH = rowHArr[ty];
                    int dstX = xOff[tx];
                    int dstY = panoHeight - (yOff[ty] + dstH);
                    float uS = grid.uScale[tx];
                    float vS = grid.vScale[ty];

                    bool needResample = (tile.width != dstW || tile.height != dstH) || (uS < 0.999f) || (vS < 0.999f);
                    if (needResample)
                    {
                        BlitResampled(tile, pano, dstX, dstY, dstW, dstH, uS, vS);
                    }
                    else
                    {
                        Color[] pixels = tile.GetPixels(0, 0, dstW, dstH);
                        pano.SetPixels(dstX, dstY, dstW, dstH, pixels);
                    }
                }
                yield return null;
            }
        }
        pano.Apply(false);
        // Light seam fix and stabilize meridian
        FixInternalTileSeams(pano, assembleW, assembleH, tilesX, tilesY, 1);
        FixLongitudeSeam(pano);
        pano.Apply(false);
        // Store in cache
        AddToTilesCache(panoId, pano);
        yield break;
    }

    private IEnumerator PreloadCubemapPano(string panoId)
    {
        if (string.IsNullOrEmpty(panoId)) yield break;
        // Download six faces (smaller bandwidth: scale=1 size=512)
        int[] headings = { 0, 90, 180, 270, 0, 0 };
        int[] pitches = { 0, 0, 0, 0, 90, -90 };
        Texture2D[] faces = new Texture2D[6];
        for (int i = 0; i < 6; i++)
        {
            string url = BuildCubemapFaceUrlForPano(panoId, headings[i], pitches[i], true);
            using (UnityWebRequest req = UnityWebRequestTexture.GetTexture(url))
            {
                req.timeout = 15;
                yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
                if (req.result != UnityWebRequest.Result.Success)
#else
                if (req.isNetworkError || req.isHttpError)
#endif
                {
                    continue;
                }
                faces[i] = DownloadHandlerTexture.GetContent(req);
            }
            yield return null;
        }
        // Determine face size
        int faceSize = 0;
        for (int i = 0; i < 6; i++) if (faces[i] != null) { faceSize = faces[i].width; break; }
        if (faceSize <= 0)
        {
            yield break;
        }
        Cubemap cube = new Cubemap(faceSize, TextureFormat.RGB24, true);
        cube.wrapMode = TextureWrapMode.Clamp;
        cube.filterMode = FilterMode.Trilinear;
        CubemapFace[] unityFaces = {
            CubemapFace.PositiveZ,
            CubemapFace.PositiveX,
            CubemapFace.NegativeZ,
            CubemapFace.NegativeX,
            CubemapFace.PositiveY,
            CubemapFace.NegativeY
        };
        for (int i = 0; i < 6; i++)
        {
            Color[] pix;
            if (faces[i] != null)
            {
                pix = faces[i].GetPixels();
                FlipPixelsVertical(pix, faceSize);
            }
            else
            {
                pix = new Color[faceSize * faceSize];
                for (int p = 0; p < pix.Length; p++) pix[p] = Color.black;
            }
            cube.SetPixels(pix, unityFaces[i]);
        }
        cube.SmoothEdges(2);
        cube.Apply(true);
        AddToCubemapCache(panoId, cube);
        // Cleanup temp faces
        for (int i = 0; i < 6; i++) if (faces[i] != null) Destroy(faces[i]);
        yield break;
    }

    private string BuildStreetViewTileUrlForPano(int z, int x, int y, string panoId)
    {
        return $"https://tile.googleapis.com/v1/streetview/tiles/{z}/{x}/{y}?panoId={UnityWebRequest.EscapeURL(panoId)}&session={tilesSessionToken}&key={googleApiKey}";
    }

    private string BuildCubemapFaceUrlForPano(string panoId, int heading, int pitch, bool lowRes)
    {
        int fov = 90;
        string sizeScale = lowRes ? "size=512x512&scale=1" : "size=640x640&scale=2";
        return $"https://maps.googleapis.com/maps/api/streetview?{sizeScale}&pano={UnityWebRequest.EscapeURL(panoId)}&heading={heading}&pitch={pitch}&fov={fov}&return_error_code=true&key={googleApiKey}";
    }

    private void AddToTilesCache(string panoId, Texture2D tex)
    {
        if (string.IsNullOrEmpty(panoId) || tex == null) return;
        if (tilesPanoCache.ContainsKey(panoId))
        {
            // Replace existing
            var old = tilesPanoCache[panoId];
            if (old != null && old != tex) Destroy(old);
            tilesPanoCache[panoId] = tex;
            return;
        }
        tilesPanoCache[panoId] = tex;
        tilesCacheOrder.Enqueue(panoId);
        while (tilesPanoCache.Count > Mathf.Max(1, preloadCacheCapacity))
        {
            string evict = tilesCacheOrder.Dequeue();
            if (tilesPanoCache.TryGetValue(evict, out var t)) { if (t != null) Destroy(t); }
            tilesPanoCache.Remove(evict);
        }
    }

    private void AddToCubemapCache(string panoId, Cubemap cube)
    {
        if (string.IsNullOrEmpty(panoId) || cube == null) return;
        if (cubemapPanoCache.ContainsKey(panoId))
        {
            var old = cubemapPanoCache[panoId];
            if (old != null && old != cube) Destroy(old);
            cubemapPanoCache[panoId] = cube;
            return;
        }
        cubemapPanoCache[panoId] = cube;
        cubemapCacheOrder.Enqueue(panoId);
        while (cubemapPanoCache.Count > Mathf.Max(1, preloadCacheCapacity))
        {
            string evict = cubemapCacheOrder.Dequeue();
            if (cubemapPanoCache.TryGetValue(evict, out var c)) { if (c != null) Destroy(c); }
            cubemapPanoCache.Remove(evict);
        }
    }

    private void AddToHiResTilesCache(string panoId, Texture2D tex)
    {
        if (!cacheHiRes || string.IsNullOrEmpty(panoId) || tex == null) return;
        if (tilesHiResCache.ContainsKey(panoId))
        {
            tilesHiResCache[panoId] = tex;
            return;
        }
        tilesHiResCache[panoId] = tex;
        tilesHiResOrder.Enqueue(panoId);
        while (tilesHiResCache.Count > Mathf.Max(1, hiResCacheCapacity))
        {
            string evict = tilesHiResOrder.Dequeue();
            if (tilesHiResCache.TryGetValue(evict, out var t)) { /* keep texture; it may be in use by material */ }
            tilesHiResCache.Remove(evict);
        }
    }

    private void AddToHiResCubemapCache(string panoId, Cubemap cube)
    {
        if (!cacheHiRes || string.IsNullOrEmpty(panoId) || cube == null) return;
        if (cubemapHiResCache.ContainsKey(panoId))
        {
            cubemapHiResCache[panoId] = cube;
            return;
        }
        cubemapHiResCache[panoId] = cube;
        cubemapHiResOrder.Enqueue(panoId);
        while (cubemapHiResCache.Count > Mathf.Max(1, hiResCubemapCapacity))
        {
            string evict = cubemapHiResOrder.Dequeue();
            if (cubemapHiResCache.TryGetValue(evict, out var c)) { /* keep */ }
            cubemapHiResCache.Remove(evict);
        }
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

    private static int ExtractJsonIntField(string json, string field, int defaultValue)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(field)) return defaultValue;
        try
        {
            var m = Regex.Match(json, $"\\\"{field}\\\"\\s*:\\s*([0-9]+)");
            if (m.Success)
            {
                if (int.TryParse(m.Groups[1].Value, out int v)) return v;
            }
        }
        catch {}
        return defaultValue;
    }

    private static float ExtractJsonFloatField(string json, string field, float defaultValue)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(field)) return defaultValue;
        try
        {
            var m = Regex.Match(json, $"\\\"{field}\\\"\\s*:\\s*([-0-9]+\\.?[0-9]*(?:[eE][+-]?[0-9]+)?)");
            if (m.Success)
            {
                if (float.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) return v;
            }
        }
        catch {}
        return defaultValue;
    }

    // Preferred: extract initial pano heading from Tiles metadata via JSON model (top-level field only)
    private bool TryExtractHeadingFromTilesMetadata(string json, out float headingDeg)
    {
        headingDeg = 0f;
        if (string.IsNullOrEmpty(json)) return false;
        try
        {
            TilesMetaRoot root = null;
            try { root = JsonUtility.FromJson<TilesMetaRoot>(json); } catch {}
            if (root != null && !float.IsNaN(root.heading))
            {
                float deg = root.heading % 360f;
                if (deg < 0f) deg += 360f;
                headingDeg = deg;
                return true;
            }
        }
        catch {}
        return false;
    }

    [Serializable]
    private class TilesMetaRoot { public float heading; public CameraData camera; }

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
        if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke();
        if (cacheHiRes && !string.IsNullOrEmpty(tilesPanoId))
        {
            AddToHiResCubemapCache(tilesPanoId, cubemap);
        }
        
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
        if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke();
        
        
        
        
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
        if (OnPanoramaApplied != null) OnPanoramaApplied.Invoke();
        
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
