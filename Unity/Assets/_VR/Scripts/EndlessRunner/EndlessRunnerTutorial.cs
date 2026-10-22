using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// Smart Endless Runner Tutorial System
/// Displays different tutorial content based on player input capabilities
/// Automatically shows and hides without player interaction
/// </summary>
public class EndlessRunnerTutorial : MonoBehaviour
{
    [Header("Tutorial UI")]
    public GameObject tutorialPanel;
    public TextMeshProUGUI tutorialTitle;
    public TextMeshProUGUI tutorialDescription;
    public TextMeshProUGUI tutorialInstruction;
    
    [Header("Tutorial Settings")]
    public bool showTutorialOnStart = true;
    public float tutorialDisplayTime = 4f; // Increased for better readability
    public bool autoAdvance = false; // Disabled auto-advance tutorial sequence
    public float fadeInTime = 0.5f;
    public float fadeOutTime = 0.5f;
    public float tutorialIntervalTime = 1f; // Time between tutorials
    
    [Header("Pre-Game Tutorial")]
    public bool showStartGameTutorial = true; // Whether to show start game tutorial
    public float startGameTutorialDisplayTime = 5f; // Start game tutorial display time
    
    [Header("Tutorial Content")]
    public TutorialStep[] tutorialSteps;
    
    [System.Serializable]
    public class TutorialStep
    {
        public string title;
        public string description;
        public string instruction;
        public bool requiresLaneSwitch;
        public bool requiresShooting;
        public bool requiresJump;
        public bool isOptional = false;
        public float customDisplayTime = -1f; // Use default if -1
    }
    
    private int currentStepIndex = 0;
    private bool isTutorialActive = false;
    private bool isStartGameTutorialShown = false; // Whether start game tutorial has been shown
    private bool isGameTutorialStarted = false; // Whether game tutorial has been started
    private Coroutine tutorialCoroutine;
    private Coroutine autoAdvanceCoroutine;
    private Coroutine currentTutorialCoroutine; // Current tutorial display coroutine
    
    // Player capability assessment
    private bool canLaneSwitch = false;
    private bool canShoot = false;
    private bool canJump = true; // Jumping is usually a basic ability
    
    // Auto-trigger conditions
    private bool hasShownJumpTutorial = false;
    private bool hasShownLaneSwitchTutorial = false;
    private bool hasShownShootTutorial = false;
    private bool hasShownCoinTutorial = false;
    
    // Game state tracking
    private CartGameManager gameManager;
    private int lastJumpCount = 0;
    private int lastLaneSwitchCount = 0;
    private int lastBulletsFired = 0;
    private int lastCoinCount = 0;
    
    // Tutorial queue system
    private Queue<TutorialStep> tutorialQueue = new Queue<TutorialStep>();
    private bool isProcessingQueue = false;
    
    void Start()
    {
        gameManager = CartGameManager.Instance;
        
        // Show start game tutorial (if enabled)
        if (showStartGameTutorial && !isStartGameTutorialShown)
        {
            StartCoroutine(ShowStartGameTutorialWithDelay());
        }
    }
    
    void Update()
    {
        if (gameManager != null && isTutorialActive)
        {
            CheckForAutoTriggers();
        }
        
        // Only enable tutorial system when game starts, don't auto-show all tutorials
        if (gameManager != null && gameManager.gameStarted && showTutorialOnStart && !isTutorialActive && !isGameTutorialStarted)
        {
            isGameTutorialStarted = true; // Mark that game tutorial has been started
            StartTutorial(); // This now only enables the system, doesn't show tutorials
        }
    }
    
    /// <summary>
    /// Delayed display of start game tutorial to ensure system initialization
    /// </summary>
    private IEnumerator ShowStartGameTutorialWithDelay()
    {
        yield return new WaitForSeconds(1f); // Wait for system initialization
        
        if (gameManager != null && !gameManager.gameStarted && !isStartGameTutorialShown)
        {
            ShowStartGameTutorial();
        }
    }
    
    /// <summary>
    /// Show start game tutorial
    /// </summary>
    private void ShowStartGameTutorial()
    {
        if (isStartGameTutorialShown || tutorialPanel == null) return;
        
        isStartGameTutorialShown = true;
        
        // Set start game tutorial content
        if (tutorialTitle != null)
        {
            tutorialTitle.text = XogoCopy.Get(XogoCopy.Key.RunnerWelcome);
        }
        
        if (tutorialDescription != null)
        {
            tutorialDescription.text = XogoCopy.Get(XogoCopy.Key.RunnerWelcomeDesc);
        }
        
        if (tutorialInstruction != null)
        {
            string buttonIcon = ButtonIconHelper.GetPrimaryButtonIcon();
            if (!string.IsNullOrEmpty(buttonIcon))
            {
                tutorialInstruction.text = XogoCopy.Format(XogoCopy.Key.RunnerPressIconGame, buttonIcon);
            }
            else
            {
                tutorialInstruction.text = XogoCopy.Get(XogoCopy.Key.RunnerPressAnyGame);
            }
        }
        
        // Show tutorial panel
        StartCoroutine(ShowTutorialWithFade());
        
        // Auto-hide start game tutorial
        StartCoroutine(AutoHideStartGameTutorial());
    }
    
