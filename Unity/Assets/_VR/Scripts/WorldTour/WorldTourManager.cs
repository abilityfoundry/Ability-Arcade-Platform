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
        // 禁用其 Start 自动加载，改由本管理器统一控制，避免订阅时序导致过早淡出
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
        // XR 兼容性：禁用可能导致双目畸变的后处理（基于 OnRenderImage 的效果在 MultiPass 下常出问题）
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
                    // 注意：TranslucentImageSource 需要保留以支持模糊 UI，在 XR 下保持启用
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

        // 不再仅依据 CurrentPanoId 判断，改为事件与可见性双保险，避免未贴图就淡出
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

        // 若已具备可见贴图（例如其它流程已完成），直接视为完成；否则正式触发首次加载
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
        // In XR, ScreenSpaceOverlay 只会在单通道下显示在左眼；改为 ScreenSpaceCamera 绑定到主摄像机以支持双眼
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        // 绑定 XR 主摄像机（若此时还未就绪，将在下一帧补绑）
        var mainCam = Camera.main;
        if (mainCam == null)
        {
            // 尝试查找场景中的任意 Camera 作为兜底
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
        // 若未能在本帧获取到主摄像机，下一帧再尝试一次，避免出现仅左眼可见的问题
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

// 运行时辅助：在下一帧确保将淡入淡出 Canvas 绑定到主摄像机（解决 XR 下双眼渲染）
internal class RuntimeFadeCameraBinder : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return null; // 等待一帧，确保 Camera.main 可用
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
