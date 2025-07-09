using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using static DynamicInputManager;
using UnityEngine.UI;
using DG.Tweening;

public class CartGameManager : MonoBehaviour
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
    public static CartGameManager Instance;
    
    public bool isReady = false;
    public bool continuePlaying = true;
    public bool gameStarted = false;
    public AudioClip EndlessRunnerClip;
    private GameData gameData;
    private float Timer;
    private int Attempts = 0;
    private bool canRecordTime = false;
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
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        GroundTile.isOneLaneMode = false;
        currentCartMovementMode = CartMovementMode.DualLane;
        currentGameInputMode = GameInputMode.MultiReact;
        GameManager.currentButton = EndlessRunnerButton.gameObject;
        GameManager.instance.SwitchBackgroundMusic(EndlessRunnerClip, 2f);
        gameData = GameManager.instance.gameData;
        cart = FindAnyObjectByType<CartMovement>();
    }

    void Start()
    {
        StartCoroutine(GroundSpawner.Instance.InitialSpawnTile());
        // Remove auto-start game, wait for player input
        // cart.StartGame();
        // canRecordTime = true;
        // Timer = 0;
        health = 50;
        healthSlider.value = health; // Initialize the slider with the initial health value
        water = 100; // Start with full water
        waterSlider.value = water; // Initialize the slider with the initial water value
        UpdateUI();
        
        // Set game not started state
        gameStarted = false;
        canRecordTime = false;
        continuePlaying = false; // Ensure no ground generation when game hasn't started
        Timer = 0;
        
        // Show start prompt with delay to ensure systems are initialized
        StartCoroutine(ShowStartPromptWithDelay());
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
            string buttonIcon = DynamicInputManager.GetPrimaryButtonSpriteTag();
            if (!string.IsNullOrEmpty(buttonIcon))
            {
                startGameText.text = $"Press {buttonIcon} to start";
            }
            else
            {
                startGameText.text = "Press any button to start";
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
            string buttonIcon = DynamicInputManager.GetPrimaryButtonSpriteTag();
            if (!string.IsNullOrEmpty(buttonIcon))
            {
                string currentText = startGameText.text;
                string newText = $"Press {buttonIcon} to start";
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
        canRecordTime = true;
        Timer = 0;
        
        // Hide start game prompt
        HideStartGamePrompt();
        
        // Notify tutorial system that game has started
        EndlessRunnerTutorial tutorial = FindObjectOfType<EndlessRunnerTutorial>();
        if (tutorial != null)
        {
            tutorial.OnGameStarted();
        }
        
        Debug.Log("Endless Runner game started by player input!");
    }

    void Update()
    {
        if (canRecordTime)
        {
            Timer += Time.deltaTime;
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
    healthText.text = $"Health: {_health}";
    scoreText.text = $"Score: {score}";
    waterText.text = $"Water: {_water}";

    if (healthSlider != null)
     healthSlider.DOValue(health, 0.3f);

    if (waterSlider != null)
     waterSlider.DOValue(water, 0.3f);
}
    
    public void GameOver()
    {
        canRecordTime = false;
        continuePlaying = false;
        cart.StopGame();
        currentGameInputMode = GameInputMode.None;
        completionPanel.SetActive(true);
        var sessionData = new Dictionary<string, object>
    {
        { "game", "CartEndlessRunner" },
        { "timeSurvived", Timer },
        { "distance", distance },
        { "score", score },
        { "healthRemaining", health },
        { "waterRemaining", water },
        { "coinsCollected", coinCount },
        { "obstaclesHit", obstacleHits },
        { "jumps", jumpCount },
        { "laneSwitches", laneSwitchCount },
        { "bulletsFired", bulletsFired },
        { "ufoKills", ufoKills },
        { "eagleHits", eagleHits },
        { "eagleHitAccuracies", eagleHitAccuracies }
    };

    SessionLogger.LogSession(sessionData);
        if (GameManager.instance.checkRecenterOverrideInput())
        {
            if (GameManager.RecenterButtonBuffers.Count > 0)
            {
                GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count-1] = completionPanel.transform.Find("Replay").gameObject;
                Debug.Log("Looking away rencenterBuffer is " + GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count - 1]);
            }
            GameManager.bufferedGameInputMode = GameInputMode.None;
        }
        else {
            GameManager.currentButton = completionPanel.transform.Find("Replay").gameObject;
            GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        }
        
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

    /// <summary>
    /// 退回到主界面
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("Quitting Endless Runner game, returning to Main Menu");
        
        // 停止游戏
        canRecordTime = false;
        continuePlaying = false;
        cart.StopGame();
        
        // 停止水分流失协程
        StopDesertSurvival();
        
        // 重置输入模式
        currentGameInputMode = GameInputMode.None;
        
        // 切换到主界面
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
    }

    /// <summary>
    /// 重新加载游戏
    /// </summary>
    public void ReplayGame()
    {
        Debug.Log("Reloading Endless Runner game");
        
        // 停止游戏
        canRecordTime = false;
        continuePlaying = false;
        cart.StopGame();
        
        // 停止水分流失协程
        StopDesertSurvival();
        
        // 重置输入模式
        currentGameInputMode = GameInputMode.None;
        
        // 使用统一的场景管理器重新加载当前场景
        // 这样会通过LoadingScene机制正确地重新加载场景
        string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        SceneTransationManager.Instance.LoadSceneByName(currentSceneName);
    }
}
