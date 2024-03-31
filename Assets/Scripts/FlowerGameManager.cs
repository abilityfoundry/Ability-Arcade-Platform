using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;

public class FlowerGameManager : MonoBehaviour
{
    public static FlowerGameManager flowerGameManager;
    public GameObject InfoPanel;
    public static FlowerGameManager Instance;
    public Animator CloudAnim;
    public GameObject Cloud;
    public GameObject LevelOneEnvir, LevelTwoEnvir, LevelThreeEnvir;
    public Material Level1Skybox, Level2Skybox, Level3Skybox;
    private void Awake()
    {
        Debug.Log(EventSystem.current.currentSelectedGameObject);
        GameManager.currentButton = InfoPanel;
        GameManager.currentItem = Cloud;
        DynamicInputManager.isGameMode = true;
       // DynamicInputManager.isQuickResponseMode = true;
        flowerGameManager = this.gameObject.GetComponent<FlowerGameManager>();
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