    /// <summary>
    /// Auto-hide start game tutorial
    /// </summary>
    private IEnumerator AutoHideStartGameTutorial()
    {
        yield return new WaitForSeconds(startGameTutorialDisplayTime);
        
        if (tutorialPanel != null && tutorialPanel.activeInHierarchy && !gameManager.gameStarted)
        {
            StartCoroutine(HideTutorialWithFade());
        }
    }
    
    /// <summary>
    /// Hide start game tutorial when game starts
    /// </summary>
    public void OnGameStarted()
    {
        if (isStartGameTutorialShown && tutorialPanel != null && tutorialPanel.activeInHierarchy)
        {
            StartCoroutine(HideTutorialWithFade());
        }
    }
    
    /// <summary>
    /// Delayed start to ensure all systems are initialized
    /// </summary>
    private IEnumerator DelayedStartTutorial()
    {
        yield return new WaitForSeconds(1f); // Wait for game to fully start
        StartTutorial();
    }
    
    /// <summary>
    /// Start the tutorial
    /// </summary>
    public void StartTutorial()
    {
        if (isTutorialActive) return;
        
        EvaluatePlayerCapabilities();
        TutorialStep[] availableSteps = FilterTutorialSteps();
        
        if (availableSteps.Length > 0)
        {
            isTutorialActive = true;
            currentStepIndex = 0;
            // Don't automatically show all tutorials, just enable the system
            // ShowTutorialStep(availableSteps[currentStepIndex]);
            
            // if (autoAdvance)
            // {
            //     StartAutoAdvance(availableSteps);
            // }
        }
    }
    
    /// <summary>
    /// Check for automatic tutorial triggers based on player actions
    /// </summary>
    private void CheckForAutoTriggers()
    {
        if (gameManager == null) return;
        
        // Check for jump tutorial trigger
        if (!hasShownJumpTutorial && canJump && gameManager.jumpCount > lastJumpCount)
        {
            ShowSpecificTutorial("Jump");
            hasShownJumpTutorial = true;
            lastJumpCount = gameManager.jumpCount;
        }
        
        // Check for lane switch tutorial trigger
        if (!hasShownLaneSwitchTutorial && canLaneSwitch && gameManager.laneSwitchCount > lastLaneSwitchCount)
        {
            ShowSpecificTutorial("Lane Switch");
            hasShownLaneSwitchTutorial = true;
            lastLaneSwitchCount = gameManager.laneSwitchCount;
        }
        
        // Check for shoot tutorial trigger
        if (!hasShownShootTutorial && canShoot && gameManager.bulletsFired > lastBulletsFired)
        {
            ShowSpecificTutorial("Shoot");
            hasShownShootTutorial = true;
            lastBulletsFired = gameManager.bulletsFired;
        }
        
        // Check for coin tutorial trigger
        if (!hasShownCoinTutorial && gameManager.coinCount > lastCoinCount + 2)
        {
            ShowSpecificTutorial("Coin");
            hasShownCoinTutorial = true;
            lastCoinCount = gameManager.coinCount;
        }
    }
    
    /// <summary>
    /// Evaluate player capabilities based on input mode
    /// </summary>
    private void EvaluatePlayerCapabilities()
    {
        string inputMode = InputProfile.Mode.ToString();
        
        // Determine capabilities based on input mode
        switch (inputMode)
        {
            case "SingleButtonHolding":
                canLaneSwitch = false; // Cannot switch lanes (no secondary button)
                canShoot = false; // Cannot shoot (no secondary button)
                canJump = true; // Primary button is always jump
                break;
                
            case "SingleButtonLite":
                canLaneSwitch = false; // Cannot switch lanes (no secondary button)
                canShoot = false; // Cannot shoot (no secondary button)
                canJump = true; // Primary button is always jump
                break;
                
            case "DualButtonHolding":
                canLaneSwitch = true; // Secondary button for lane switching
                canShoot = true; // Secondary button for shooting
                canJump = true; // Primary button is always jump
                break;
                
            case "DualButtonLite":
                canLaneSwitch = true; // Secondary button for lane switching
                canShoot = true; // Secondary button for shooting
                canJump = true; // Primary button is always jump
                break;
                
            default:
                canLaneSwitch = false;
                canShoot = false;
                canJump = true; // Primary button is always jump
                break;
        }
        
        Debug.Log($"Player capability assessment - Lane Switch: {canLaneSwitch}, Shooting: {canShoot}, Jump: {canJump}");
    }
    
