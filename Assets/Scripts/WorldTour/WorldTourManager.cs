using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorldTourManager : MonoBehaviour
{
    // Start is called before the first frame update
    public static  WorldTourManager Instance;
    public GameObject OptionPanel, FinishPanel,LevelPanels;
    public GameObject AnswerButton;
    public GameObject QuitButton;
    public AudioClip BackgroundMusic;

    private GameData gameData;

    // Street View controller used to load下一张全景
    [SerializeField] private GoogleStreetViewReal360 streetView;

    // Option buttons（基于 BaseButton/UIButton 派生）
    [SerializeField] private BaseButton optionAButton;
    [SerializeField] private BaseButton optionBButton;

    
    [TextArea]
    public List<string> localCityPool = new List<string>();

    private int correctIndex = -1;
    private string correctAnswer = "";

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
        GameManager.currentButton = AnswerButton;
      
        if (OptionPanel != null) OptionPanel.SetActive(false);

       
        if (streetView == null)
        {
            streetView = FindObjectOfType<GoogleStreetViewReal360>();
        }

      
        AutoWireOptionButtons();

        
        EnsureDefaultLocalCities();
        // 不使用 Unity Button onClick；由派生按钮在 GoConfirm 中回调本管理器方法

    }

    private void AutoWireOptionButtons()
    {
        if (OptionPanel == null) return;
        var buttons = OptionPanel.GetComponentsInChildren<BaseButton>(true);
        if (buttons != null && buttons.Length >= 2)
        {
            if (optionAButton == null) optionAButton = buttons[0];
            if (optionBButton == null) optionBButton = buttons[1];
        }
        // 标注索引：通过名字标记或不依赖索引（点击时在按钮脚本中分别调用 HandleOptionSelected(0/1)）
    }

    private void EnsureDefaultLocalCities()
    {
        if (localCityPool == null) localCityPool = new List<string>();
        if (localCityPool.Count > 0) return;
        // 与 StreetView 预设相近的一组默认城市
        localCityPool.AddRange(new[]
        {
            "New York, USA",
            "Paris, France",
            "London, UK",
            "Barcelona, Spain",
            "Rome, Italy",
            "Berlin, Germany",
            "Sydney, Australia",
            "Singapore, Singapore",
            "Dubai, UAE",
            "Tokyo, Japan",
            "San Francisco, USA",
            "Toronto, Canada",
            "Kuala Lumpur, Malaysia",
            "Seoul, South Korea",
            "Bangkok, Thailand",
            "Madrid, Spain",
            "Lisbon, Portugal",
            "Amsterdam, Netherlands",
            "Zurich, Switzerland",
            "Vienna, Austria"
        });
    }

    // UI: Answer 按钮点击
    public void OnAnswerClicked()
    {
        // 生成选项并显示
        BuildAndShowOptions();
        // 将当前按钮切回第一个选项，便于手柄高亮（若需要）
        if (optionAButton != null)
        {
            GameManager.instance?.SetCurrentButton(optionAButton.gameObject);
        }
    }

    // UI: Quit 按钮点击
    public void OnQuitClicked()
    {
        // 与其他游戏保持一致：返回 Main Menu
        DynamicInputManager.currentGameInputMode = DynamicInputManager.GameInputMode.None;
        if (SceneTransationManager.Instance != null)
        {
            SceneTransationManager.Instance.LoadSceneByName("Main Menu");
        }
    }

    private void BuildAndShowOptions()
    {
        if (OptionPanel == null || optionAButton == null || optionBButton == null)
        {
            Debug.LogError("[WorldTour] OptionPanel 或 Option 按钮未正确绑定");
            return;
        }

        correctAnswer = ResolveCurrentCorrectAnswer();
        if (string.IsNullOrEmpty(correctAnswer))
        {
            // 回退占位，避免空字符串
            correctAnswer = "Unknown, Unknown";
        }

        // 随机决定哪个是正确答案
        correctIndex = Random.Range(0, 2);

        // 准备错误答案（确保与正确答案不同）
        string wrong = PickRandomWrongAnswerExcluding(correctAnswer);
        if (string.IsNullOrEmpty(wrong))
        {
            // 若池子不足或筛选失败，构造一个明显错误的占位
            wrong = "Random City, Random Country";
        }

        // 应用到按钮文本
        if (correctIndex == 0)
        {
            SetButtonText(optionAButton != null ? optionAButton.gameObject : null, correctAnswer);
            SetButtonText(optionBButton != null ? optionBButton.gameObject : null, wrong);
        }
        else
        {
            SetButtonText(optionAButton != null ? optionAButton.gameObject : null, wrong);
            SetButtonText(optionBButton != null ? optionBButton.gameObject : null, correctAnswer);
        }

        OptionPanel.SetActive(true);
    }

    private string ResolveCurrentCorrectAnswer()
    {
        // 优先使用 StreetView 脚本解析得到的城市与国家
        if (streetView != null)
        {
            string city = streetView.currentLocality;
            string country = streetView.currentCountry;
            if (!string.IsNullOrEmpty(city) && !string.IsNullOrEmpty(country))
            {
                return $"{city}, {country}";
            }
        }
        return string.Empty;
    }

    private string PickRandomWrongAnswerExcluding(string exclude)
    {
        if (localCityPool == null || localCityPool.Count == 0) return string.Empty;
        // 尝试随机抽取若干次，避免与正确答案重复（忽略大小写空格）
        for (int i = 0; i < 20; i++)
        {
            int idx = Random.Range(0, localCityPool.Count);
            string pick = localCityPool[idx].Trim();
            if (!string.Equals(pick, exclude?.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                return pick;
            }
        }
        // 仍然失败则线性扫描
        foreach (var s in localCityPool)
        {
            if (!string.Equals(s.Trim(), exclude?.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                return s.Trim();
            }
        }
        return string.Empty;
    }

    private void SetButtonText(GameObject btnObj, string text)
    {
        if (btnObj == null) return;
        // 优先使用 BaseButton.txt
        var baseBtn = btnObj.GetComponent<BaseButton>();
        if (baseBtn != null && baseBtn.txt != null)
        {
            baseBtn.txt.text = text;
            return;
        }
        var tmp = btnObj.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.text = text;
            return;
        }
        var legacy = btnObj.GetComponentInChildren<Text>(true);
        if (legacy != null)
        {
            legacy.text = text;
        }
    }

    public void HandleOptionSelected(int index)
    {
        bool isCorrect = (index == correctIndex);
        if (isCorrect)
        {
            // 正确：进入下一张随机全景，隐藏选项，重置 currentButton
            if (streetView != null)
            {
                streetView.LoadNextRandom();
            }
            OptionPanel?.SetActive(false);
            // 重新将 currentButton 设回 Answer
            if (AnswerButton != null)
            {
                GameManager.instance?.SetCurrentButton(AnswerButton);
            }
        }
        else
        {
            // 错误：暂不实现扣分，只打印日志
            Debug.Log("[WorldTour] Wrong answer chosen (score system TBD)");
        }
    }
}
