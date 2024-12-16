using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class FlowerGameManager : MonoBehaviour
{
    public static FlowerGameManager Instance;
    public GameObject InfoPanel, FinishPanel,LevelPanels;
    public GameObject Cloud;
    public AudioClip BackgroundMusic;
    public DynamicTutorialManager PanelText;
    public FlowerLevel[] levels; // 存储所有关卡信息
    public GameObject[] currentLevelFlowers; // 存储当前关卡所有花朵的引用
    public int currentLevelIndex = 0; // 当前关卡索引
    public List<StandUpAnimation> animatables;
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

        GameManager.currentButton = InfoPanel;
        GameManager.currentItem = Cloud;
        DynamicInputManager.isGameMode = true;
        GameManager.instance.SwitchBackgroundMusic(BackgroundMusic, 2f);
        PanelText.UpdateTutorialText();
        currentLevelIndex = GameManager.instance.gameData.FlowerGameLevel;
        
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
        Debug.Log("检测是否花朵全部盛开");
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
            StartCoroutine(ShowCompletionPanelAfterDelay(3f)); // 延时显示
        }
    }

    private IEnumerator ShowCompletionPanelAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay); // 等待指定时间
        ShowCompletionPanel(); // 然后调用展示结束面板的方法
    }
    public void ShowCompletionPanel()
    {
        FinishPanel.SetActive(true);
       
        DynamicInputManager.isGameMode = false;
        if (GameManager.instance.checkRecenterOverrideInput())
        {
            if (GameManager.RecenterButtonBuffers.Count > 0)
            {
                GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count - 1] = FinishPanel.transform.Find("NextLevel").gameObject;
                Debug.Log("在看外面，rencenterBuffer是" + GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count - 1]);
            }
        
            GameManager.bufferedGameMode = false;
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
            GameManager.instance.gameData.FlowerGameLevel = levelIndex;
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
                GameManager.bufferedGameMode = true;
            }
            else {
                GameManager.currentButton = InfoPanel;
                DynamicInputManager.isGameMode = true;
            }
            Cloud.GetComponent<CloudMovement>().UpdateCloudMove(); // 确保云可以重新开始移动
            PanelText.UpdateTutorialText(); // 更新教程文本

            // 更换天空盒
            RenderSettings.skybox = levels[levelIndex].skyboxMaterial;
            ResetAllAnimatables();
            DynamicGI.UpdateEnvironment(); // 更新全局光照环境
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
        int nextLevelIndex = (currentLevelIndex + 1) % levels.Length; // 循环关卡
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
}