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

    /// <summary>Bumped by Colors/Jelly GoNext()/GoLast(); read and reset by RecordAttempt().</summary>
    public static int NavPressCount;
    private int _currentOptionCount;
    private string[] _currentSlotColors = new string[0];
    private float _lastAttemptTimer;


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
        NavPressCount = 0;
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
    protected override string TrackedGameId => XogoGameId.MonsterMash;

    // TEMP DIAGNOSIS ONLY — remove after Mash Flat Awake failure is identified.
    public static string MashAwakeLastMarker = "";
    public static string MashAwakeException = "";
    public static bool MashAwakeCompleted;
    public static bool MashLoadLevelEntered;
    public static bool MashLoadLevelExited;
    public static bool MashAssignSlotsEntered;
    public static bool MashCopyValueEntered;
    public static bool MashSetUpButtonsEntered;
    public static bool MashRecordLevelStartedEntered;
    public static bool MashStartTimerEntered;

    private static void MashMark(string marker)
    {
        MashAwakeLastMarker = marker;
        Debug.Log(marker);
    }

    protected override void Awake()
    {
        MashAwakeCompleted = false;
        MashLoadLevelEntered = false;
        MashLoadLevelExited = false;
        MashAssignSlotsEntered = false;
        MashCopyValueEntered = false;
        MashSetUpButtonsEntered = false;
        MashRecordLevelStartedEntered = false;
        MashStartTimerEntered = false;
        MashAwakeException = "";
        MashMark("MASH_AWAKE_00_ENTER");

        try
        {
            MashMark("MASH_AWAKE_01_BEFORE_BASE");
            base.Awake();
            MashMark("MASH_AWAKE_01_BASE");

            MashMark("MASH_AWAKE_02_INIT_COLOR_MIXES");
            InitializeColorMixes();

            MashMark("MASH_AWAKE_03_INIT_COLOR_MAP");
            InitializeColorToSpriteMap();

            MashMark("MASH_AWAKE_04_FAILURE_COLORS");
            failureColors = new List<string>();

            MashMark("MASH_AWAKE_05_EVENT_SYSTEM");
            Debug.Log(
                "MASH_AWAKE_05_EVENT_SYSTEM detail current="
                + (EventSystem.current != null)
                + " selected="
                + (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
                    ? EventSystem.current.currentSelectedGameObject.name
                    : "null"));

            MashMark("MASH_AWAKE_06_CURRENT_BUTTON");
            GameManager.currentButton = InfoPanel;

            MashMark("MASH_AWAKE_07_CURRENT_ITEM");
            GameManager.currentItem = Slot1.gameObject;

            GameManager gm = GameManager.instance;
            Debug.Log(
                "MASH_AWAKE_GAMEDATA instance="
                + (gm != null)
                + " gameData="
                + (gm != null && gm.gameData != null)
                + " mashData="
                + (gm != null && gm.gameData != null && gm.gameData.MonsterMashData != null)
                + " currentLevel="
                + (gm != null && gm.gameData != null && gm.gameData.MonsterMashData != null
                    ? gm.gameData.MonsterMashData.CurrentLevel.ToString()
                    : "n/a"));

            // LoadLevel must not be gated on BGM. Flat/WebGL threw inside
            // SwitchBackgroundMusic during this Awake chain and aborted before
            // AssignSlots/CopyValue, leaving Dragonbun placeholders.
            MashMark("MASH_AWAKE_10_BEFORE_LOAD_LEVEL");
            LoadLevel(GameManager.instance.gameData.MonsterMashData.CurrentLevel);
            MashMark("MASH_AWAKE_11_AFTER_LOAD_LEVEL");

            Debug.Log("game data level" + GameManager.instance.gameData.MonsterMashData.CurrentLevel);

            MashMark("MASH_AWAKE_08_BEFORE_BGM");
            Debug.Log(
                "MASH_AWAKE_08_BGM_ARGS instance="
                + (GameManager.instance != null)
                + " clip="
                + (backgroundMusic != null ? backgroundMusic.name : "null"));
            GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
            MashMark("MASH_AWAKE_09_AFTER_BGM");

            MashMark("MASH_AWAKE_12_BEFORE_START_TIMER");
            MashStartTimerEntered = true;
            StartTimer();
            ResetAttemptPacing();
            MashMark("MASH_AWAKE_13_AFTER_START_TIMER");
            MashAwakeCompleted = true;
        }
        catch (System.Exception ex)
        {
            MashAwakeException = ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace;
            Debug.LogError("MASH_AWAKE_EXCEPTION last=" + MashAwakeLastMarker + "\n" + MashAwakeException);
            throw;
        }
    }

    protected override void Update()
    {

        if (!checkedFirstSelected)
        {
            if (EventSystem.current.currentSelectedGameObject != null)
            {
                GameManager.currentItem = EventSystem.current.currentSelectedGameObject;
                Debug.Log("Initially selected object: "+EventSystem.current.currentSelectedGameObject.name);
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
        MashCopyValueEntered = true;
        MashMark("MASH_COPYVALUE_ENTER slot=" + (color != null ? color.name : "null")
            + " prefab=" + (colorPrefab != null ? colorPrefab.name : "null")
            + " prefabSprite=" + (colorPrefab != null && colorPrefab.itemSprite != null ? colorPrefab.itemSprite.name : "null"));
        color.itemTag = colorPrefab.itemTag;
        color.itemSprite = colorPrefab.itemSprite;
        color.itemColor = colorPrefab.itemColor;
        color.MonsterColor = colorPrefab.MonsterColor;
        color.MonsterImage = colorPrefab.MonsterImage;
        color.Anim = colorPrefab.Anim;
        color.gameObject.GetComponent<SpriteRenderer>().sprite = color.itemSprite;
        MashMark("MASH_COPYVALUE_EXIT slot=" + color.name);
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
        MashAssignSlotsEntered = true;
        MashMark("MASH_ASSIGNSLOTS_ENTER levelIndex=" + levelIndex
            + " LevelsLen=" + (Levels != null ? Levels.Length : -1)
            + " ColorPrefabListCount=" + (ColorPrefabList != null ? ColorPrefabList.Count : -1));

        if (levelIndex > 3)
        {
            levelIndex = 3;
        }

        MashMark("MASH_ASSIGNSLOTS_BEFORE_LEVEL_LOOKUP clamped=" + levelIndex);
        var color1 = Levels[levelIndex].color1;
        var color2 = Levels[levelIndex].color2;
        var optionCount = Levels[levelIndex].OptionCount;
        _currentOptionCount = optionCount;
        MashMark("MASH_ASSIGNSLOTS_AFTER_LEVEL_LOOKUP color1="
            + (color1 != null ? color1.name : "null")
            + " color2=" + (color2 != null ? color2.name : "null")
            + " optionCount=" + optionCount);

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
        MashMark("MASH_ASSIGNSLOTS_BEFORE_ASSIGN_REQUIRED");
        AssignSlot(shuffledSlots[0], color1);
        AssignSlot(shuffledSlots[1], color2);
        MashMark("MASH_ASSIGNSLOTS_AFTER_ASSIGN_REQUIRED");

        if (optionCount > 2)
        {
            var availableColors = ColorPrefabList.Where(prefab => prefab != color1 && prefab != color2).OrderBy(x => random.Next()).Take(optionCount - 2).ToList();
            MashMark("MASH_ASSIGNSLOTS_BEFORE_ASSIGN_OPTIONS available=" + availableColors.Count);

            for (int i = 2; i < optionCount; i++)
            {
                AssignSlot(shuffledSlots[i], availableColors[i - 2]);
            }
        }

        _currentSlotColors = BuildSlotColorSnapshot();
        MashMark("MASH_ASSIGNSLOTS_EXIT");
    }

    /// <summary>Raw slot-color layout in physical Slot1..Slot4 order ("" for a disabled slot).</summary>
    private string[] BuildSlotColorSnapshot()
    {
        var slots = new[] { Slot1, Slot2, Slot3, Slot4 };
        var colors = new string[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            colors[i] = slots[i] != null && slots[i].enabled ? (slots[i].MonsterColor ?? "") : "";
        }
        return colors;
    }





    public void LoadLevel(int levelIndex) {
        MashLoadLevelEntered = true;
        MashLoadLevelExited = false;
        MashMark("MASH_LOADLEVEL_ENTER levelIndex=" + levelIndex);

        MashMark("MASH_LOADLEVEL_BEFORE_ASSIGNSLOTS");
        AssignSlots(levelIndex);
        MashMark("MASH_LOADLEVEL_AFTER_ASSIGNSLOTS");

        MashMark("MASH_LOADLEVEL_BEFORE_SETUPBUTTONS ColorsParent="
            + (ColorsParent != null ? ColorsParent.name : "null"));
        MashSetUpButtonsEntered = true;
        ColorsParent.GetComponent<SetupButtons>().SetUpButtons();
        MashMark("MASH_LOADLEVEL_AFTER_SETUPBUTTONS");

        if (levelIndex == 0) {
            Debug.Log("CurrentLevelIndex is 0,set targetboard to inactive");
            currentLevel = Levels[0];
            targetBoard.SetActive(false);
            TargetMonster.GetComponent<SpriteRenderer>().sprite = currentLevel.levelSprite;
            targetResultColor = currentLevel.levelTargetColor;
            targetResultNumber = currentLevel.levelTargetNumber;
            MashMark("MASH_LOADLEVEL_BEFORE_RECORD_STARTED_TUTORIAL");
            MashRecordLevelStartedEntered = true;
            RecordLevelStarted();
            MashMark("MASH_LOADLEVEL_AFTER_RECORD_STARTED_TUTORIAL");
            MashLoadLevelExited = true;
            MashMark("MASH_LOADLEVEL_EXIT tutorial");
            return;
        }
        if (levelIndex > Levels.Length-1) {
            MashMark("MASH_LOADLEVEL_RECURSE_TO_1 levelsLen=" + Levels.Length);
            LoadLevel(1);
            return;
        }
        MashMark("MASH_LOADLEVEL_BEFORE_APPLY_TARGET");
        currentLevel = Levels[levelIndex];
        Debug.Log("CurrentLevelIndex:" + levelIndex+"activate targetvoard");
        targetBoard.SetActive(true);
            TargetMonster.GetComponent<SpriteRenderer>().sprite = currentLevel.levelSprite;
            targetResultColor = currentLevel.levelTargetColor;
            targetResultNumber = currentLevel.levelTargetNumber;
        MashMark("MASH_LOADLEVEL_AFTER_APPLY_TARGET target=" + targetResultColor);
        MashMark("MASH_LOADLEVEL_BEFORE_RECORD_STARTED");
        MashRecordLevelStartedEntered = true;
        RecordLevelStarted();
        MashMark("MASH_LOADLEVEL_AFTER_RECORD_STARTED");
        MashLoadLevelExited = true;
        MashMark("MASH_LOADLEVEL_EXIT level=" + levelIndex);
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
            Attempt++;
            RecordAttempt(isMatch: true);
            RecordLevelCompleted(isTutorial: true, xogoldAwarded: 0);
            GoNextLevel();
            Debug.Log("Tutorial Level Finished");
            return;
        }
        if (currentResultColor == targetResultColor && currentResultNumber == targetResultNumber)
        {
            Attempt++;
            RecordAttempt(isMatch: true);
            checkmark.SetActive(true);
            GameManager.instance.UpdateCurrency(10, XogoldChangeReason.MonsterMashLevelComplete);
            GameManager.instance.gameData.MonsterMashData.CurrentLevel = currentLevel.levelIndex + 1;
            failureColors = new List<string>();
            RecordLevelCompleted(isTutorial: false, xogoldAwarded: 10);
            checkmark.GetComponent<Animator>().Play("checkMark");
            ShowFinishPanel();
        }
        else {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().PotionUsed();
            Attempt++;
            RecordAttempt(isMatch: false);
            Debug.Log("currentResultColor:" + currentResultColor);
            failureColors.Add(currentResultColor);
            return;
        }

    }

    private void RecordLevelStarted()
    {
        int level = currentLevel != null ? currentLevel.levelIndex : 0;
        GameplayAnalytics.LevelStarted(XogoGameId.MonsterMash, level, new MashLevelStartedPayload
        {
            isTutorial = level == 0,
            targetColor = targetResultColor ?? "",
            targetNumber = targetResultNumber,
            optionCount = _currentOptionCount,
            slotColors = _currentSlotColors ?? new string[0]
        });
    }

    private void RecordLevelCompleted(bool isTutorial, int xogoldAwarded)
    {
        string[] colors = failureColors != null ? failureColors.ToArray() : new string[0];
        GameplayAnalytics.LevelCompleted(XogoGameId.MonsterMash, currentLevel.levelIndex, new MashLevelCompletedPayload
        {
            durationSec = Timer,
            attempts = Attempt,
            failedMixCount = colors.Length,
            failedMixColors = colors,
            xogoldAwarded = xogoldAwarded,
            isTutorial = isTutorial,
            targetColor = targetResultColor ?? "",
            targetNumber = targetResultNumber,
            finalResultColor = currentResultColor ?? ""
        });
    }

    /// <summary>Call alongside every StartTimer() so attempt pacing/nav counts start from zero per level.</summary>
    private void ResetAttemptPacing()
    {
        _lastAttemptTimer = 0f;
        NavPressCount = 0;
    }

    /// <summary>Raw record of one mix resolution (success or failure), fired every CheckLevelFinished call.</summary>
    private void RecordAttempt(bool isMatch)
    {
        float elapsedSinceLastAttempt = Timer - _lastAttemptTimer;
        _lastAttemptTimer = Timer;
        int navPresses = NavPressCount;
        NavPressCount = 0;

        GameplayAnalytics.MashAttempt(currentLevel != null ? currentLevel.levelIndex : 0, new MashAttemptPayload
        {
            attemptIndex = Attempt,
            firstColor = firstColor ?? "",
            secondColor = secondColor ?? "",
            resultColor = currentResultColor ?? "",
            resultNumber = currentResultNumber,
            targetColor = targetResultColor ?? "",
            targetNumber = targetResultNumber,
            isMatch = isMatch,
            elapsedSinceLevelStartSec = Timer,
            elapsedSinceLastAttemptSec = elapsedSinceLastAttempt,
            navPressesSinceLastAttempt = navPresses
        });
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
        int minutes = Mathf.FloorToInt(totalSeconds / 60); // Calculate minutes
        int seconds = Mathf.FloorToInt(totalSeconds % 60); // Calculate the remaining seconds
        return $"{minutes:D2}:{seconds:D2}"; // Format as MM:SS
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
        ResetAttemptPacing();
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
        ResetAttemptPacing();
    }
    public override void QuitToMainMenu() => QuitGame();

    public void QuitGame() {
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
        currentGameInputMode = GameInputMode.None;

    }
}
