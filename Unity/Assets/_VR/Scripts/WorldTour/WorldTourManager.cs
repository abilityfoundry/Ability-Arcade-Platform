using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR;

public class WorldTourManager : MonoBehaviour
{
    // Start is called before the first frame update
    public static  WorldTourManager Instance;
    public GameObject OptionPanel, FinishPanel,LevelPanels;
    public GameObject AnswerButton;
    public GameObject QuitButton;
    public AudioClip BackgroundMusic;

    private GameData gameData;

    [SerializeField] private GoogleStreetViewReal360 streetView;

    [SerializeField] private BaseButton optionAButton;
    [SerializeField] private BaseButton optionBButton;

    
    [TextArea]
    public List<string> localCityPool = new List<string>();

    private int correctIndex = -1;
    private string correctAnswer = "";
    private float _originalBgmVolume = -1f; // Cache original BGM volume
    private FadeScreenManager _fadeScreenCached;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        gameData = GameManager.instance.gameData;
        GameManager.currentButton = AnswerButton;
      
        if (OptionPanel != null) OptionPanel.SetActive(false);

       
        if (streetView == null)
        {
            streetView = FindObjectOfType<GoogleStreetViewReal360>();
        }
        // Disable automatic loading in Start; this manager controls loading to avoid premature fade-out caused by subscription order
        if (streetView != null)
        {
            streetView.loadOnStart = false;
        }

      
        AutoWireOptionButtons();

        
        EnsureDefaultLocalCities();

        FadeScreenManager.DeferFadeOnStart = true;
        
