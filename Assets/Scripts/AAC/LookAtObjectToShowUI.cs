using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class LookAtObjectToShowUI : MonoBehaviour
{
    public Transform cameraTransform; 
    public static LookAtObjectToShowUI Instance;
    public GameObject settingsPanel; 
    public float maxDistance = 5f; 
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
            }

            canvasGroup = settingsPanel.GetComponent<CanvasGroup>();
    }
    void Update()
    {
        RaycastHit hit;

        shouldShowPanel = false;
     
        if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out hit, maxDistance))
        {
        
            if (hit.collider.CompareTag("PauseUI"))
            {
                staringTime += Time.deltaTime;
                if (staringTime > 0.3f)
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
                 if (MusicManager.Instance.completionPanel.activeSelf) {

                        shouldShowPanel = false;
                    }
                }

            }
            else {

                staringTime = 0;

            }

        }
        else {
            staringTime = 0;

        }
     
        if (shouldShowPanel != isPanelActive)
        {
            if (shouldShowPanel)
            {
               
               
                ShowText();

            }
            else {
                
                HideText();
            }
          
            Debug.Log("Panel statu:"+isPanelActive);



        }
    }

    public void ShowText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToFullAlpha(showDuration));
      
        GameObject buttonObj = FindFirstActiveButton(settingsPanel);
        if (buttonObj != null)
        {
            Debug.Log("Found UIButton Object：" + buttonObj.name);
            GameManager.BufferButton(buttonObj);
        }
        else
        {
            Debug.LogWarning("No active object with UI Button");
        }

        isPanelActive = true;
       
        DynamicInputManager.isGameMode = false;
        DynamicInputManager.isOneTapMode = false;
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