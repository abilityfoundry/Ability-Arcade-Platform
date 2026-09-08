using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Endless Runner Instant Hint System
/// Displays help when players encounter difficulties
/// </summary>
public class EndlessRunnerHintSystem : MonoBehaviour
{
    [Header("Hint Settings")]
    public GameObject hintPanel;
    public TextMeshProUGUI hintText;
    public float hintDisplayTime = 3f;
    public float hintFadeTime = 0.5f;
    
    [Header("Hint Trigger Conditions")]
    public int consecutiveObstacleHits = 3; // Consecutive obstacle hits
    public int consecutiveMissedCoins = 5; // Consecutive missed coins
    public float timeWithoutAction = 10f; // Time without action
    public int lowScoreThreshold = 100; // Low score threshold
    
    [Header("Hint Content")]
    public HintData[] hints;
    
    [System.Serializable]
    public class HintData
    {
        public string hintType;
        public string message;
        public bool requiresLaneSwitch;
        public bool requiresShooting;
        public bool requiresJump;
        public float priority = 1f;
    }
    
    private EndlessRunnerTutorial tutorial;
    private CartGameManager gameManager;
    private int currentObstacleHits = 0;
    private int currentMissedCoins = 0;
    private float lastActionTime = 0f;
    private bool isHintActive = false;
    private Coroutine hintCoroutine;
    
    // Player state tracking
    private int lastCoinCount = 0;
    private int lastScore = 0;
    private float lastDistance = 0f;
    
    void Start()
    {
        tutorial = FindObjectOfType<EndlessRunnerTutorial>();
        gameManager = FindObjectOfType<CartGameManager>();
        
        if (hintPanel != null)
            hintPanel.SetActive(false);
        
        // Initialize hint content
        SetupDefaultHints();
    }
    
    void Update()
    {
        if (gameManager == null) return;
        
        // Track player state
        TrackPlayerState();
        
        // Check if hints should be displayed
        CheckForHintTriggers();
    }
    
    /// <summary>
    /// Track player state
    /// </summary>
    private void TrackPlayerState()
    {
        // Check coin collection
        if (gameManager.coinCount > lastCoinCount)
        {
            currentMissedCoins = 0; // Reset missed coin counter
            lastActionTime = Time.time;
        }
        else if (gameManager.coinCount == lastCoinCount)
        {
            currentMissedCoins++;
        }
        
        // Check obstacle collisions
        if (gameManager.obstacleHits > lastScore)
        {
            currentObstacleHits++;
            lastActionTime = Time.time;
        }
        else
        {
            currentObstacleHits = 0;
        }
        
        // Update state
        lastCoinCount = gameManager.coinCount;
        lastScore = gameManager.obstacleHits;
        lastDistance = gameManager.Distance;
    }
    
    /// <summary>
    /// Check hint trigger conditions
    /// </summary>
    private void CheckForHintTriggers()
    {
        if (isHintActive) return;
        
        // Check consecutive obstacle hits
        if (currentObstacleHits >= consecutiveObstacleHits)
        {
            ShowHint("obstacle");
            currentObstacleHits = 0;
            return;
        }
        
        // Check consecutive missed coins
        if (currentMissedCoins >= consecutiveMissedCoins)
        {
            ShowHint("coin");
            currentMissedCoins = 0;
            return;
        }
        
        // Check time without action
        if (Time.time - lastActionTime > timeWithoutAction)
        {
            ShowHint("inactive");
            lastActionTime = Time.time;
            return;
        }
        
        // Check low score
        if (gameManager.Score < lowScoreThreshold && gameManager.Distance > 50f)
        {
            ShowHint("lowscore");
            return;
        }
    }
    
    /// <summary>
    /// Show hint
    /// </summary>
    public void ShowHint(string hintType)
    {
        if (isHintActive) return;
        
        HintData hint = GetHintByType(hintType);
        if (hint == null) return;
        
        // Check if player capabilities meet hint requirements
        if (!CanShowHint(hint)) return;
        
        // Replace button icons
        string message = ReplaceButtonIcons(XogoCopy.LocalizeExisting(hint.message));
        
        // Show hint
        if (hintText != null)
        {
            hintText.text = message;
        }
        
        if (hintPanel != null)
        {
            hintPanel.SetActive(true);
            StartCoroutine(AnimateHint());
        }
        
        isHintActive = true;
        
        // Auto-hide hint
        if (hintCoroutine != null)
            StopCoroutine(hintCoroutine);
        hintCoroutine = StartCoroutine(AutoHideHint());
    }
    
    /// <summary>
    /// Check if hint can be shown
    /// </summary>
    private bool CanShowHint(HintData hint)
    {
        if (tutorial == null) return true;
        
        // Check lane switching requirement
        if (hint.requiresLaneSwitch && !tutorial.ShouldShowTutorial("Lane Switch"))
            return false;
        
        // Check shooting requirement
        if (hint.requiresShooting && !tutorial.ShouldShowTutorial("Shoot"))
            return false;
        
        // Check jumping requirement
        if (hint.requiresJump && !tutorial.ShouldShowTutorial("Jump"))
            return false;
        
        return true;
    }
    
