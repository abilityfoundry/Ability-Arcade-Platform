using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
public class CartGameManager : MonoBehaviour
{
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

    public int health {
        get { return _health; }
        set {
            _health = Mathf.Clamp(value, 0, 100);
            UpdateUI();
        }
    }
    private int score, distance;
    public TMP_Text scoreText, distanceText,healthText;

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
      
        DynamicInputManager.isOneTapMode = true;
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
        if (canRecordTime) {
            Timer += Time.deltaTime;
        }
        distance = (int)cart.GetDistanceTraveled();
        distanceText.text = distance.ToString() + "m";
        
    }
    public void AddScore(int n) {

        score += n;
        UpdateUI();
    }
    void UpdateUI() {

        healthText.text = $"Cart Health: {health.ToString()}";
        scoreText.text = $"Score: {score.ToString()}";
    }
}