    /// <summary>
    /// Filter tutorial steps suitable for the player
    /// </summary>
    private TutorialStep[] FilterTutorialSteps()
    {
        List<TutorialStep> availableSteps = new List<TutorialStep>();
        
        foreach (TutorialStep step in tutorialSteps)
        {
            bool canShowStep = true;
            
            // Check lane switching requirement
            if (step.requiresLaneSwitch && !canLaneSwitch)
            {
                canShowStep = false;
            }
            
            // Check shooting requirement
            if (step.requiresShooting && !canShoot)
            {
                canShowStep = false;
            }
            
            // Check jumping requirement
            if (step.requiresJump && !canJump)
            {
                canShowStep = false;
            }
            
            if (canShowStep)
            {
                availableSteps.Add(step);
            }
        }
        
        return availableSteps.ToArray();
    }
    
    /// <summary>
    /// Show tutorial step with smooth animation
    /// </summary>
    private void ShowTutorialStep(TutorialStep step)
    {
        if (tutorialPanel != null)
        {
            // Set content
            if (tutorialTitle != null)
            {
                tutorialTitle.text = XogoCopy.LocalizeExisting(step.title);
            }
            
            if (tutorialDescription != null)
            {
                string description = ReplaceButtonIcons(XogoCopy.LocalizeExisting(step.description));
                tutorialDescription.text = description;
            }
            
            if (tutorialInstruction != null)
            {
                string instruction = ReplaceButtonIcons(XogoCopy.LocalizeExisting(step.instruction));
                tutorialInstruction.text = instruction;
            }
            
            // Show with fade in animation
            StartCoroutine(ShowTutorialWithFade());
        }
    }
    
    /// <summary>
    /// Show tutorial panel with fade in animation
    /// </summary>
    private IEnumerator ShowTutorialWithFade()
    {
        if (tutorialPanel == null) yield break;
        
        // Ensure panel is active but transparent
        tutorialPanel.SetActive(true);
        
        CanvasGroup canvasGroup = tutorialPanel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = tutorialPanel.AddComponent<CanvasGroup>();
        }
        
        // Fade in
        canvasGroup.alpha = 0f;
        float elapsed = 0f;
        
