using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
        gameData = GameManager.instance.gameData;
        GameManager.currentButton = AnswerButton;
      
        if (OptionPanel != null) OptionPanel.SetActive(false);

       
        if (streetView == null)
        {
            streetView = FindObjectOfType<GoogleStreetViewReal360>();
        }

      
        AutoWireOptionButtons();

        
        EnsureDefaultLocalCities();

        FadeScreenManager.DeferFadeOnStart = true;

   
        var fade = SceneTransationManager.Instance != null ? SceneTransationManager.Instance.fadeScreen : null;
        if (fade == null)
        {
            fade = FindObjectOfType<FadeScreenManager>();
        }
        if (fade != null && fade.fadeScreenCanvasGroup != null)
        {
            fade.StopAllCoroutines();
            fade.fadeScreenCanvasGroup.alpha = 1f;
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
        Debug.Log("[WorldTour] Starting InitialPanoramaBlockingFade");
        StartCoroutine(InitialPanoramaBlockingFade());
    }

    private void OnDestroy()
    {
        // Restore original volume when leaving WorldTour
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
        DynamicInputManager.currentGameInputMode = DynamicInputManager.GameInputMode.None;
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

        // Switch ambience before fading in
        if (streetView.currentAmbienceClip != null)
        {
            float dur = SceneTransationManager.Instance != null && SceneTransationManager.Instance.fadeScreen != null
                ? SceneTransationManager.Instance.fadeScreen.fadeDuration
                : 2f;
            GameManager.instance.SwitchBackgroundMusic(streetView.currentAmbienceClip, dur);
        }

        Debug.Log("[WorldTour] FadeIn after next city apply");
        SceneTransationManager.Instance.fadeScreen.FadeIn();
    }

    private IEnumerator InitialPanoramaBlockingFade()
    {
        FadeScreenManager fade = null;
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

        if (streetView == null || !string.IsNullOrEmpty(streetView.CurrentPanoId))
        {
            Debug.Log($"[WorldTour] CurrentPanoId preset: {streetView?.CurrentPanoId}");
            fade.FadeIn();
            yield break;
        }

        bool applied = false;
        System.Action handler = () => { applied = true; };
        streetView.OnPanoramaApplied += handler;
        Debug.Log("[WorldTour] Subscribed OnPanoramaApplied");

        Debug.Log("[WorldTour] Trigger LoadStreetViewPanorama");
        streetView.LoadStreetViewPanorama();

        float timeout = 15f;
        float t = 0f;
        while (!applied && t < timeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        Debug.Log($"[WorldTour] Wait done. applied={applied} t={t}");
        streetView.OnPanoramaApplied -= handler;

        // Switch ambience before fading in
        if (streetView.currentAmbienceClip != null)
        {
            float dur = SceneTransationManager.Instance != null && SceneTransationManager.Instance.fadeScreen != null
                ? SceneTransationManager.Instance.fadeScreen.fadeDuration
                : 2f;
            GameManager.instance.SwitchBackgroundMusic(streetView.currentAmbienceClip, dur);
        }

        Debug.Log("[WorldTour] FadeIn after initial apply");
        fade.FadeIn();
    }
}
