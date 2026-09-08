using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening.Core.Easing;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;
using static InputProfile;

public class PotGameManager : MiniGameSession<PotGameManager>
{

    public GameObject InfoPanel;
    public GameObject targetBoard,TargetMonster,checkmark,ColorsParent;
    public GameObject FinishPanel;
    public TextMeshProUGUI TimerText, AttemptsText, RewardText, XogoldText;
    public GameObject MixElement1, MixElement2, MixResult;
    public Animator potAnim;
    public FadeScreenManager fadeScreen;
    bool checkedFirstSelected = false;
    public static bool isFirstInPot;
    public static bool isSecondInPot;
    public static string firstColor,secondColor;
    public Colors Slot1, Slot2, Slot3, Slot4;
    public List<Colors> ColorPrefabList;
    public Potion currentPotion;
    public Jelly currentJelly;
    public Pot pot;
    public Book book;
    public Sprite[] potionSprites;
    public Sprite[] jellySprites;
    public Sprite MixDefaultSprite;
    public Sprite jellyBufferSprite;
  
    public Color jellyBufferColor;
    public Color[] pcolor; 
    public AudioClip[] jellyClips;
    public AudioClip jellyBufferClip;
    public AudioClip backgroundMusic;
    public MonsterMashLevel[] Levels;

    private MonsterMashLevel currentLevel;
    private int Attempt = 0;
    private List<string> failureColors;


    public static bool isFreeStyle = false;
    public string currentResultColor = "";
    public int currentResultNumber = 0;
    public string targetResultColor = "";
    public int targetResultNumber = 0;
    Dictionary<(string, string), string> colorMixes = new Dictionary<(string, string), string>();
   
