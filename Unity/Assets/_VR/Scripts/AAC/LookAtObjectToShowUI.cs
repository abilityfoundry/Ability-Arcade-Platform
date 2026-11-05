using System.Collections;
using UnityEngine;
using static InputProfile;

public class LookAtObjectToShowUI : MonoBehaviour
{
    public Transform cameraTransform; 
    public static LookAtObjectToShowUI Instance;
    public GameObject settingsPanel; 
    public float maxDistance = 5f; 
    public float timeToShowPanel = 0.3f;
    private float showDuration = 0.4f;
    private float hideDuration = 0.4f;
    public CanvasGroup canvasGroup;
    [SerializeField]
    private float staringTime = 0f;
    [SerializeField]
    private bool isPanelActive = false;
    [SerializeField]
    public bool shouldShowPanel = false;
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

            canvasGroup = settingsPanel.GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        // Flat never runs the gaze Update path, so force the pause canvas closed
        // on entry (VR still fades it closed on the first look-away).
        if (XogoShell.IsFlat)
        {
            HideImmediate();
        }
    }

    /// <summary>
    /// Snap the pause canvas shut without fading. Used on Flat scene entry and
    /// when a level loads so the Finish / Levels menu cannot stick open.
    /// </summary>
    public void HideImmediate()
    {
        StopAllCoroutines();
        if (canvasGroup == null && settingsPanel != null)
        {
            canvasGroup = settingsPanel.GetComponent<CanvasGroup>();
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        if (settingsPanel != null && settingsPanel.transform.childCount > 0)
        {
            for (int i = 0; i < settingsPanel.transform.childCount; i++)
            {
                GameObject child = settingsPanel.transform.GetChild(i).gameObject;
                // Flat: leave every page off — activating Finish under a faded
                // canvas still looks like "menu open" if alpha is wrong.
                // VR: keep page 0 ready as the gaze default, hide the rest.
                if (XogoShell.IsFlat || i > 0)
                {
                    child.SetActive(false);
                }
                else
                {
                    child.SetActive(true);
                }

                UIContainer uiContainer = child.GetComponent<UIContainer>();
                if (uiContainer != null)
                {
                    uiContainer.alpha = 1f;
                }
            }
        }

        staringTime = 0;
        isPanelActive = false;
        shouldShowPanel = false;
    }

    void Update()
    {
        // Flat has no head gaze; pause entry for Flat is handled separately.
        if (XogoShell.IsFlat)
        {
            return;
        }

        shouldShowPanel = false;
        bool foundPauseUI = GazeRay.AnyHitsTag(cameraTransform, maxDistance, "PauseUI");
        
        if (foundPauseUI)
        {
            staringTime += Time.deltaTime;
            if (staringTime > timeToShowPanel)
            {
                shouldShowPanel = true; 
            }
            if (FlowerGameManager.Instance)
            {
                if (FlowerGameManager.Instance.FinishPanel.activeSelf)
                {
                    shouldShowPanel = false;
                }
            }
            else if (MusicManager.Instance)
            {
                if (MusicManager.Instance.completionPanel.activeSelf) 
                {
                    shouldShowPanel = false;
                }
            }
        }
        else 
        {
            // No PauseUI object found along the ray
            staringTime = 0;
        }
     
        if (shouldShowPanel != isPanelActive)
        {
            if (shouldShowPanel)
            {
                ShowText();
            }
            else
            {
                HideText();
            }
        }
    }

    public void ShowText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToFullAlpha(showDuration));
      
        GameObject buttonObj = FindFirstActiveButton(settingsPanel);
        if (buttonObj != null)
        {
            GameManager.BufferButton(buttonObj);
        }
        else
        {
            Debug.LogWarning("No active object with UI Button");
        }

        isPanelActive = true;

        currentGameInputMode = GameInputMode.None;
    }
    public GameObject FindFirstActiveButton(GameObject parent)
    {
     
        if (parent.activeInHierarchy && parent.GetComponent<BaseButton>() != null)
        {
            return parent;
        }

        foreach (Transform child in parent.transform)
        {
            if (child.gameObject.activeInHierarchy)
            {
                GameObject found = FindFirstActiveButton(child.gameObject);
                if (found != null)
                {
                    return found;
                }
            }
        }

        
        return null;
    }
    public void HideText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToZeroAlpha(hideDuration));
       
        if (GameManager.instance.checkRecenterOverrideInput())
        {
            GameManager.ReleaseBuffer();
        }

      
        if (settingsPanel.transform.childCount > 0)
        {
           
            settingsPanel.transform.GetChild(0).gameObject.SetActive(true);

            for (int i = 0; i < settingsPanel.transform.childCount; i++)
            {
                GameObject child = settingsPanel.transform.GetChild(i).gameObject;

              
                if (i > 0)
                {
                    child.SetActive(false);
                }

               
                UIContainer uiContainer = child.GetComponent<UIContainer>();
                if (uiContainer != null)
                {
                    uiContainer.alpha = 1f; 
                }
            }
        }

        staringTime = 0;
        isPanelActive = false;
    }
    public IEnumerator FadeTextToFullAlpha(float time)
    {
        canvasGroup.alpha = 0;
        while (canvasGroup.alpha < 1.0f)
        {
            canvasGroup.alpha += Time.deltaTime / time;
            yield return null;
        }
    }

    public IEnumerator FadeTextToZeroAlpha(float time)
    {
        canvasGroup.alpha = 1;
        while (canvasGroup.alpha > 0.0f)
        {
            canvasGroup.alpha -= Time.deltaTime / time;
            yield return null;
        }
    }
}