        while (elapsed < fadeInTime)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInTime);
            yield return null;
        }
        
        canvasGroup.alpha = 1f;
    }
    
    /// <summary>
    /// Hide tutorial panel with fade out animation
    /// </summary>
    private IEnumerator HideTutorialWithFade()
    {
        if (tutorialPanel == null) yield break;
        
        CanvasGroup canvasGroup = tutorialPanel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = tutorialPanel.AddComponent<CanvasGroup>();
        }
        
        // Fade out
        float elapsed = 0f;
        while (elapsed < fadeOutTime)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutTime);
            yield return null;
        }
        
        canvasGroup.alpha = 0f;
        tutorialPanel.SetActive(false);
    }
    
    /// <summary>
    /// Replace button icon placeholders in text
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
        if (canShoot)
        {
            text = text.Replace("{shoot}", ButtonIconHelper.GetSecondaryButtonIcon());
        }
        else
        {
            text = text.Replace("{shoot}", XogoCopy.Get(XogoCopy.Key.CannotShoot));
        }
        
        // Replace lane switch button icon
        if (canLaneSwitch)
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
    /// Show specific tutorial step (for in-game instant hints)
    /// </summary>
    public void ShowSpecificTutorial(string tutorialType)
    {
        TutorialStep step = GetTutorialStepByType(tutorialType);
        if (step != null)
        {
            // Add tutorial to queue instead of showing immediately
            tutorialQueue.Enqueue(step);
            
            // Start processing queue if not already processing
            if (!isProcessingQueue)
            {
                StartCoroutine(ProcessTutorialQueue());
            }
        }
    }
    
    /// <summary>
    /// Process tutorial queue
    /// </summary>
    private IEnumerator ProcessTutorialQueue()
    {
        isProcessingQueue = true;
        
        while (tutorialQueue.Count > 0)
        {
            TutorialStep step = tutorialQueue.Dequeue();
            
            // Show the tutorial
            ShowTutorialStep(step);
            
            // Wait for tutorial to complete
            float displayTime = step.customDisplayTime > 0 ? step.customDisplayTime : tutorialDisplayTime;
        yield return new WaitForSeconds(displayTime);
        
            // Hide tutorial
        if (tutorialPanel != null && tutorialPanel.activeInHierarchy)
        {
            StartCoroutine(HideTutorialWithFade());
        }
            
            // Wait for fade out to complete
            yield return new WaitForSeconds(fadeOutTime);
            
            // Add interval before next tutorial
            yield return new WaitForSeconds(tutorialIntervalTime);
        }
        
        isProcessingQueue = false;
    }
    
    /// <summary>
    /// Get tutorial step by type
    /// </summary>
    private TutorialStep GetTutorialStepByType(string type)
    {
        foreach (TutorialStep step in tutorialSteps)
        {
            if (step.title.ToLower().Contains(type.ToLower()))
            {
                return step;
            }
        }
        return null;
    }
    
    /// <summary>
    /// Check if specific tutorial should be shown
    /// </summary>
    public bool ShouldShowTutorial(string tutorialType)
    {
        TutorialStep step = GetTutorialStepByType(tutorialType);
        if (step == null) return false;
        
        // Check if player capabilities meet requirements
        if (step.requiresLaneSwitch && !canLaneSwitch) return false;
        if (step.requiresShooting && !canShoot) return false;
        if (step.requiresJump && !canJump) return false;
        
        return true;
    }
    
    /// <summary>
    /// Get current player capability description
    /// </summary>
    public string GetPlayerCapabilityDescription()
    {
        List<string> capabilities = new List<string>();
        
        if (canJump) capabilities.Add("Jump");
        if (canLaneSwitch) capabilities.Add("Lane Switch");
        if (canShoot) capabilities.Add("Shoot");
        
        if (capabilities.Count == 0)
        {
            return "Basic Movement";
        }
        
        return string.Join(", ", capabilities);
    }
    
    // Preset tutorial steps
    [ContextMenu("Setup Default Tutorial Steps")]
    public void SetupDefaultTutorialSteps()
    {
        tutorialSteps = new TutorialStep[]
        {
            new TutorialStep
            {
                title = "Jump to Avoid Obstacles",
                description = "When you encounter obstacles, you can jump to avoid them.",
                instruction = "Press {jump} to jump",
                requiresLaneSwitch = false,
                requiresShooting = false,
                requiresJump = true,
                customDisplayTime = 4f
            },
            new TutorialStep
            {
                title = "Collect Coins",
                description = "Collecting coins gives you points. Try to collect as many coins as possible!",
                instruction = "Move over coins to collect them automatically",
                requiresLaneSwitch = false,
                requiresShooting = false,
                requiresJump = false,
                customDisplayTime = 3.5f
            },
            new TutorialStep
            {
                title = "Switch Lanes to Avoid",
                description = "When you can't jump, you can switch lanes to avoid obstacles.",
                instruction = "Press {laneswitch} to switch lanes",
                requiresLaneSwitch = true,
                requiresShooting = false,
                requiresJump = false,
                customDisplayTime = 4f
            },
            new TutorialStep
            {
                title = "Shoot Enemies",
                description = "Shooting UFOs gives you extra points.",
                instruction = "Press {shoot} to shoot",
                requiresLaneSwitch = false,
                requiresShooting = true,
                requiresJump = false,
                customDisplayTime = 4f
            },
            new TutorialStep
            {
                title = "Combine Actions",
                description = "Combine jumping, lane switching, and shooting to get higher scores!",
                instruction = "Use all actions flexibly",
                requiresLaneSwitch = true,
                requiresShooting = true,
                requiresJump = true,
                customDisplayTime = 4.5f
            }
        };
    }
    
    /// <summary>
    /// End tutorial
    /// </summary>
    private void EndTutorial()
    {
        isTutorialActive = false;
        
        if (autoAdvanceCoroutine != null)
        {
            StopCoroutine(autoAdvanceCoroutine);
            autoAdvanceCoroutine = null;
        }
        
        Debug.Log("Endless Runner tutorial system ended");
    }
    
    /// <summary>
    /// Clear tutorial queue
    /// </summary>
    public void ClearTutorialQueue()
    {
        tutorialQueue.Clear();
        isProcessingQueue = false;
        
        if (currentTutorialCoroutine != null)
        {
            StopCoroutine(currentTutorialCoroutine);
            currentTutorialCoroutine = null;
        }
    }
    
    /// <summary>
    /// Get current queue status
    /// </summary>
    public string GetQueueStatus()
    {
        return $"Queue Count: {tutorialQueue.Count}, Processing: {isProcessingQueue}";
    }
} 