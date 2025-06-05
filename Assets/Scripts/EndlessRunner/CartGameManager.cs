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
        cart.StartGame();
        canRecordTime = true;
        Timer = 0;
        health = 50;
        healthSlider.value = health; // Initialize the slider with the initial health value
        water = 100; // Start with full water
        waterSlider.value = water; // Initialize the slider with the initial water value
        UpdateUI();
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

  
}
