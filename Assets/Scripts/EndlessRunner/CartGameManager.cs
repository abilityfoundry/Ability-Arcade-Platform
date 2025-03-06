using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using static DynamicInputManager;

public class CartGameManager : MonoBehaviour
{
    public enum CartMovementMode
    {
        SingleLane,
        DualLane
    }
    public CartMovementMode currentCartMovementMode = CartMovementMode.DualLane;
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

    public int health
    {
        get { return _health; }
        set
        {
            _health = Mathf.Clamp(value, 0, 100);
            UpdateUI();
        }
    }
    private int score, distance;
    public TMP_Text scoreText, distanceText, healthText;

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

        // Set the game input mode to MultiReact.
        currentGameInputMode = GameInputMode.MultiReact;
        GameManager.currentButton = EndlessRunnerButton.gameObject;
        GameManager.instance.SwitchBackgroundMusic(EndlessRunnerClip, 2f);
        gameData = GameManager.instance.gameData;
        cart = FindAnyObjectByType<CartMovement>();
    }

    void Start()
    {
        GroundSpowner.Instance.InitialSpawnTile();
        cart.StartGame();
        canRecordTime = true;
        Timer = 0;
        health = 50;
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
        healthText.text = $"Cart Health: {health.ToString()}";
        scoreText.text = $"Score: {score.ToString()}";
    }
    
    public void GameOver()
    {
        canRecordTime = false;
        continuePlaying = false;
        cart.StopGame();
        currentGameInputMode = GameInputMode.None;
        completionPanel.SetActive(true);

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

  
}