    /// <summary>
    /// Replace button icons
    /// </summary>
    private string ReplaceButtonIcons(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        
        // Replace primary button icon
        text = text.Replace("{primary}", ButtonIconHelper.GetPrimaryButtonIcon());
        
        // Replace secondary button icon
        text = text.Replace("{secondary}", ButtonIconHelper.GetSecondaryButtonIcon());
        
        // Replace jump button icon (always primary button)
        text = text.Replace("{jump}", ButtonIconHelper.GetPrimaryButtonIcon());
        
        // Replace shoot button icon
        if (tutorial != null && tutorial.ShouldShowTutorial("Shoot"))
        {
            text = text.Replace("{shoot}", ButtonIconHelper.GetSecondaryButtonIcon());
        }
        else
        {
            text = text.Replace("{shoot}", XogoCopy.Get(XogoCopy.Key.CannotShoot));
        }
        
        // Replace lane switch button icon
        if (tutorial != null && tutorial.ShouldShowTutorial("Lane Switch"))
        {
            text = text.Replace("{laneswitch}", ButtonIconHelper.GetSecondaryButtonIcon());
        }
        else
        {
            text = text.Replace("{laneswitch}", XogoCopy.Get(XogoCopy.Key.CannotLane));
        }
        
        return text;
    }
    
    /// <summary>
    /// Get hint by type
    /// </summary>
    private HintData GetHintByType(string hintType)
    {
        foreach (HintData hint in hints)
        {
            if (hint.hintType.ToLower() == hintType.ToLower())
            {
                return hint;
            }
        }
        return null;
    }
    
    /// <summary>
    /// Hint animation
    /// </summary>
    private IEnumerator AnimateHint()
    {
        CanvasGroup canvasGroup = hintPanel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = hintPanel.AddComponent<CanvasGroup>();
        }
        
        // Fade in
        canvasGroup.alpha = 0f;
        float elapsed = 0f;
        
        while (elapsed < hintFadeTime)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / hintFadeTime);
            yield return null;
        }
        
        canvasGroup.alpha = 1f;
    }
    
    /// <summary>
    /// Auto-hide hint
    /// </summary>
    private IEnumerator AutoHideHint()
    {
        yield return new WaitForSeconds(hintDisplayTime);
        
        if (hintPanel != null)
        {
            CanvasGroup canvasGroup = hintPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = hintPanel.AddComponent<CanvasGroup>();
            }
            
            // Fade out
            float elapsed = 0f;
            while (elapsed < hintFadeTime)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / hintFadeTime);
                yield return null;
            }
            
            canvasGroup.alpha = 0f;
            hintPanel.SetActive(false);
        }
        
        isHintActive = false;
    }
    
    /// <summary>
    /// Manually hide hint
    /// </summary>
    public void HideHint()
    {
        if (hintCoroutine != null)
        {
            StopCoroutine(hintCoroutine);
            hintCoroutine = null;
        }
        
        if (hintPanel != null)
        {
            hintPanel.SetActive(false);
        }
        
        isHintActive = false;
    }
    
    /// <summary>
    /// Setup default hint content
    /// </summary>
    [ContextMenu("Setup Default Hint Content")]
    public void SetupDefaultHints()
    {
        hints = new HintData[]
        {
            new HintData
            {
                hintType = "obstacle",
                message = "Watch out for obstacles! Press {jump} to jump or {laneswitch} to switch lanes and avoid them.",
                requiresLaneSwitch = true,
                requiresShooting = false,
                requiresJump = true,
                priority = 1f
            },
            new HintData
            {
                hintType = "coin",
                message = "Collecting coins gives you points! Move over coins to collect them automatically.",
                requiresLaneSwitch = false,
                requiresShooting = false,
                requiresJump = false,
                priority = 0.5f
            },
            new HintData
            {
                hintType = "inactive",
                message = "The game is in progress! Press {primary} to start playing.",
                requiresLaneSwitch = false,
                requiresShooting = false,
                requiresJump = false,
                priority = 1f
            },
            new HintData
            {
                hintType = "lowscore",
                message = "Try collecting more coins and shooting UFOs to get higher scores!",
                requiresLaneSwitch = false,
                requiresShooting = true,
                requiresJump = false,
                priority = 0.8f
            },
            new HintData
            {
                hintType = "shooting",
                message = "Shooting UFOs gives you extra points! Press {shoot} to shoot.",
                requiresLaneSwitch = false,
                requiresShooting = true,
                requiresJump = false,
                priority = 0.7f
            },
            new HintData
            {
                hintType = "laneswitch",
                message = "Switching lanes can help you avoid obstacles! Press {laneswitch} to switch lanes.",
                requiresLaneSwitch = true,
                requiresShooting = false,
                requiresJump = false,
                priority = 0.9f
            }
        };
    }
    
    /// <summary>
    /// Record player action
    /// </summary>
    public void RecordPlayerAction()
    {
        lastActionTime = Time.time;
    }
    
    /// <summary>
    /// Get current hint status
    /// </summary>
    public string GetHintStatus()
    {
        if (isHintActive)
        {
            return "Hint is being displayed";
        }
        
        string status = $"Obstacle hits: {currentObstacleHits}/{consecutiveObstacleHits}, ";
        status += $"Missed coins: {currentMissedCoins}/{consecutiveMissedCoins}, ";
        status += $"Time without action: {Time.time - lastActionTime:F1}s/{timeWithoutAction}s";
        
        return status;
    }
} 