using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static InputProfile;

public class FlowerGameManager : MiniGameSession<FlowerGameManager>
{
    private const string NextLevelButtonName = "NextLevel";

    public GameObject InfoPanel, FinishPanel,LevelPanels;
    public GameObject Cloud;
    public AudioClip BackgroundMusic;
    [Tooltip("Word art shown on the NextLevel button while the level is paused.")]
    public Sprite ContinueSprite;
    public DynamicTutorialManager PanelText;
    public FlowerLevel[] levels;
    public GameObject[] currentLevelFlowers; 
    public int currentLevelIndex = 0;
    public List<StandUpAnimation> animatables;
    private int Attempts;
    private int rainHits, rainRepeatHits, rainMisses, rainFrogHits;
    private int cloudToggles;
    private bool levelInProgress;
    private string leaveReason = LevelLeaveReason.LeftScene;
    private float pausedAt;
    private bool completionPending;
    private bool isPaused;
    private Sprite nextLevelSprite;
    private string nextLevelTag;

    protected override float? SceneOffsetScale => GameManager.CloudyGardenOS;
    protected override GameInputMode StartingInputMode => GameInputMode.Regular;
    protected override string TrackedGameId => XogoGameId.CloudyGarden;

    protected override void Awake()
    {
        base.Awake();

        GameManager.currentButton = InfoPanel;
        GameManager.currentItem = Cloud;
        if (GameManager.instance != null && BackgroundMusic != null)
        {
            GameManager.instance.SwitchBackgroundMusic(BackgroundMusic, 2f);
        }

        if (PanelText != null)
        {
            PanelText.UpdateTutorialText();
        }

        int saved = gameData != null && gameData.CloudyGardenData != null
            ? gameData.CloudyGardenData.CurrentLevel
            : 0;
        currentLevelIndex = ClampLevelIndex(saved);

        // Finish / level menus start active in the scene for VR gaze wiring.
        // Hide them before the first frame so Flat (and a failed LoadLevel) never
        // leave the player stuck in the pause UI.
        HidePauseMenus();

        // Flat: no frog/gaze pause — idle timeout opens the Finish menu instead.
        if (XogoShell.IsFlat && GetComponent<GardenFlatIdleMenu>() == null)
        {
            gameObject.AddComponent<GardenFlatIdleMenu>();
        }

        GameplayAnalytics.WillLeaveScene += OnWillLeaveScene;
    }

    protected override void OnDestroy()
    {
        GameplayAnalytics.WillLeaveScene -= OnWillLeaveScene;
        base.OnDestroy();
    }

    private void OnWillLeaveScene()
    {
        AbandonLevelIfInProgress(leaveReason);
    }

    private void AbandonLevelIfInProgress(string reason)
    {
        if (!levelInProgress)
        {
            return;
        }

        levelInProgress = false;
        GameplayAnalytics.LevelAbandoned(XogoGameId.CloudyGarden, currentLevelIndex, new GardenLevelAbandonedPayload
        {
            reason = reason,
            durationSec = Timer,
            attempts = Attempts,
            rainHits = rainHits,
            rainRepeatHits = rainRepeatHits,
            rainMisses = rainMisses,
            rainFrogHits = rainFrogHits,
            flowersInLevel = currentLevelFlowers != null ? currentLevelFlowers.Length : 0,
            flowersWatered = CountWateredFlowers()
        });
    }