    private Dictionary<string, int> colorToIndex = new Dictionary<string, int>();
    public LineChartDrawer chartDrawer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        isFirstInPot = false;
        isSecondInPot = false;
        firstColor = null;
        secondColor = null;
        isFreeStyle = false;
    }

    void InitializeColorToSpriteMap()
    {

        colorToIndex.Add("Orange",1);
        colorToIndex.Add("Purple", 2);
        colorToIndex.Add("Green", 3);
        colorToIndex.Add("Pink", 4);
        colorToIndex.Add("Light Blue", 5);
        colorToIndex.Add("Light Yellow", 6);
        colorToIndex.Add("Dark Red", 7);
        colorToIndex.Add("Dark Blue",8);
        colorToIndex.Add("Dark Yellow", 9);
        colorToIndex.Add("Grey", 10);
    }

   
    int GetIndexByColor(string color)
    {
        if (colorToIndex.TryGetValue(color, out var index))
        {
            return index;
        }
        else
        {
           
            return 0; 
        }
    }

    void InitializeColorMixes()
    {
        colorMixes.Clear(); 

        
        colorMixes.Add(("Red", "Yellow"), "Orange"); 
        colorMixes.Add(("Blue", "Red"), "Purple");  
        colorMixes.Add(("Blue", "Yellow"), "Green"); 

     
        colorMixes.Add(("Red", "White"), "Pink");
        colorMixes.Add(("Blue", "White"), "Light Blue");
        colorMixes.Add(("White", "Yellow"), "Light Yellow"); 

     
        colorMixes.Add(("Black", "Red"), "Dark Red"); 
        colorMixes.Add(("Black", "Blue"), "Dark Blue"); 
        colorMixes.Add(("Black", "Yellow"), "Dark Yellow");
        colorMixes.Add(("Black", "White"), "Grey");


    }
    public string MixColors(string color1, string color2)
    {
        var colors = new List<string> { color1, color2 };
        colors.Sort();
        var key = (colors[0], colors[1]);
        if (!colorMixes.TryGetValue(key, out string result))
        {
            Debug.LogWarning($"No mix recipe for {colors[0]} + {colors[1]}.");
            return "";
        }

        int index = GetIndexByColor(result);
        if (index <= 0)
        {
            return result;
        }

        currentPotion.currentColor = pcolor[index - 1];
        currentPotion.currentSprite = potionSprites[index - 1];
        jellyBufferSprite = jellySprites[index];
        currentPotion.GetComponent<SpriteRenderer>().sprite = potionSprites[index - 1];
        jellyBufferColor = pcolor[index - 1];
        return result;
    }
    protected override float? SceneOffsetScale => GameManager.MonsterMashOS;
    protected override GameInputMode StartingInputMode => GameInputMode.Regular;

    protected override void Awake()
    {
        base.Awake();

        InitializeColorMixes();
        InitializeColorToSpriteMap();
        failureColors = new List<string>();
        Debug.Log(EventSystem.current.currentSelectedGameObject);
        GameManager.currentButton = InfoPanel;
        GameManager.currentItem = Slot1.gameObject;
        GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
        LoadLevel(GameManager.instance.gameData.MonsterMashData.CurrentLevel);
        Debug.Log("game data level" + GameManager.instance.gameData.MonsterMashData.CurrentLevel);
        StartTimer();
    }

    protected override void Update()
    {

        if (!checkedFirstSelected)
        {
            if (EventSystem.current.currentSelectedGameObject != null)
            {
                GameManager.currentItem = EventSystem.current.currentSelectedGameObject;
                Debug.Log("初始选择物体"+EventSystem.current.currentSelectedGameObject.name);
            }
            else 
            {
                Debug.Log("NOT DEFINE");
            }
            
            checkedFirstSelected = true;
        }

        base.Update();
    }

    private void CopyValue(Colors color,Colors colorPrefab) {
        color.itemTag = colorPrefab.itemTag;
        color.itemSprite = colorPrefab.itemSprite;
        color.itemColor = colorPrefab.itemColor;
        color.MonsterColor = colorPrefab.MonsterColor;
        color.MonsterImage = colorPrefab.MonsterImage;
        color.Anim = colorPrefab.Anim;
        color.gameObject.GetComponent<SpriteRenderer>().sprite = color.itemSprite;
    }
    private void AssignSlot(Colors slot, Colors slotPrefab)
    {
        if (slotPrefab == null)
        {
            slot.GetComponent<SpriteRenderer>().enabled = false;
            slot.GetComponent<GameItems>().enabled = false;
            slot.enabled = false;
        }
        else
        {
            slot.GetComponent<SpriteRenderer>().enabled = true;
            slot.GetComponent<GameItems>().enabled = true;
            slot.enabled = true;

            CopyValue(slot, slotPrefab);
        }
    }

    private void AssignSlots(int levelIndex)
    {
        if (levelIndex > 3)
        {
            levelIndex = 3;
        }

       
        var color1 = Levels[levelIndex].color1;
        var color2 = Levels[levelIndex].color2;
        var optionCount = Levels[levelIndex].OptionCount;

      
        var slots = new List<Colors> { Slot1, Slot2, Slot3, Slot4 };

     
        if (optionCount < 4)
        {
            for (int i = optionCount; i < slots.Count; i++)
            {
                AssignSlot(slots[i], null);
            }
            slots = slots.Take(optionCount).ToList();
        }

        var random = new System.Random();

      
        var shuffledSlots = slots.OrderBy(x => random.Next()).ToList();
        AssignSlot(shuffledSlots[0], color1);
        AssignSlot(shuffledSlots[1], color2);

    
        if (optionCount > 2)
        {
            var availableColors = ColorPrefabList.Where(prefab => prefab != color1 && prefab != color2).OrderBy(x => random.Next()).Take(optionCount - 2).ToList();

            for (int i = 2; i < optionCount; i++)
            {
                AssignSlot(shuffledSlots[i], availableColors[i - 2]);
            }
        }
    }





    public void LoadLevel(int levelIndex) {

        AssignSlots(levelIndex);
        ColorsParent.GetComponent<SetupButtons>().SetUpButtons();
        if (levelIndex == 0) {
            Debug.Log("CurrentLevelIndex is 0,set targetboard to inactive");
            currentLevel = Levels[0];
            targetBoard.SetActive(false);
            TargetMonster.GetComponent<SpriteRenderer>().sprite = currentLevel.levelSprite;
            targetResultColor = currentLevel.levelTargetColor;
            targetResultNumber = currentLevel.levelTargetNumber;
            return;
        }
        if (levelIndex > Levels.Length-1) {
            LoadLevel(1);
            return;
        }
        currentLevel = Levels[levelIndex];
        Debug.Log("CurrentLevelIndex:" + levelIndex+"activate targetvoard");
        targetBoard.SetActive(true);
            TargetMonster.GetComponent<SpriteRenderer>().sprite = currentLevel.levelSprite;
            targetResultColor = currentLevel.levelTargetColor;
            targetResultNumber = currentLevel.levelTargetNumber;
    }
    public void MixedInPot() {
        currentResultColor = MixColors(firstColor, secondColor);
        potAnim.Play("Dark Green");
        
        GameManager.currentItem = pot.gameObject;
        pot.Pointer.SetActive(true);
        
    }
    public void CheckLevelFinished() {
        if (currentLevel.levelIndex == 0)
        {
            GoNextLevel();
            Debug.Log("Tutorial Level Finished");
            return;
        }
        if (currentResultColor == targetResultColor && currentResultNumber == targetResultNumber)
        {
            Attempt++;
            checkmark.SetActive(true);
            var levelData = GameManager.instance.gameData.MonsterMashData.GetLevelData(currentLevel.levelIndex);
            levelData.SessionRecords.Add(new MonsterMashSessionRecord(Timer, Attempt,failureColors));
            SessionLogger.LogSession(new Dictionary<string, object>
            {
                { "game", "MonsterMash" },
                { "level", currentLevel.levelIndex },
                { "reactionTime", Timer },
                { "attempts", Attempt },
                { "failureColors", failureColors },
                { "accuracy", SessionLogger.Accuracy(Attempt - failureColors.Count, Attempt) }
            });
            checkmark.GetComponent<Animator>().Play("checkMark");
            GameManager.instance.UpdateCurrency(10);
            GameManager.instance.gameData.MonsterMashData.CurrentLevel=currentLevel.levelIndex+1;
            failureColors.Clear();
            ShowFinishPanel();
        }
        else {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().PotionUsed();
            Attempt++;
            Debug.Log("currentResultColor:" + currentResultColor);
            failureColors.Add(currentResultColor);
            return;
        }

    }
    public void ResetPotGame()
    {
       
        
        isFirstInPot = false;
        isSecondInPot = false;
        GameManager.currentItem = Slot1.gameObject;
        Slot1.Pointer.SetActive(true);
        GameManager.currentButton.GetComponent<InfoPanelUpdate>().GameReset();
        Narration.SpeakCurrentButton();
        checkmark.SetActive(false);
        currentResultColor = "";
        Slot1.ResetColor();
        Slot2.ResetColor();
        Slot3.ResetColor();
        Slot4.ResetColor();
        ColorsParent.GetComponent<SetupButtons>().SetUpButtons();
        currentJelly.ReSetJelly();
        MixResult.GetComponent<Image>().sprite = MixDefaultSprite;
        MixElement1.GetComponent<Image>().sprite = MixDefaultSprite;
        MixElement2.GetComponent<Image>().sprite = MixDefaultSprite;
        InfoPanel.GetComponent<InfoPanelUpdate>().UpdateTitle();


    }
    public void ShowFinishPanel() {
        StopTimer();
       
        TimerText.text = XogoCopy.Format(XogoCopy.Key.MashTime, FormatTime(Timer));
        Timer = 0;
        AttemptsText.text = XogoCopy.Format(XogoCopy.Key.MashAttempts, Attempt);
        Attempt = 0;
        RewardText.text = XogoCopy.Format(XogoCopy.Key.MashReward, 10);
        XogoldText.text = XogoCopy.Format(XogoCopy.Key.MashXogold, GameManager.instance.CurrentUserXogold);
        FinishPanel.SetActive(true);
        var levelData = GameManager.instance.gameData.MonsterMashData.GetLevelData(currentLevel.levelIndex);
        var attemptDataList = MonsterMashDataProcessor.CalculateMonsterMashAttemptData(levelData.SessionRecords);
        // chartDrawer.DrawChart("CompletionTime", attemptDataList, dp => dp.CompletionTime);
        // chartDrawer.DrawChart("Accuracy", attemptDataList, dp => dp.Accuracy);

        currentGameInputMode = GameInputMode.None;
        GameObject next = FinishPanel != null ? GameObject.Find("Next Level") : null;
        if (next == null && FinishPanel != null)
        {
            Transform found = FinishPanel.transform.Find("Next Level");
            next = found != null ? found.gameObject : null;
        }
        if (next != null)
        {
            GameManager.currentButton = next;
            var ui = next.GetComponent<UIButton>();
            if (ui != null)
            {
                ui.Highlighted();
            }
        }
    }
    public string FormatTime(float totalSeconds)
    {
        int minutes = Mathf.FloorToInt(totalSeconds / 60); // 计算分钟
        int seconds = Mathf.FloorToInt(totalSeconds % 60); // 计算剩余秒数
        return $"{minutes:D2}:{seconds:D2}"; // 格式化为 MM:SS
    }


    public void GoNextLevel() {
        GameManager.currentButton.GetComponent<UIButton>().DeHighlighted();
        FinishPanel.SetActive(false);
        currentGameInputMode = GameInputMode.Regular;
        GameManager.currentButton = InfoPanel;
        StartCoroutine(MonsterMashGoNextLevel());

    }

    public void ReplayLevel()
    {
        GameManager.currentButton.GetComponent<UIButton>().DeHighlighted();
        FinishPanel.SetActive(false);
        currentGameInputMode = GameInputMode.Regular;
        GameManager.currentButton = InfoPanel;
        StartCoroutine(MonsterMashGoLevel(currentLevel.levelIndex));

    }
    IEnumerator MonsterMashGoNextLevel()
    {
        
        yield return new WaitForSeconds(1.5f);
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        ResetPotGame();
        LoadLevel(currentLevel.levelIndex + 1);
        GameManager.instance.gameData.MonsterMashData.CurrentLevel = currentLevel.levelIndex;
        GameManager.instance.SaveGameData();
        Debug.Log("Go Next level");
        fadeScreen.FadeIn();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        StartTimer();
    }

    IEnumerator MonsterMashGoLevel(int levelIndex)
    {

        yield return new WaitForSeconds(1.5f);
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        ResetPotGame();
        LoadLevel(levelIndex);
        GameManager.instance.gameData.MonsterMashData.CurrentLevel = currentLevel.levelIndex;
        GameManager.instance.SaveGameData();
        Debug.Log($"Go level {levelIndex}");
        fadeScreen.FadeIn();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        StartTimer();
    }
    public void QuitGame() {
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
        currentGameInputMode = GameInputMode.None;

    }
}