        // Ensure a FadeScreenManager exists even if the scene forgot to include one
        _fadeScreenCached = EnsureFadeScreenPresent();
        if (_fadeScreenCached != null && _fadeScreenCached.fadeScreenCanvasGroup != null)
        {
            _fadeScreenCached.StopAllCoroutines();
            _fadeScreenCached.fadeScreenCanvasGroup.alpha = 1f; // start with black
        }
    }

    private void Start()
    {
        Debug.Log("[WorldTour] Start");
        // Boost BGM only for WorldTour
        if (_originalBgmVolume < 0f)
        {
            _originalBgmVolume = GameManager.instance.GetBackgroundMusicVolume();
            GameManager.instance.SetBackgroundMusicVolume(0.8f);
        }
        // XR compatibility: disable post-processing that can distort stereo rendering (OnRenderImage effects often fail in MultiPass)
        try
        {
            if (XRSettings.enabled)
            {
                var cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
                if (cam != null)
                {
                    var colorblind = cam.GetComponent<Wilberforce.Colorblind>();
                    if (colorblind != null && colorblind.enabled)
                    {
                        Debug.LogWarning("[WorldTour] Disabling Colorblind effect for XR compatibility");
                        colorblind.enabled = false;
                    }
                    // Keep TranslucentImageSource enabled in XR to support blurred UI
                }
            }
        }
        catch { /* ignore */ }
        Debug.Log("[WorldTour] Starting InitialPanoramaBlockingFade");
        StartCoroutine(InitialPanoramaBlockingFade());
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (_originalBgmVolume >= 0f && GameManager.instance != null)
        {
            GameManager.instance.SetBackgroundMusicVolume(_originalBgmVolume);
        }
    }

    private void AutoWireOptionButtons()
    {
        if (OptionPanel == null) return;
        var buttons = OptionPanel.GetComponentsInChildren<BaseButton>(true);
        if (buttons != null && buttons.Length >= 2)
        {
            if (optionAButton == null) optionAButton = buttons[0];
            if (optionBButton == null) optionBButton = buttons[1];
        }
    }

    private void EnsureDefaultLocalCities()
    {
        if (localCityPool == null) localCityPool = new List<string>();
        if (localCityPool.Count > 0) return;
        localCityPool.AddRange(new[]
        {
            "New York, USA",
            "Paris, France",
            "London, UK",
            "Barcelona, Spain",
            "Rome, Italy",
            "Berlin, Germany",
            "Sydney, Australia",
            "Singapore, Singapore",
            "Dubai, UAE",
            "Tokyo, Japan",
            "San Francisco, USA",
            "Toronto, Canada",
            "Kuala Lumpur, Malaysia",
            "Seoul, South Korea",
            "Bangkok, Thailand",
            "Madrid, Spain",
            "Lisbon, Portugal",
            "Amsterdam, Netherlands",
            "Zurich, Switzerland",
            "Vienna, Austria"
        });
    }

    public void OnAnswerClicked()
    {
        BuildAndShowOptions();
        if (optionAButton != null)
        {
            GameManager.instance?.SetCurrentButton(optionAButton.gameObject);
        }
    }

    public void OnQuitClicked()
    {
        InputProfile.currentGameInputMode = InputProfile.GameInputMode.None;
        if (SceneTransationManager.Instance != null)
        {
            SceneTransationManager.Instance.LoadSceneByName("Main Menu");
        }
    }

    private void BuildAndShowOptions()
    {
        if (OptionPanel == null || optionAButton == null || optionBButton == null)
        {
            Debug.LogError("[WorldTour] OptionPanel or option buttons are not bound correctly");
            return;
        }

        correctAnswer = ResolveCurrentCorrectAnswer();
        if (string.IsNullOrEmpty(correctAnswer))
        {
            correctAnswer = "Unknown, Unknown";
        }

        correctIndex = Random.Range(0, 2);

        string wrong = PickRandomWrongAnswerExcluding(correctAnswer);
        if (string.IsNullOrEmpty(wrong))
        {
            wrong = "Random City, Random Country";
        }

        if (correctIndex == 0)
        {
            SetButtonText(optionAButton != null ? optionAButton.gameObject : null, correctAnswer);
            SetButtonText(optionBButton != null ? optionBButton.gameObject : null, wrong);
        }
        else
        {
            SetButtonText(optionAButton != null ? optionAButton.gameObject : null, wrong);
            SetButtonText(optionBButton != null ? optionBButton.gameObject : null, correctAnswer);
        }

        OptionPanel.SetActive(true);
    }

    private string ResolveCurrentCorrectAnswer()
    {
        if (streetView != null)
        {
            string city = streetView.currentLocality;
            string country = streetView.currentCountry;
            if (!string.IsNullOrEmpty(city) && !string.IsNullOrEmpty(country))
            {
                return $"{city}, {country}";
            }
        }
        return string.Empty;
    }

    private string PickRandomWrongAnswerExcluding(string exclude)
    {
        if (localCityPool == null || localCityPool.Count == 0) return string.Empty;
        for (int i = 0; i < 20; i++)
        {
            int idx = Random.Range(0, localCityPool.Count);
            string pick = localCityPool[idx].Trim();
            if (!string.Equals(pick, exclude?.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                return pick;
            }
        }
        foreach (var s in localCityPool)
        {
            if (!string.Equals(s.Trim(), exclude?.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                return s.Trim();
            }
        }
        return string.Empty;
    }

    private void SetButtonText(GameObject btnObj, string text)
    {
        if (btnObj == null) return;
        var baseBtn = btnObj.GetComponent<BaseButton>();
        // Narration reads the tag; without this every option is read as "Answer".
        if (baseBtn != null) baseBtn.tag = text;
        if (baseBtn != null && baseBtn.txt != null)
        {
            baseBtn.txt.text = text;
            return;
        }
        var tmp = btnObj.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.text = text;
            return;
        }
        var legacy = btnObj.GetComponentInChildren<Text>(true);
        if (legacy != null)
        {
            legacy.text = text;
        }
    }

    public void HandleOptionSelected(int index)
    {
        bool isCorrect = (index == correctIndex);
        if (isCorrect)
        {
            if (streetView != null)
            {
                StartCoroutine(LoadNextCityWithBlockingFade());
            }
            OptionPanel?.SetActive(false);
            if (AnswerButton != null)
            {
                GameManager.instance?.SetCurrentButton(AnswerButton);
            }
        }
        else
        {
            Debug.Log("[WorldTour] Wrong answer chosen (score system TBD)");
        }
    }

    private IEnumerator LoadNextCityWithBlockingFade()
    {
        if (SceneTransationManager.Instance == null || SceneTransationManager.Instance.fadeScreen == null)
        {
            streetView.LoadNextCity();
            yield break;
        }

        Debug.Log("[WorldTour] FadeOut before LoadNextCity");
        SceneTransationManager.Instance.fadeScreen.FadeOut();
        yield return new WaitForSecondsRealtime(SceneTransationManager.Instance.fadeScreen.fadeDuration);

        bool applied = false;
        System.Action handler = () => { applied = true; };
        streetView.OnPanoramaApplied += handler;

        Debug.Log("[WorldTour] Trigger LoadNextCity");
        streetView.LoadNextCity();

        float timeout = 15f;
        float t = 0f;
        while (!applied && t < timeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        Debug.Log($"[WorldTour] NextCity wait done. applied={applied} t={t}");
        streetView.OnPanoramaApplied -= handler;

        // Switch ambience before fading in (fallback to default background music if city ambience missing)
        {
            var clip = streetView.currentAmbienceClip != null ? streetView.currentAmbienceClip : BackgroundMusic;
            if (clip != null)
            {
                float dur = SceneTransationManager.Instance != null && SceneTransationManager.Instance.fadeScreen != null
                    ? SceneTransationManager.Instance.fadeScreen.fadeDuration
                    : 2f;
                GameManager.instance.SwitchBackgroundMusic(clip, dur);
            }
        }

        Debug.Log("[WorldTour] FadeIn after next city apply");
        SceneTransationManager.Instance.fadeScreen.FadeIn();
    }

    private IEnumerator InitialPanoramaBlockingFade()
    {
        FadeScreenManager fade = _fadeScreenCached != null ? _fadeScreenCached : null;
        float waitFadeTimeout = 3f;
        float waitFade = 0f;
        while (fade == null && waitFade < waitFadeTimeout)
        {
            fade = SceneTransationManager.Instance != null ? SceneTransationManager.Instance.fadeScreen : null;
            if (fade == null) fade = FindObjectOfType<FadeScreenManager>();
            if (fade != null) break;
            waitFade += Time.unscaledDeltaTime;
            yield return null;
        }
        if (fade == null)
        {
            Debug.LogWarning("[WorldTour] FadeScreenManager not found. Skipping initial blocking fade.");
            yield break;
        }

        if (fade.fadeScreenCanvasGroup != null)
        {
            fade.StopAllCoroutines();
            fade.fadeScreenCanvasGroup.alpha = 1f;
            Debug.Log("[WorldTour] Ensured black screen before initial load");
        }

        // Check both events and visibility instead of only CurrentPanoId, so fading waits for the texture
        if (streetView == null)
        {
            Debug.LogWarning("[WorldTour] StreetView component missing. Fading in to avoid deadlock.");
            fade.FadeIn();
            yield break;
        }

        bool applied = false;
        System.Action handler = () => { applied = true; };
        streetView.OnPanoramaApplied += handler;
        Debug.Log("[WorldTour] Subscribed OnPanoramaApplied");

        // If a visible texture already exists, treat loading as complete; otherwise trigger the initial load
        if (IsPanoramaReady())
        {
            applied = true;
        }
        else
        {
            Debug.Log("[WorldTour] Trigger initial LoadNextCity");
            streetView.LoadNextCity();
        }

        float timeout = 15f;
        float t = 0f;
        while (!applied && t < timeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
            if (!applied && IsPanoramaReady())
            {
                applied = true;
                break;
            }
        }
        Debug.Log($"[WorldTour] Wait done. applied={applied} t={t}");
        streetView.OnPanoramaApplied -= handler;

        // Switch ambience before fading in (fallback to default background music if city ambience missing)
        {
            var clip = streetView.currentAmbienceClip != null ? streetView.currentAmbienceClip : BackgroundMusic;
            if (clip != null)
            {
                float dur = SceneTransationManager.Instance != null && SceneTransationManager.Instance.fadeScreen != null
                    ? SceneTransationManager.Instance.fadeScreen.fadeDuration
                    : 2f;
                GameManager.instance.SwitchBackgroundMusic(clip, dur);
            }
        }

        Debug.Log("[WorldTour] FadeIn after initial apply");
        fade.FadeIn();
    }
    private bool IsPanoramaReady()
    {
        if (streetView == null) return false;
        try
        {
            var mat = streetView.skyboxMaterial;
            if (mat == null) return false;
            var tex = mat.GetTexture("_MainTex");
            return tex != null;
        }
        catch
        {
            return false;
        }
    }
    private FadeScreenManager EnsureFadeScreenPresent()
    {
        // Try existing references first
        var fade = SceneTransationManager.Instance != null ? SceneTransationManager.Instance.fadeScreen : null;
        if (fade == null)
        {
            fade = FindObjectOfType<FadeScreenManager>();
        }
        if (fade != null) return fade;

        // Create a minimal full-screen fade overlay at runtime
        Debug.LogWarning("[WorldTour] No FadeScreenManager found. Creating a runtime fallback overlay.");
        var root = new GameObject("RuntimeFadeScreen");
        var canvas = root.AddComponent<Canvas>();
        // In XR single-pass rendering, ScreenSpaceOverlay appears only in the left eye; use ScreenSpaceCamera with the main camera for both eyes
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        // Bind the XR main camera; retry next frame if it is not ready
        var mainCam = Camera.main;
        if (mainCam == null)
        {
            // Fall back to any Camera in the scene
            var anyCam = GameObject.FindObjectOfType<Camera>();
            if (anyCam != null) mainCam = anyCam;
        }
        canvas.worldCamera = mainCam;
        canvas.planeDistance = 0.5f;
        root.AddComponent<UnityEngine.UI.CanvasScaler>();
        root.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        var cg = root.AddComponent<CanvasGroup>();
        cg.alpha = 1f;

        var imgGo = new GameObject("Black");
        imgGo.transform.SetParent(root.transform, false);
        var img = imgGo.AddComponent<UnityEngine.UI.Image>();
        img.color = Color.black;
        var rt = img.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        fade = root.AddComponent<FadeScreenManager>();
        fade.fadeScreenCanvasGroup = cg;
        fade.fadeOnStart = false; // we'll control fades manually
        // Retry next frame if the main camera is unavailable, to avoid left-eye-only rendering
        if (canvas.worldCamera == null)
        {
            root.AddComponent<RuntimeFadeCameraBinder>();
        }

        if (SceneTransationManager.Instance != null)
        {
            SceneTransationManager.Instance.fadeScreen = fade;
        }

        return fade;
    }
}

// Runtime helper: bind the fade Canvas to the main camera next frame for stereo XR rendering
internal class RuntimeFadeCameraBinder : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return null; // Wait one frame for Camera.main to become available
        var canvas = GetComponent<Canvas>();
        if (canvas != null && canvas.worldCamera == null)
        {
            var cam = Camera.main ?? GameObject.FindObjectOfType<Camera>();
            if (cam != null)
            {
                canvas.worldCamera = cam;
                canvas.planeDistance = 0.5f;
            }
        }
        Destroy(this);
    }
}
