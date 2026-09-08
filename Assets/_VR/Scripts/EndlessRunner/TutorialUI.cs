using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;

/// <summary>
/// Simplified UI controller for the Endless Runner tutorial system
/// Shows contextual messages with simple confirm/skip options
/// Adapted to work with BaseButton navigation system
/// </summary>
public class TutorialUI : MonoBehaviour
{
    [Header("UI Elements")]
    public GameObject tutorialPanel;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI instructionText;
    
    [Header("Control Buttons")]
    public BaseButton confirmButton;
    public BaseButton skipButton;
    
    [Header("Visual Elements")]
    public GameObject highlightOverlay;
    public GameObject arrowIndicator;
    
    [Header("Animation Settings")]
    public float fadeInDuration = 0.5f;
    public float fadeOutDuration = 0.3f;
    public float textTypeSpeed = 0.05f;
    public float arrowPulseSpeed = 1f;
    
    [Header("Input Icons")]
    public GameObject primaryActionIcon;
    public GameObject secondaryActionIcon;
    public TextMeshProUGUI primaryActionLabel;
    public TextMeshProUGUI secondaryActionLabel;
    
    // Private variables
    private CanvasGroup canvasGroup;
    private Coroutine typewriterCoroutine;
    private bool isVisible = false;
    
    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        
        SetupButtons();
        HideTutorial();
    }

    void OnDestroy()
    {
        if (skipButton != null)
        {
            var skip = skipButton.GetComponent<Button>();
            if (skip != null)
            {
                skip.onClick.RemoveListener(OnSkipClicked);
            }
        }

        if (confirmButton != null)
        {
            var confirm = confirmButton.GetComponent<Button>();
            if (confirm != null)
            {
                confirm.onClick.RemoveListener(OnConfirmClicked);
            }
        }
    }
    
    void SetupButtons()
    {
        // Setup button navigation
        if (confirmButton != null && skipButton != null)
        {
            // Set up navigation between buttons
            confirmButton.NextButton = skipButton.gameObject;
            confirmButton.LastButton = skipButton.gameObject;
            skipButton.NextButton = confirmButton.gameObject;
            skipButton.LastButton = confirmButton.gameObject;
        }
        
        // Setup button click handlers
        if (skipButton != null)
        {
            skipButton.GetComponent<Button>().onClick.AddListener(OnSkipClicked);
        }
        
        if (confirmButton != null)
        {
            confirmButton.GetComponent<Button>().onClick.AddListener(OnConfirmClicked);
        }
    }
    
    public void ShowTutorial()
    {
        if (isVisible) return;
        
        isVisible = true;
        gameObject.SetActive(true);
        
        // Fade in animation
        canvasGroup.alpha = 0f;
        canvasGroup.DOFade(1f, fadeInDuration).SetEase(Ease.OutQuad);
        
        // Show panel
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(true);
        }
        
        // Set current button for navigation
        if (confirmButton != null && confirmButton.gameObject.activeInHierarchy)
        {
            GameManager.currentButton = confirmButton.gameObject;
            EventSystem.current.SetSelectedGameObject(confirmButton.gameObject);
            confirmButton.Highlighted();
        }
        else if (skipButton != null)
        {
            GameManager.currentButton = skipButton.gameObject;
            EventSystem.current.SetSelectedGameObject(skipButton.gameObject);
            skipButton.Highlighted();
        }
        
        // Start arrow animation
        StartArrowAnimation();
    }
    
    public void ShowTutorialMessage(string title, string description, string instruction)
    {
        if (titleText != null)
        {
            titleText.text = title;
        }
        
        if (descriptionText != null)
        {
            descriptionText.text = description;
        }
        
        if (instructionText != null)
        {
            instructionText.text = instruction;
        }
        
        // Show tutorial
        ShowTutorial();
    }
    
    public void HideTutorial()
    {
        if (!isVisible) return;
        
        isVisible = false;
        
        // Stop typewriter effect
        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = null;
        }
        
        // Fade out animation
        canvasGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad)
            .OnComplete(() => {
                gameObject.SetActive(false);
                if (tutorialPanel != null)
                {
                    tutorialPanel.SetActive(false);
                }
            });
        
        // Stop arrow animation
        StopArrowAnimation();
    }
    
    IEnumerator TypewriterEffect(TextMeshProUGUI textComponent, string fullText)
    {
        textComponent.text = "";
        
        for (int i = 0; i < fullText.Length; i++)
        {
            textComponent.text += fullText[i];
            yield return new WaitForSeconds(textTypeSpeed);
        }
    }
    
    void StartArrowAnimation()
    {
        if (arrowIndicator != null)
        {
            arrowIndicator.transform.DOScale(Vector3.one * 1.2f, arrowPulseSpeed)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);
        }
    }
    
    void StopArrowAnimation()
    {
        if (arrowIndicator != null)
        {
            arrowIndicator.transform.DOKill();
            arrowIndicator.transform.localScale = Vector3.one;
        }
    }
    
    // Button event handlers
    void OnSkipClicked()
    {
        // Tutorial system removed
        HideTutorial();
    }
    
    void OnConfirmClicked()
    {
        // This will be handled by the tutorial system
        // The button click will trigger the confirmation in ExecuteTutorialMessage
    }
    
    // Public methods for external control
    public void ShowHighlight(GameObject target, Vector3 offset = default)
    {
        if (highlightOverlay != null && target != null)
        {
            highlightOverlay.SetActive(true);
            highlightOverlay.transform.position = target.transform.position + offset;
        }
    }
    
    public void HideHighlight()
    {
        if (highlightOverlay != null)
        {
            highlightOverlay.SetActive(false);
        }
    }
    
    public void ShowArrow(Vector3 position, Vector3 direction)
    {
        if (arrowIndicator != null)
        {
            arrowIndicator.SetActive(true);
            arrowIndicator.transform.position = position;
            arrowIndicator.transform.forward = direction;
            StartArrowAnimation();
        }
    }
    
    public void HideArrow()
    {
        if (arrowIndicator != null)
        {
            arrowIndicator.SetActive(false);
            StopArrowAnimation();
        }
    }
    
    // Debug methods
    [ContextMenu("Test Show Tutorial")]
    public void TestShowTutorial()
    {
        ShowTutorial();
    }
    
    [ContextMenu("Test Hide Tutorial")]
    public void TestHideTutorial()
    {
        HideTutorial();
    }
} 