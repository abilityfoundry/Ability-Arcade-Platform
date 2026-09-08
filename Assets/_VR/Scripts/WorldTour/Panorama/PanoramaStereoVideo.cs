using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Plays stereoscopic 360/180 equirectangular video into a Skybox/Panoramic material.
/// - Supports Over-Under (Top/Bottom) and Side-by-Side stereoscopic layouts.
/// - Uses a RenderTexture as the video target, then assigns it to material _MainTex.
/// - For audio, assign an AudioSource and set audio output mode to AudioSource.
///
/// IMPORTANT:
/// - In the material (Skybox/Panoramic), set Mapping = Latitude-Longitude, Image Type = 360 or 180 as needed.
/// - Set 3D Layout to match your video layout: None / Side-by-Side / Over-Under.
///   This script will also try to set the float "_Layout" = 0/1/2 for convenience, but editor setting is the source of truth.
/// - Ensure XR is enabled if you want true stereo in VR headsets.
/// </summary>
public class PanoramaStereoVideo : MonoBehaviour
{
    public enum StereoMode
    {
        None = 0,
        SideBySide = 1,  // Left eye in left half, right eye in right half
        OverUnder = 2    // Left eye in top half, right eye in bottom half
    }

    [Header("Skybox (Shader: Skybox/Panoramic)")]
    [Tooltip("Assign a material that uses 'Skybox/Panoramic' shader.")]
    public Material skyboxPanoramic;

    [Header("Video Source")]
    public bool useUrl = false;
    [Tooltip("Used when 'useUrl' is false.")]
    public VideoClip videoClip;
    [Tooltip("Used when 'useUrl' is true. Supports http/https/file:// URLs.")]
    public string videoUrl = string.Empty;

    [Header("Playback")]
    public bool playOnStart = true;
    public bool loop = true;
    public float playbackSpeed = 1.0f;

    [Header("Stereoscopic Layout (match your media)")]
    public StereoMode stereoLayout = StereoMode.OverUnder;

    [Header("Render Texture (auto-created if null)")]
    public RenderTexture targetTexture;
    [Tooltip("Auto RT width (ignored if 'targetTexture' is assigned)")]
    public int autoRtWidth = 4096;
    [Tooltip("Auto RT height (ignored if 'targetTexture' is assigned)")]
    public int autoRtHeight = 2048;
    [Tooltip("Graphics format for auto RT")]
    public RenderTextureFormat autoRtFormat = RenderTextureFormat.ARGB32;
    public bool autoRtUseMipMaps = false;

    [Header("Audio (optional)")]
    public AudioSource audioSource;

    private VideoPlayer _videoPlayer;
    private bool _preparedOnce;

    private void Awake()
    {
        EnsureVideoPlayer();
        EnsureRenderTexture();
        BindOutputs();
    }

    private void Start()
    {
        ApplyMaterialSettings();
        if (playOnStart)
        {
            Play();
        }
    }

    /// <summary>
    /// Creates/gets a VideoPlayer on this GameObject and wires up events.
    /// </summary>
    private void EnsureVideoPlayer()
    {
        if (_videoPlayer == null)
        {
            _videoPlayer = gameObject.GetComponent<VideoPlayer>();
            if (_videoPlayer == null) _videoPlayer = gameObject.AddComponent<VideoPlayer>();

            _videoPlayer.playOnAwake = false;
            _videoPlayer.isLooping = loop;
            _videoPlayer.playbackSpeed = Mathf.Max(0.1f, playbackSpeed);
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.audioOutputMode = audioSource != null ? VideoAudioOutputMode.AudioSource : VideoAudioOutputMode.None;
            if (audioSource != null)
            {
                // EnableAudioTrack returns void in most Unity versions; just call it.
                _videoPlayer.EnableAudioTrack(0, true);
                _videoPlayer.SetTargetAudioSource(0, audioSource);
            }

            _videoPlayer.prepareCompleted += OnPrepared;
            _videoPlayer.errorReceived += (vp, msg) => Debug.LogError("VideoPlayer error: " + msg);
        }

        // Source
        if (useUrl)
        {
            _videoPlayer.source = VideoSource.Url;
            _videoPlayer.url = videoUrl;
        }
        else
        {
            _videoPlayer.source = VideoSource.VideoClip;
            _videoPlayer.clip = videoClip;
        }
    }

    private void EnsureRenderTexture()
    {
        if (targetTexture == null)
        {
            targetTexture = new RenderTexture(autoRtWidth, autoRtHeight, 0, autoRtFormat)
            {
                useMipMap = autoRtUseMipMaps,
                autoGenerateMips = autoRtUseMipMaps,
                name = "PanoramaStereoVideo_RT"
            };
        }
    }

    private void BindOutputs()
    {
        if (_videoPlayer != null)
        {
            _videoPlayer.targetTexture = targetTexture;
        }
        if (skyboxPanoramic != null && targetTexture != null)
        {
            skyboxPanoramic.SetTexture("_MainTex", targetTexture);
        }
    }

    private void ApplyMaterialSettings()
    {
        if (skyboxPanoramic == null) return;

        // Try set layout: 0 = None, 1 = SideBySide, 2 = OverUnder
        skyboxPanoramic.SetFloat("_Layout", (float)stereoLayout);

        // Apply skybox material now
        if (RenderSettings.skybox != skyboxPanoramic)
        {
            RenderSettings.skybox = skyboxPanoramic;
        }
    }

    private void OnPrepared(VideoPlayer source)
    {
        _preparedOnce = true;
        if (playOnStart)
        {
            source.Play();
            if (audioSource != null) audioSource.Play();
        }
    }

    /// <summary>
    /// Prepare and start playback. If already prepared, will play immediately.
    /// </summary>
    public void Play()
    {
        EnsureVideoPlayer();
        EnsureRenderTexture();
        BindOutputs();
        ApplyMaterialSettings();

        _videoPlayer.isLooping = loop;
        _videoPlayer.playbackSpeed = Mathf.Max(0.1f, playbackSpeed);

        if (!_preparedOnce)
        {
            _videoPlayer.Prepare();
        }
        else
        {
            _videoPlayer.Play();
            if (audioSource != null) audioSource.Play();
        }
    }

    public void Pause()
    {
        if (_videoPlayer != null) _videoPlayer.Pause();
        if (audioSource != null) audioSource.Pause();
    }

    public void Stop()
    {
        if (_videoPlayer != null) _videoPlayer.Stop();
        if (audioSource != null) audioSource.Stop();
    }

    private void OnDestroy()
    {
        if (_videoPlayer != null)
        {
            _videoPlayer.prepareCompleted -= OnPrepared;
            _videoPlayer.targetTexture = null;
        }
        // If the RT was auto-created here, we can cleanup to avoid leaks in editor play mode
        // Only destroy if it's not an asset referenced from project
        if (targetTexture != null && string.IsNullOrEmpty(AssetDatabaseGuid(targetTexture)))
        {
            targetTexture.Release();
            Destroy(targetTexture);
        }
    }

    /// <summary>
    /// Returns empty string if the object is not a persistent asset (i.e., was created at runtime).
    /// </summary>
    private static string AssetDatabaseGuid(Object obj)
    {
#if UNITY_EDITOR
        var path = UnityEditor.AssetDatabase.GetAssetPath(obj);
        if (!string.IsNullOrEmpty(path))
        {
            return UnityEditor.AssetDatabase.AssetPathToGUID(path);
        }
#endif
        return string.Empty;
    }
}


