using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using static DynamicInputManager;

public class FlowerGameManager : MonoBehaviour
{
    public static FlowerGameManager Instance;
    public GameObject InfoPanel, FinishPanel,LevelPanels;
    public GameObject Cloud;
    public AudioClip BackgroundMusic;
    public DynamicTutorialManager PanelText;
    public FlowerLevel[] levels;
    public GameObject[] currentLevelFlowers; 
    public int currentLevelIndex = 0;
    public List<StandUpAnimation> animatables;
    private bool canRecordTimer = false;
    private float Timer;
    private int Attempts,WastedAttempts;
    private GameData gameData;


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
        gameData = GameManager.instance.gameData;
        GameManager.currentButton = InfoPanel;
        GameManager.currentItem = Cloud;
        currentGameInputMode = GameInputMode.Regular;
        GameManager.instance.SwitchBackgroundMusic(BackgroundMusic, 2f);
        PanelText.UpdateTutorialText();
        currentLevelIndex = gameData.CloudyGardenData.CurrentLevel;
        
    }
    public void Register(StandUpAnimation animatable)
    {
        animatables.Add(animatable);
    }
    private void Start()
    {
        GameManager.currentOS = GameManager.CloudyGardenOS;
        GameManager.AddOffset();
        LoadLevel(currentLevelIndex);
    }

    private void Update()
    {
        if (canRecordTimer) {
            Timer += Time.deltaTime;
        }
    }
    public void ResetAllAnimatables()
    {
        foreach (var animatable in animatables)
        {
            if(animatable.transformSaved)
            animatable.ResetAndStandUp();
        }
    }
    public bool AllFlowersBloomed()
    {
       
        foreach (GameObject flower in currentLevelFlowers)
        {
            Flower flowerScript = flower.GetComponentInChildren<Flower>();
            if (flowerScript != null && !flowerScript.isWatered)
            {
                return false;
            }
        }
        return true;
    }
    public void CheckForCompletion()
    {
        if (AllFlowersBloomed())
        {
            canRecordTimer = false;
            StartCoroutine(ShowCompletionPanelAfterDelay(3f)); 
        }



    }

    private IEnumerator ShowCompletionPanelAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ShowCompletionPanel(); 
    }
    public void ShowCompletionPanel()
    {
        FinishPanel.SetActive(true);

        currentGameInputMode = GameInputMode.None;
        if (GameManager.instance.checkRecenterOverrideInput())
        {
            if (GameManager.RecenterButtonBuffers.Count > 0)
            {
                GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count - 1] = FinishPanel.transform.Find("NextLevel").gameObject;
                Debug.Log("在看外面，rencenterBuffer是" + GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count - 1]);
            }
            var levelData = gameData.CloudyGardenData.GetLevelData(currentLevelIndex);
            levelData.SessionRecords.Add(new CloudyGardenSessionRecord(Timer, Attempts, WastedAttempts));
             var sessionData = new Dictionary<string, object>
        {
            { "game", "CloudyGarden" },
            { "level", currentLevelIndex },
            { "reactionTime", Timer },
            { "attempts", Attempts },
            { "wasteAttempts", WastedAttempts },
            { "accuracy", Attempts > 0 
                ? 1f - (float)WastedAttempts / Attempts 
                : 0f }
        };
        SessionLogger.LogSession(sessionData);
            currentGameInputMode = GameInputMode.None;
            canRecordTimer = false;
            LookAtObjectToShowUI.Instance.HideText();
            LookAtObjectToShowUI.Instance.shouldShowPanel = false;
        }
        else
        {
            GameManager.currentButton = FinishPanel.transform.Find("NextLevel").gameObject;
            GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        }
    }
    public void LoadLevel(int levelIndex)
    {
        if (levelIndex >= 0 && levelIndex < levels.Length)
        {
            currentLevelIndex = levelIndex;
            GameObject flowersLevelgameObject = levels[levelIndex].flowersLevelgameObject;
            currentLevelFlowers = new GameObject[flowersLevelgameObject.transform.childCount];
            gameData.CloudyGardenData.CurrentLevel = levelIndex;
            GameManager.instance.SaveGameData();
            foreach (var level in levels)
            {
                bool isActive = level == levels[levelIndex];
                level.environment.SetActive(isActive);
                level.flowersLevelgameObject.SetActive(isActive);
            }
            for (int i = 0; i < currentLevelFlowers.Length; i++)
            {
                currentLevelFlowers[i] = flowersLevelgameObject.transform.GetChild(i).gameObject;
                var flower = currentLevelFlowers[i].GetComponentInChildren<Flower>();
                if (flower != null)
                {
                    flower.ResetBloom();
                }
                else {
                    Debug.Log("未找到flower");
                }
            }

            FinishPanel.SetActive(false);
            FinishPanel.GetComponent<UIContainer>().alpha = 1;        
            LevelPanels.GetComponent<UIContainer>().alpha = 0;
            LevelPanels.SetActive(false);
            
            
            if (GameManager.instance.checkRecenterOverrideInput())
            {
                GameManager.RecenterButtonBuffers.Clear();
                GameManager.RecenterButtonBuffers.Add(InfoPanel);
                GameManager.bufferedGameInputMode = GameInputMode.Regular;
            }
            else {
                GameManager.currentButton = InfoPanel;
                currentGameInputMode = GameInputMode.Regular;
            }
            Cloud.GetComponent<CloudMovement>().UpdateCloudMove(); 
            PanelText.UpdateTutorialText();

            canRecordTimer = true;
            RenderSettings.skybox = levels[levelIndex].skyboxMaterial;
            ResetAllAnimatables();
            DynamicGI.UpdateEnvironment(); 
        }
    }
    private void ResetFlowers(GameObject flowersLevelGameObject)
    {
        foreach (Transform flower in flowersLevelGameObject.transform)
        {
            var flowerBloom = flower.GetComponent<Flower>();
            if (flowerBloom != null)
            {
                flowerBloom.ResetBloom();
            }
        }

        LookAtObjectToShowUI.Instance.HideText();
    }

    public void NextLevel()
    {       
        int nextLevelIndex = (currentLevelIndex + 1) % levels.Length; 
        LoadLevel(nextLevelIndex);
        ResetFlowers(levels[currentLevelIndex].flowersLevelgameObject);
    }
    public void RestartLevel()
    {
        LoadLevel(currentLevelIndex);
       ResetFlowers(levels[currentLevelIndex].flowersLevelgameObject);
    }
    public void GoLevel(int index)
    {
        LoadLevel(index);
        ResetFlowers(levels[currentLevelIndex].flowersLevelgameObject);
    }
    public void GoToNextLevel()
    {
        StartCoroutine(SceneTransationManager.Instance.TransitionWithFade(() => NextLevel()));
    }
    public void GoRestartLevel()
    {
        StartCoroutine(SceneTransationManager.Instance.TransitionWithFade(() => RestartLevel()));
    }
    public void GoToLevel(int index)
    {
        StartCoroutine(SceneTransationManager.Instance.TransitionWithFade(() => GoLevel(index)));
    }
    public void QuitFlowerGame()
    {
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
    }

    public void AddAttempts() {
        Attempts++;
    }

    public void AddWasteAttempts() {

        WastedAttempts++;
    }
    
}