using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using static InputProfile;

public class FlowerGameManager : MiniGameSession<FlowerGameManager>
{
    public GameObject InfoPanel, FinishPanel,LevelPanels;
    public GameObject Cloud;
    public AudioClip BackgroundMusic;
    public DynamicTutorialManager PanelText;
    public FlowerLevel[] levels;
    public GameObject[] currentLevelFlowers; 
    public int currentLevelIndex = 0;
    public List<StandUpAnimation> animatables;
    private int Attempts,WastedAttempts;

    protected override float? SceneOffsetScale => GameManager.CloudyGardenOS;
    protected override GameInputMode StartingInputMode => GameInputMode.Regular;
    protected override string TrackedGameId => XogoGameId.CloudyGarden;

    protected override void Awake()
    {
        base.Awake();

        GameManager.currentButton = InfoPanel;
        GameManager.currentItem = Cloud;
        GameManager.instance.SwitchBackgroundMusic(BackgroundMusic, 2f);
        PanelText.UpdateTutorialText();
        currentLevelIndex = gameData.CloudyGardenData.CurrentLevel;
    }
    public void Register(StandUpAnimation animatable)
    {
        animatables.Add(animatable);
    }
    protected override void Start()
    {
        base.Start();

        LoadLevel(currentLevelIndex);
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
            StopTimer();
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
        StopTimer();

        // Recorded regardless of where the player is looking. This used to sit inside
        // the recenter-override branch below, so finishing a level while facing the
        // game logged nothing at all.
        int flowersInLevel = currentLevelFlowers != null ? currentLevelFlowers.Length : 0;
        int watered = 0;
        if (currentLevelFlowers != null)
        {
            for (int i = 0; i < currentLevelFlowers.Length; i++)
            {
                if (currentLevelFlowers[i] == null)
                {
                    continue;
                }

                Flower flowerScript = currentLevelFlowers[i].GetComponentInChildren<Flower>();
                if (flowerScript != null && flowerScript.isWatered)
                {
                    watered++;
                }
            }
        }

        GameplayAnalytics.LevelCompleted(XogoGameId.CloudyGarden, currentLevelIndex, new GardenLevelCompletedPayload
        {
            durationSec = Timer,
            rainAttempts = Attempts,
            rainMisses = WastedAttempts,
            flowersInLevel = flowersInLevel,
            flowersWatered = watered
        });

        FocusCompletionButton(FinishPanel, "NextLevel");
        if (GameManager.instance != null && GameManager.instance.checkRecenterOverrideInput()
            && LookAtObjectToShowUI.Instance != null)
        {
            LookAtObjectToShowUI.Instance.HideText();
            LookAtObjectToShowUI.Instance.shouldShowPanel = false;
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

            StartTimer();
            RenderSettings.skybox = levels[levelIndex].skyboxMaterial;
            ResetAllAnimatables();
            DynamicGI.UpdateEnvironment();
            Attempts = 0;
            WastedAttempts = 0;
            RecordLevelStarted();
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

        if (LookAtObjectToShowUI.Instance != null)
        {
            LookAtObjectToShowUI.Instance.HideText();
        }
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

    private void RecordLevelStarted()
    {
        int flowersInLevel = currentLevelFlowers != null ? currentLevelFlowers.Length : 0;
        GameplayAnalytics.LevelStarted(XogoGameId.CloudyGarden, currentLevelIndex, new GardenLevelStartedPayload
        {
            flowersInLevel = flowersInLevel
        });
    }
}