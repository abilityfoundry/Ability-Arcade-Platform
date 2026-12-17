using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using static InputProfile;
using UnityEngine.UI;
using DG.Tweening;

public class CartGameManager : MiniGameSession<CartGameManager>
{
    public int coinCount, obstacleHits, jumpCount, laneSwitchCount;
    public int bulletsFired, ufoKills, eagleHits;
    public List<float> eagleHitAccuracies = new List<float>();
    public enum CartMovementMode
    {
        SingleLane,
        DualLane
    }
    public CartMovementMode currentCartMovementMode;
    public EndlessRunnerControllerButton EndlessRunnerButton;
    private CartMovement cart;
    public GameObject completionPanel;

    public bool isReady = false;
    public bool continuePlaying = true;
    public bool gameStarted = false;
    public AudioClip EndlessRunnerClip;
    private int Attempts = 0;
    private int _health;

    private int _water;
    private Coroutine waterDrainCoroutine;
    public int health
    {
        get { return _health; }
        set
        {
            _health = Mathf.Clamp(value, 0, 50);
            UpdateUI();
        }
    }

    public int water
    {
        get { return _water; }
        set
        {
            _water = Mathf.Clamp(value, 0, 100);
        }
    }
    private int score, distance;
    public TMP_Text scoreText, distanceText, healthText, waterText;
    public Slider healthSlider;
    public Slider waterSlider;
    
    [Header("Start Game UI")]
    public GameObject startGamePanel; // Start game prompt panel
    public TextMeshProUGUI startGameText; // Start game prompt text
    
    // Public properties for accessing score and distance
    public int Score { get { return score; } }
    public int Distance { get { return distance; } }
    
    [Header("Desert Survival Settings")]
    public float waterDrainInterval = 0.5f; 
    public int waterDrainAmount = 4;        
    public int healthDamagePerTick = 5;  
    // The runner positions the player itself, so it skips the shared origin offset.
    protected override float? SceneOffsetScale => null;
    protected override GameInputMode StartingInputMode => GameInputMode.MultiReact;
    protected override string TrackedGameId => XogoGameId.EndlessRunner;

    protected override void Awake()
    {
        base.Awake();

        GroundTile.isOneLaneMode = false;
        currentCartMovementMode = CartMovementMode.DualLane;
        GameManager.currentButton = EndlessRunnerButton.gameObject;
        GameManager.instance.SwitchBackgroundMusic(EndlessRunnerClip, 2f);
        cart = FindAnyObjectByType<CartMovement>();
    }

    protected override void Start()
    {
        base.Start();

        StartCoroutine(GroundSpawner.Instance.InitialSpawnTile());
        health = 50;
        healthSlider.value = health; // Initialize the slider with the initial health value
        water = 100; // Start with full water
        waterSlider.value = water; // Initialize the slider with the initial water value
        UpdateUI();

        // The run does not begin until the player presses a button.
        gameStarted = false;
        continuePlaying = false; // Ensure no ground generation when game hasn't started
        ResetTimer();

        // Show start prompt with delay to ensure systems are initialized
        StartCoroutine(ShowStartPromptWithDelay());
        XogoLocale.Changed += OnLocaleChanged;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        XogoLocale.Changed -= OnLocaleChanged;
    }

    private void OnLocaleChanged()
    {
        UpdateUI();
        if (!gameStarted)
        {
            ShowStartGamePrompt();
        }
    }

    /// <summary>
    /// Show start prompt with delay to ensure all systems are initialized
    /// </summary>
    private IEnumerator ShowStartPromptWithDelay()
    {
        // Wait a short time for systems to initialize
        yield return new WaitForSeconds(0.5f);
        
        ShowStartGamePrompt();
    }

    /// <summary>
    /// Show start game prompt
    /// </summary>
    private void ShowStartGamePrompt()
    {
        if (startGamePanel != null)
        {
            startGamePanel.SetActive(true);
        }
        
        if (startGameText != null)
        {
            // Display different prompt text based on input mode
            string buttonIcon = ButtonIconHelper.GetPrimaryButtonIcon();
            if (!string.IsNullOrEmpty(buttonIcon))
            {
                startGameText.text = XogoCopy.Format(XogoCopy.Key.RunnerPressIcon, buttonIcon);
            }
            else
            {
                startGameText.text = XogoCopy.Get(XogoCopy.Key.RunnerPressAny);
            }
        }
    }

    /// <summary>
    /// Update start prompt text when button icons become available
    /// </summary>
    private void UpdateStartPrompt()
    {
        if (!gameStarted && startGameText != null && startGamePanel != null && startGamePanel.activeSelf)
        {
            string buttonIcon = ButtonIconHelper.GetPrimaryButtonIcon();
            if (!string.IsNullOrEmpty(buttonIcon))
            {
                string currentText = startGameText.text;
                string newText = XogoCopy.Format(XogoCopy.Key.RunnerPressIcon, buttonIcon);
                if (currentText != newText)
                {
                    startGameText.text = newText;
                }
            }
        }
    }

    /// <summary>
    /// Hide start game prompt
    /// </summary>
    private void HideStartGamePrompt()
    {
        if (startGamePanel != null)
        {
            startGamePanel.SetActive(false);
        }
    }