    private int CountWateredFlowers()
    {
        int watered = 0;
        if (currentLevelFlowers == null)
        {
            return watered;
        }

        foreach (GameObject flower in currentLevelFlowers)
        {
            Flower flowerScript = flower != null ? flower.GetComponentInChildren<Flower>() : null;
            if (flowerScript != null && flowerScript.isWatered)
            {
                watered++;
            }
        }
        return watered;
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
        if (currentLevelFlowers == null || currentLevelFlowers.Length == 0)
        {
            return false;
        }

        foreach (GameObject flower in currentLevelFlowers)
        {
            if (flower == null)
            {
                return false;
            }

            Flower flowerScript = flower.GetComponentInChildren<Flower>();
            if (flowerScript == null || !flowerScript.isWatered)
            {
                return false;
            }
        }
        return true;
    }
    public void CheckForCompletion()
    {
        if (completionPending || !AllFlowersBloomed())
        {
            return;
        }

        completionPending = true;
        levelInProgress = false;
        StopTimer();
        StartCoroutine(ShowCompletionPanelAfterDelay(3f));
    }

    private IEnumerator ShowCompletionPanelAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ShowCompletionPanel(); 
    }
    public void ShowCompletionPanel()
    {
        completionPending = false;
        OpenFinishMenu(NextLevelButtonName);

        // Recorded regardless of where the player is looking. This used to sit inside
        // the recenter-override branch below, so finishing a level while facing the
        // game logged nothing at all.
        int flowersInLevel = currentLevelFlowers != null ? currentLevelFlowers.Length : 0;
        int watered = CountWateredFlowers();

        if (GameplayAnalytics.CurrentSave != null)
        {
            GameplayAnalytics.CurrentSave.games.cloudyGarden.MarkCompleted(currentLevelIndex);
        }

        GameplayAnalytics.LevelCompleted(XogoGameId.CloudyGarden, currentLevelIndex, new GardenLevelCompletedPayload
        {
            durationSec = Timer,
            attempts = Attempts,
            rainHits = rainHits,
            rainRepeatHits = rainRepeatHits,
            rainMisses = rainMisses,
            rainFrogHits = rainFrogHits,
            flowersInLevel = flowersInLevel,
            flowersWatered = watered
        });
    }

    /// <summary>
    /// Flat idle timeout: Flat has no frog/gaze pause, so this is its way into the
    /// menu. The level stays as it was: the NextLevel button becomes Continue, which
    /// also means an unfinished level cannot be skipped.
    /// </summary>
    public void PauseFromIdle()
    {
        if (!CanOpenIdleMenu())
        {
            return;
        }

        isPaused = true;
        pausedAt = Time.unscaledTime;
        GardenFlatIdleMenu idleMenu = GetComponent<GardenFlatIdleMenu>();
        GameplayAnalytics.RecordEvent(GameplayEventType.LevelPaused, XogoGameId.CloudyGarden, currentLevelIndex, new LevelPausedPayload
        {
            reason = "idle",
            levelElapsedSec = Timer,
            idleSec = idleMenu != null ? idleMenu.idleSeconds : 0f
        });
        PauseTimer();
        Cloud.GetComponent<CloudMovement>().SetFrozen(true);
        ShowContinueOnNextLevelButton();
        OpenFinishMenu(NextLevelButtonName);
        Narration.SpeakCurrentButton();
    }

    private void ResumeFromPause()
    {
        GameplayAnalytics.RecordEvent(GameplayEventType.LevelResumed, XogoGameId.CloudyGarden, currentLevelIndex, new LevelResumedPayload
        {
            levelElapsedSec = Timer,
            pausedSec = Time.unscaledTime - pausedAt
        });
        isPaused = false;
        DeselectMenuButton();
        RestoreNextLevelButton();
        HidePauseMenus();
        EnterGameplayInput();
        Cloud.GetComponent<CloudMovement>().SetFrozen(false);
        ResumeTimer();
        GardenFlatIdleMenu idleMenu = GetComponent<GardenFlatIdleMenu>();
        if (idleMenu != null)
        {
            idleMenu.ResetForNewLevel();
        }
    }

    private void ShowContinueOnNextLevelButton()
    {
        Transform button = FinishPanel != null ? FinishPanel.transform.Find(NextLevelButtonName) : null;
        if (button == null || ContinueSprite == null)
        {
            Debug.LogError($"{nameof(FlowerGameManager)}: the pause menu needs a {NextLevelButtonName} button and {nameof(ContinueSprite)}.", this);
            return;
        }

        Image image = button.GetComponent<Image>();
        BaseButton baseButton = button.GetComponent<BaseButton>();
        nextLevelSprite = image.sprite;
        nextLevelTag = baseButton.tag;
        image.sprite = XogoLocalizedSprite.Resolve(ContinueSprite);
        baseButton.tag = XogoCopy.Get("common.continue");
    }

    private void RestoreNextLevelButton()
    {
        if (nextLevelSprite == null)
        {
            return;
        }

        Transform button = FinishPanel.transform.Find(NextLevelButtonName);
        button.GetComponent<Image>().sprite = nextLevelSprite;
        button.GetComponent<BaseButton>().tag = nextLevelTag;
        nextLevelSprite = null;
    }

    /// <summary>Clears the highlight so the next menu opens with only its focus enlarged.</summary>
    private void DeselectMenuButton()
    {
        GameObject current = GameManager.currentButton;
        if (current == null || current == InfoPanel)
        {
            return;
        }

        BaseButton button = current.GetComponent<BaseButton>();
        if (button != null)
        {
            button.DeHighlighted();
        }
    }

    /// <summary>
    /// While the cloud is being played, Select makes rain and Next starts or
    /// stops the cloud (Last does nothing), so the app names them that way.
    /// Menus fall back to the usual Last, Next, Select.
    /// </summary>
    public override List<RemoteControl> RemoteControls()
    {
        if (currentGameInputMode != GameInputMode.Regular)
        {
            return null;
        }

        return new List<RemoteControl>
        {
            new RemoteControl("Next", "Start/Pause Cloud"),
            new RemoteControl("Select", "Rain"),
        };
    }

    public bool CanOpenIdleMenu()
    {
        if (!XogoShell.IsFlat)
        {
            return false;
        }

        if (currentGameInputMode != GameInputMode.Regular)
        {
            return false;
        }

        if (FinishPanel != null && FinishPanel.activeInHierarchy)
        {
            return false;
        }

        if (LevelPanels != null && LevelPanels.activeInHierarchy)
        {
            return false;
        }

        if (completionPending)
        {
            return false;
        }

        return true;
    }

    private void OpenFinishMenu(string focusButton)
    {
        if (FinishPanel != null)
        {
            FinishPanel.SetActive(true);
        }

        currentGameInputMode = GameInputMode.None;
        FocusCompletionButton(FinishPanel, focusButton);

        if (GameManager.instance != null && GameManager.instance.checkRecenterOverrideInput()
            && LookAtObjectToShowUI.Instance != null)
        {
            LookAtObjectToShowUI.Instance.HideText();
            LookAtObjectToShowUI.Instance.shouldShowPanel = false;
        }
    }
    public void LoadLevel(int levelIndex)
    {
        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("[FlowerGameManager] No levels configured.");
            HidePauseMenus();
            currentGameInputMode = GameInputMode.Regular;
            return;
        }

        levelIndex = ClampLevelIndex(levelIndex);
        completionPending = false;
        isPaused = false;
        DeselectMenuButton();
        RestoreNextLevelButton();
        HidePauseMenus();
        ClearRain();
        GetComponent<GardenFlatIdleMenu>()?.ResetForNewLevel();

        currentLevelIndex = levelIndex;
        GameObject flowersLevelgameObject = levels[levelIndex].flowersLevelgameObject;
        currentLevelFlowers = new GameObject[flowersLevelgameObject.transform.childCount];
        if (gameData != null && gameData.CloudyGardenData != null)
        {
            gameData.CloudyGardenData.CurrentLevel = levelIndex;
        }

        if (GameManager.instance != null)
        {
            GameManager.instance.SaveGameData();
        }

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
                Debug.Log("Flower not found");
            }
        }

        EnterGameplayInput();
        Cloud.GetComponent<CloudMovement>().UpdateCloudMove();
        if (PanelText != null)
        {
            PanelText.UpdateTutorialText();
        }

        StartTimer();
        RenderSettings.skybox = levels[levelIndex].skyboxMaterial;
        ResetAllAnimatables();
        DynamicGI.UpdateEnvironment();
        Attempts = 0;
        rainHits = 0;
        rainRepeatHits = 0;
        rainMisses = 0;
        rainFrogHits = 0;
        cloudToggles = 0;
        levelInProgress = true;
        RecordLevelStarted();
    }

    private void EnterGameplayInput()
    {
        if (GameManager.instance != null && GameManager.instance.checkRecenterOverrideInput())
        {
            GameManager.RecenterButtonBuffers.Clear();
            GameManager.RecenterButtonBuffers.Add(InfoPanel);
            GameManager.bufferedGameInputMode = GameInputMode.Regular;
        }
        else {
            GameManager.currentButton = InfoPanel;
            currentGameInputMode = GameInputMode.Regular;
        }
    }

    private int ClampLevelIndex(int levelIndex)
    {
        if (levels == null || levels.Length == 0)
        {
            return 0;
        }

        if (levelIndex < 0 || levelIndex >= levels.Length)
        {
            return 0;
        }

        return levelIndex;
    }

    private void HidePauseMenus()
    {
        if (FinishPanel != null)
        {
            FinishPanel.SetActive(false);
            UIContainer finishContainer = FinishPanel.GetComponent<UIContainer>();
            if (finishContainer != null)
            {
                finishContainer.alpha = 1;
            }
        }

        if (LevelPanels != null)
        {
            UIContainer levelContainer = LevelPanels.GetComponent<UIContainer>();
            if (levelContainer != null)
            {
                levelContainer.alpha = 0;
            }
            LevelPanels.SetActive(false);
        }

        if (LookAtObjectToShowUI.Instance != null)
        {
            LookAtObjectToShowUI.Instance.HideImmediate();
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
        AbandonLevelIfInProgress(LevelLeaveReason.NextLevel);
        int nextLevelIndex = (currentLevelIndex + 1) % levels.Length; 
        LoadLevel(nextLevelIndex);
        ResetFlowers(levels[currentLevelIndex].flowersLevelgameObject);
    }
    public void RestartLevel()
    {
        AbandonLevelIfInProgress(LevelLeaveReason.Replay);
        LoadLevel(currentLevelIndex);
       ResetFlowers(levels[currentLevelIndex].flowersLevelgameObject);
    }
    public void GoLevel(int index)
    {
        AbandonLevelIfInProgress(LevelLeaveReason.LevelSelect);
        LoadLevel(index);
        ResetFlowers(levels[currentLevelIndex].flowersLevelgameObject);
    }
    public void GoToNextLevel()
    {
        // While paused this button reads Continue (see PauseFromIdle).
        if (isPaused)
        {
            ResumeFromPause();
            return;
        }

        SceneTransationManager transition = SceneTransationManager.Instance != null
            ? SceneTransationManager.Instance
            : SceneTransationManager.Ensure();
        StartCoroutine(transition.TransitionWithFade(() => NextLevel()));
    }
    public void GoRestartLevel()
    {
        StartCoroutine(SceneTransationManager.Instance.TransitionWithFade(() => RestartLevel()));
    }
    public void GoToLevel(int index)
    {
        StartCoroutine(SceneTransationManager.Instance.TransitionWithFade(() => GoLevel(index)));
    }
    public override void QuitToMainMenu() => QuitFlowerGame();

    public void QuitFlowerGame()
    {
        leaveReason = LevelLeaveReason.Quit;
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
    }

    /// <summary>
    /// Counts a new shower, or refuses it once the level is finished: rain during
    /// the wait for the finish menu is not part of the player's performance.
    /// </summary>
    public bool TryStartRain(out int attemptIndex, out float startedAtSec)
    {
        attemptIndex = Attempts;
        startedAtSec = Timer;
        if (completionPending)
        {
            return false;
        }

        Attempts++;
        return true;
    }

    public void RecordRainResult(RainResult result, RainShot shot, float landX)
    {
        FindNearestFlower(landX, false, out int nearest, out float nearestOffset);
        FindNearestFlower(landX, true, out int nearestUnwatered, out float unwateredOffset);
        GameplayAnalytics.RecordEvent(GameplayEventType.GardenRainAttempt, XogoGameId.CloudyGarden, currentLevelIndex, new GardenRainAttemptPayload
        {
            attemptIndex = shot.attemptIndex,
            startedAtSec = shot.startedAtSec,
            landedAtSec = Timer,
            cloudMoving = shot.cloudMoving,
            startCloudX = shot.startCloudX,
            landX = landX,
            result = result.ToString(),
            nearestFlowerIndex = nearest,
            nearestFlowerOffsetX = nearestOffset,
            nearestUnwateredFlowerIndex = nearestUnwatered,
            nearestUnwateredFlowerOffsetX = unwateredOffset,
            flowersWatered = CountWateredFlowers()
        });

        switch (result)
        {
            case RainResult.Hit:
                rainHits++;
                break;
            case RainResult.RepeatHit:
                rainRepeatHits++;
                break;
            case RainResult.Miss:
                rainMisses++;
                break;
            case RainResult.FrogHit:
                rainFrogHits++;
                break;
        }
    }

    public void RecordCloudToggle(bool moving, float cloudX)
    {
        FindNearestFlower(cloudX, true, out int nearestUnwatered, out float unwateredOffset);
        GameplayAnalytics.RecordEvent(GameplayEventType.GardenCloudToggle, XogoGameId.CloudyGarden, currentLevelIndex, new GardenCloudTogglePayload
        {
            toggleIndex = cloudToggles++,
            levelElapsedSec = Timer,
            moving = moving,
            cloudX = cloudX,
            nearestUnwateredFlowerIndex = nearestUnwatered,
            nearestUnwateredFlowerOffsetX = unwateredOffset
        });
    }

    public void RecordFlowerBloomed(Flower flower)
    {
        GameplayAnalytics.RecordEvent(GameplayEventType.GardenFlowerBloomed, XogoGameId.CloudyGarden, currentLevelIndex, new GardenFlowerBloomedPayload
        {
            flowerIndex = currentLevelFlowers != null
                ? System.Array.FindIndex(currentLevelFlowers, root => root != null && flower.transform.IsChildOf(root.transform))
                : -1,
            levelElapsedSec = Timer,
            attemptsSoFar = Attempts,
            flowersWatered = CountWateredFlowers(),
            flowersInLevel = currentLevelFlowers != null ? currentLevelFlowers.Length : 0
        });
    }

    /// <summary>Index and signed horizontal offset (flower minus x) of the closest flower, or -1 if none.</summary>
    private void FindNearestFlower(float x, bool unwateredOnly, out int index, out float offset)
    {
        index = -1;
        offset = 0f;
        if (currentLevelFlowers == null)
        {
            return;
        }

        for (int i = 0; i < currentLevelFlowers.Length; i++)
        {
            GameObject root = currentLevelFlowers[i];
            Flower flower = root != null ? root.GetComponentInChildren<Flower>() : null;
            if (flower == null || (unwateredOnly && flower.isWatered))
            {
                continue;
            }

            float candidate = root.transform.position.x - x;
            if (index < 0 || Mathf.Abs(candidate) < Mathf.Abs(offset))
            {
                index = i;
                offset = candidate;
            }
        }
    }

    /// <summary>Removes rain from the previous level so it is not counted in this one.</summary>
    private void ClearRain()
    {
        Cloud.GetComponent<Cloud>().CancelPendingRain();
        foreach (RainDrop drop in FindObjectsOfType<RainDrop>())
        {
            Destroy(drop.gameObject);
        }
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