using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class FlowerGameManager : MonoBehaviour
{
    public static FlowerGameManager Instance;
    public GameObject InfoPanel, FinishPanel;
    public GameObject Cloud;
    public DynamicTutorialManager PanelText;
    public FlowerLevel[] levels; // 存储所有关卡信息
    private GameObject[] currentLevelFlowers; // 存储当前关卡所有花朵的引用
    public int currentLevelIndex = 0; // 当前关卡索引

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }

        GameManager.currentButton = InfoPanel;
        GameManager.currentItem = Cloud;
        DynamicInputManager.isGameMode = true;
        PanelText.UpdateTutorialText();
    }

    private void Start()
    {
        LoadLevel(currentLevelIndex);
    }

    private void Update()
    {
       
    }

    public bool AllFlowersBloomed()
    {
        Debug.Log("检测是否花朵全部盛开");
        foreach (GameObject flower in currentLevelFlowers)
        {
            FlowerBloom flowerScript = flower.GetComponent<FlowerBloom>();
            if (flowerScript != null && !flowerScript.bloom)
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
        if (GameManager.recenterOverrideInput)
        {
            GameManager.RecenterButtonBuffer = FinishPanel.transform.Find("NextLevel").gameObject;
            Debug.Log("在看外面，rencenterBuffer是" + GameManager.RecenterButtonBuffer);
            GameManager.bufferedGameMode = false;

        }
        else
        {
            GameManager.currentButton = FinishPanel.transform.Find("NextLevel").gameObject;
            GameManager.currentButton.GetComponent<UIButton>().ScaleUp();
        }
    }
    public void LoadLevel(int levelIndex)
    {
        // 确保关卡索引有效
        if (levelIndex >= 0 && levelIndex < levels.Length)
        {
            // 更新当前关卡索引
            currentLevelIndex = levelIndex;

            // 获取当前关卡的花朵父对象
            GameObject flowersParent = levels[levelIndex].flowersParent;

            // 初始化 currentLevelFlowers 数组
            currentLevelFlowers = new GameObject[flowersParent.transform.childCount];
            for (int i = 0; i < flowersParent.transform.childCount; i++)
            {
                currentLevelFlowers[i] = flowersParent.transform.GetChild(i).gameObject;
            }

            // 根据需要显示或隐藏关卡
            foreach (var level in levels)
            {
                bool isActive = level == levels[levelIndex];
                level.environment.SetActive(isActive);
                level.flowersParent.SetActive(isActive);
                FinishPanel.SetActive(false);
                DynamicInputManager.isGameMode = true;
                GameManager.currentButton = InfoPanel;
                Cloud.GetComponent<CloudMovement>().UpdateCloudMove();
                PanelText.UpdateTutorialText();
                if (currentLevelIndex > 1) {

                }
            }
        }
    }

    private void ResetFlowers(GameObject flowersParent)
    {
        foreach (Transform flower in flowersParent.transform)
        {
            var flowerBloom = flower.GetComponent<FlowerBloom>();
            if (flowerBloom != null)
            {
                flowerBloom.ResetBloom();
            }
        }
    }

    public void NextLevel()
    {
        
        int nextLevelIndex = (currentLevelIndex + 1) % levels.Length; // 循环关卡
        LoadLevel(nextLevelIndex);
        ResetFlowers(levels[currentLevelIndex].flowersParent);
    }
    public void RestartLevel()
    {
        
    }

    public void GoNextLevel()
    {
        
    }

    
}