using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CartGameManager : MonoBehaviour
{
    public EndlessRunnerControllerButton EndlessRunnerButton;
    public GameObject completionPanel;
    public static CartGameManager Instance;
    public bool isReady = false;
    public bool continuePlaying = true;
    public AudioClip EndlessRunnerClip;
    private GameData gameData;
    private float Timer;
    private int Attempts = 0;
    private bool canRecordTime = false;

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
        
    } 
    void Start()
    {
        
    }

   
    void Update()
    {
        
    }
}