    /// <summary>
    /// Start game - triggered by player button press
    /// </summary>
    public void StartGame()
    {
        if (gameStarted) return; // Prevent duplicate start
        
        gameStarted = true;
        continuePlaying = true; // Allow ground generation after game starts
        cart.StartGame();
        StartTimer();
        
        // Hide start game prompt
        HideStartGamePrompt();
        
        // Notify tutorial system that game has started
        EndlessRunnerTutorial tutorial = FindObjectOfType<EndlessRunnerTutorial>();
        if (tutorial != null)
        {
            tutorial.OnGameStarted();
        }
        
        Debug.Log("Endless Runner game started by player input!");
        GameplayAnalytics.RunStarted();
    }

    protected override void Update()
    {
        base.Update();

        if (isTimerRunning)
        {
            checkGameOver();
        }
        distance = (int)cart.GetDistanceTraveled();
        distanceText.text = distance.ToString() + "m";
        
        // Update start prompt if needed
        UpdateStartPrompt();
    }

    void checkGameOver()
    {
        if (health <= 0)
        {
            GameOver();
        }
    }
    public void AddScore(int n)
    {
        score += n;
        UpdateUI();
    }
   void UpdateUI()
{
    healthText.text = XogoCopy.Format(XogoCopy.Key.RunnerHealth, _health);
    scoreText.text = XogoCopy.Format(XogoCopy.Key.RunnerScore, score);
    waterText.text = XogoCopy.Format(XogoCopy.Key.RunnerWater, _water);

    if (healthSlider != null)
     healthSlider.DOValue(health, 0.3f);

    if (waterSlider != null)
     waterSlider.DOValue(water, 0.3f);
}
    
    public void GameOver()
    {
        StopTimer();
        continuePlaying = false;
        cart.StopGame();
        currentGameInputMode = GameInputMode.None;
        completionPanel.SetActive(true);
        float[] eagleCopy = eagleHitAccuracies != null ? eagleHitAccuracies.ToArray() : new float[0];
        GameplayAnalytics.RunCompleted(new RunnerRunCompletedPayload
        {
            durationSec = Timer,
            distance = distance,
            score = score,
            healthRemaining = health,
            waterRemaining = water,
            coinsCollected = coinCount,
            obstaclesHit = obstacleHits,
            jumps = jumpCount,
            laneSwitches = laneSwitchCount,
            bulletsFired = bulletsFired,
            ufoKills = ufoKills,
            eagleHits = eagleHits,
            eagleHitAccuracies = eagleCopy
        });
        FocusCompletionButton(completionPanel, "Replay");
        
    }
    public void ChangeCartLane(bool oneLaneMode) {
        cart.StartLaneTransition(oneLaneMode);
        if (oneLaneMode)
        {
            currentCartMovementMode = CartMovementMode.SingleLane;
        }
        else
        {
            currentCartMovementMode = CartMovementMode.DualLane;
        }
    }
    private IEnumerator WaterDrainCoroutine()
{
    while (continuePlaying)
    {
        if (StyleManager.Instance.GetCurrentStyleName() == "Desert")
        {
            water = Mathf.Max(0, water - waterDrainAmount);

            if (water <= 0)
            {
                health -= healthDamagePerTick;
            }

            UpdateUI();
        }

        yield return new WaitForSeconds(waterDrainInterval);
    }
}


    public void StartDesertSurvival()
    {
    Debug.Log("Entered Desert style, starting water system.");
    water = 100;

    if (waterDrainCoroutine != null)
    {
        StopCoroutine(waterDrainCoroutine);
    }
    ShowWaterUI(); 
    waterDrainCoroutine = StartCoroutine(WaterDrainCoroutine());
    }
private void ShowWaterUI()
{
    if (waterSlider != null)
        waterSlider.gameObject.SetActive(true);
}

private void HideWaterUI()
{
    if (waterSlider != null)
        waterSlider.gameObject.SetActive(false);
    }
public void StopDesertSurvival()
{
    if (waterDrainCoroutine != null)
    {
        StopCoroutine(waterDrainCoroutine);
        waterDrainCoroutine = null;
    }

    HideWaterUI();
}

public void takeHealthHit(int damage)
{
    health -= damage;
    AnimateHealthHit(); 
}
private void AnimateHealthHit()
{
    if (healthSlider != null)
    {     
    healthSlider.transform.DOShakePosition(
    duration: 0.2f,               
    strength: new Vector3(5f, 0f, 0f),
    vibrato: 30,                
    randomness: 10,              
    snapping: false,
    fadeOut: true
);

      
        Image fillImage = healthSlider.fillRect.GetComponent<Image>();
        if (fillImage != null)
        {
            Color originalColor = fillImage.color;

            fillImage.DOColor(Color.red, 0.1f)
                     .OnComplete(() => fillImage.DOColor(originalColor, 0.2f));
        }
    }
}

    public override void QuitToMainMenu() => QuitGame();

    /// <summary>
    /// Return to the main menu
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("Quitting Endless Runner game, returning to Main Menu");
        
        // Stop the game
        StopTimer();
        continuePlaying = false;
        cart.StopGame();
        
        // Stop the water-loss coroutine
        StopDesertSurvival();
        
        // Reset the input mode
        currentGameInputMode = GameInputMode.None;
        
        // Switch to the main menu
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
    }

    /// <summary>
    /// Reload the game
    /// </summary>
    public void ReplayGame()
    {
        Debug.Log("Reloading Endless Runner game");
        
        // Stop the game
        StopTimer();
        continuePlaying = false;
        cart.StopGame();
        
        // Stop the water-loss coroutine
        StopDesertSurvival();
        
        // Reset the input mode
        currentGameInputMode = GameInputMode.None;
        
        // Reload the current scene through the shared scene manager
        // This reloads the scene through LoadingScene
        string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        SceneTransationManager.Instance.LoadSceneByName(currentSceneName);
    }
}
