using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AACLookAtCheck : MonoBehaviour
{
    public Transform cameraTransform; // Player camera transform
    public float maxDistance = 10f; // Maximum raycast distance
    private float showDuration = 0.4f;
    private float hideDuration = 0.4f;
    public CanvasGroup canvasGroup;
    [SerializeField]
    private float staringTime = 0f;
    [SerializeField]
    private bool isPanelActive = false;
    [SerializeField]
    public bool shouldShowPanel = false;// Track the current settings panel state
    public BaseButton firstSelectButton;
    public GameObject currentHighlitedButton;
    public UIContainer firstSelectContainer;
    private void Awake()
    {

        canvasGroup = this.GetComponent<CanvasGroup>();
    }
    void Update()
    {
        shouldShowPanel = GazeRay.HitsTag(cameraTransform, maxDistance, "PauseUI");
        if (shouldShowPanel)
        {
            staringTime += Time.deltaTime;
            if (staringTime <= 0.3f)
            {
                shouldShowPanel = false;
            }
        }
        else
        {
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
        isPanelActive = true;
        StopAllCoroutines();
        StartCoroutine(FadeTextToFullAlpha(showDuration));
      
        if (currentHighlitedButton == null)
        {
            if (firstSelectButton != null)
            {
                GameManager.BufferButton(firstSelectButton.gameObject);
            }
        }
        else
        {
            GameManager.BufferButton(currentHighlitedButton);
        }
        
        
       
    }

    
    public void HideText()
    {
        isPanelActive = false;
        currentHighlitedButton = GameManager.currentButton;
        StopAllCoroutines();
        StartCoroutine(FadeTextToZeroAlpha(hideDuration));
       // Debug.Log("recenterOverrideInput" + GameManager.recenterOverrideInput);
     
            GameManager.ReleaseBuffer();
        
        staringTime = 0;
       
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
