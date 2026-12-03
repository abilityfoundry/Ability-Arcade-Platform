using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static InputProfile;

public class MusicManager : MiniGameSession<MusicManager>
{
    public GameObject MusicButton;
    public GameObject completionPanel, levelSelectionPanel;
    public bool MissTune;
    public bool isReady = false;
    public bool LastTuneFinished=true;
    public bool continuePlaying = true; 
    public GameObject[] notePrefabs; 
    public Transform displayArea;
    public Transform movingNoteSpawnPoint; 
    public int[] CurrentLevelSequence;
    public float[] CurrentIntervalSequence;
    public int[] level1NoteSequence, level2NoteSequence, level3NoteSequence, level2NoteSequence2, level3NoteSequence2;
    public float[] level1IntervalSequence, level2IntervalSequence, level3IntervalSequence, level2IntervalSequence2, level3IntervalSequence2;// Current level's note sequence, expressed as prefab indices
    public float noteInterval = 1.0f;
    public float rewardNoteInterval = 1.0f;
    public GameObject juiceObject;
    public float loopDelay = 5.0f;
    public float requiredTimeScale = 1f;
    private float maxJuiceScaleY = 0.15f;
    private Color currentJuiceColor = Color.clear;
    private int juiceCount = 0;
    public Transform activePosition, inactivePosition;
    // At 8 the lower half of the zone sat behind the Squeeze button; 19 keeps the whole
    // window on the board, so every pixel that scores can be seen.
    [Tooltip("Raises the scoring zone and its drawn bands above the two markers, in UI units.")]
    public float hitZoneRaise = 19f;

    /// <summary>Top of the scoring zone, raised by hitZoneRaise.</summary>
    public float HitZoneTopY => ((RectTransform)activePosition).anchoredPosition.y + hitZoneRaise;
    /// <summary>Bottom of the scoring zone, raised by hitZoneRaise.</summary>
    public float HitZoneBottomY => ((RectTransform)inactivePosition).anchoredPosition.y + hitZoneRaise;
    /// <summary>The judgement line: the middle of the scoring zone, where Perfect is centred.</summary>
    public float HitZoneCenterY => (HitZoneTopY + HitZoneBottomY) * 0.5f;
    public float HitZoneHalfHeight => Mathf.Abs(HitZoneTopY - HitZoneBottomY) * 0.5f;
    /// <summary>Draws the timing bands and the judgement feedback; null if the markers are missing.</summary>
    public MusicHitZoneView HitZoneView { get; private set; }
    public GameObject LevelOneEnvir, LevelTwoEnvir,LevelThreeEnvir;
    public Material Level1Skybox, Level3Skybox;
    public AudioClip backgroundMusic;
    public int levelIndex = 0;
    public GameObject ReadyPanel;
    private int Attempts = 0;
    private int notesMissedWithoutTap = 0;
    private List<int> FeedbackList;
    private bool _recordedLevelStart;

    protected override float? SceneOffsetScale => GameManager.MusicCafeOS;
    protected override GameInputMode StartingInputMode => GameInputMode.OneTap;
    protected override string TrackedGameId => XogoGameId.MusicCafe;

    protected override void Awake()
    {
        GameManager.isLookingAway = false;
        GameManager.RecenterButtonBuffers.Clear();
        GameManager.recenterOverrideInput = false;

        base.Awake();

        FeedbackList = new List<int>();
        GameManager.currentButton = MusicButton;
        if (GameManager.instance != null)
        {
            GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
        }
        if (gameData != null && gameData.MusicCafeData != null && gameData.MusicCafeData.CurrentLevel!=0)
        {
            if (gameData.MusicCafeData.CurrentLevel == 1)
            {
               LoadLevelTwo(gameData.MusicCafeData.MusicLevelVariant);
            }
            else if (gameData.MusicCafeData.CurrentLevel == 2) {
                LoadLevelThree(gameData.MusicCafeData.MusicLevelVariant);
            } 
        }
        else {          
            CurrentLevelSequence = level1NoteSequence;
            levelIndex = 0;
            CurrentIntervalSequence = level1IntervalSequence;
        }
    }

    protected override void Start()
    {    
        ShowHitZones();
        GenerateNoteDisplay();
        StartCoroutine(LoopSequence());
      
        if (SceneObjectsManager.Instance != null)
        {
            if (LevelOneEnvir != null)
            {
                SceneObjectsManager.Instance.AddChildrenToHideList(LevelOneEnvir);
            }
            if (LevelTwoEnvir != null)
            {
                SceneObjectsManager.Instance.AddChildrenToHideList(LevelTwoEnvir);
            }
            if (LevelThreeEnvir != null)
            {
                SceneObjectsManager.Instance.AddChildrenToHideList(LevelThreeEnvir);
            }
            SceneObjectsManager.Instance.ApplyARMode(GameManager.isARMode);
        }

        // Applies GameManager.currentOS = MusicCafeOS and the player-origin offset.
        base.Start();
        if (!_recordedLevelStart)
        {
            RecordLevelStarted();
        }
    }

    // The moving notes and the scoring markers share the same RectTransform space.
    // Draw the bands behind notes so the timing windows are visible in VR and Flat.
    private void ShowHitZones()
    {
        if (!(activePosition is RectTransform) || !(inactivePosition is RectTransform) || movingNoteSpawnPoint == null) return;

        GameObject zones = new GameObject("Visible Hit Zones", typeof(RectTransform));
        zones.transform.SetParent(movingNoteSpawnPoint, false);
        zones.transform.SetAsFirstSibling();
        HitZoneView = zones.AddComponent<MusicHitZoneView>();
        HitZoneView.Build(this);
    }

    /// <summary>
    /// Grade for a fruit whose visible pixels run from bottom to top (track space):
    /// 3 Perfect, 2 Great, 1 Good, 0 Miss. The fruit earns the innermost band it touches,
    /// so any overlap with the zone is at least Good. MusicHitZoneView draws the same bands.
    /// </summary>
    public int GradeForSpan(float bottom, float top)
    {
        float center = HitZoneCenterY;
        float half = HitZoneHalfHeight;
        // Distance from the judgement line to the fruit's nearest pixel; 0 while it covers the line.
        // The small allowance absorbs float error from the transforms, so an edge pixel resting
        // exactly on a band boundary always counts in the player's favour.
        float gap = Mathf.Max(0f, Mathf.Max(bottom - center, center - top)) - 0.001f;
        if (gap <= NoteMovement.PerfectZoneRatio * half) return 3;
        if (gap <= NoteMovement.GreatZoneRatio * half) return 2;
        if (gap <= NoteMovement.GoodZoneRatio * half) return 1;
        return 0;
    }

    /// <summary>The unfinished moving note that is touching the zone right now, if any.</summary>
    public NoteMovement NoteTouchingHitZone()
    {
        if (movingNoteSpawnPoint == null) return null;
        foreach (Transform child in movingNoteSpawnPoint)
        {
            NoteMovement note = child.GetComponent<NoteMovement>();
            if (note != null && !note.isFinished && note.IsTouchingHitZone())
            {
                return note;
            }
        }
        return null;
    }

    public void ActiveTimer() {

        StartTimer();
    }
    public void AddAttempts() {
        Attempts++;
    }
    public void AddFeedback(int feedback) {
        FeedbackList.Add(feedback);

    }
    public void AddNoteMissedWithoutTap()
    {
        notesMissedWithoutTap++;
    }
    void GenerateNoteDisplay()
    {   
        foreach (Transform child in displayArea)
        {
            Destroy(child.gameObject);
        }

       
        for (int i = 0; i < CurrentLevelSequence.Length; i++)
        {
            int noteIndex = CurrentLevelSequence[i];
            
           
            if (noteIndex >= 0 && noteIndex < notePrefabs.Length)
            {
                var displayNoteObject = Instantiate(notePrefabs[noteIndex], displayArea);
             
                
                displayNoteObject.GetComponent<Note>().noteIndex = i;
                displayNoteObject.GetComponent<Note>().SetToGrayScale();
            }
        }
    }

    IEnumerator LoopSequence()
    {
        ReadyPanel.SetActive(true);
        int i = 0; 
        float nextNoteTime = Time.time + noteInterval; 
       
        while (continuePlaying)
        {           
          
            if (GameManager.isLookingAway||!isReady)
            {            
                yield return null;
                nextNoteTime = Time.time + noteInterval; 
                continue; 
            }
            if (continuePlaying)
            {
            
                if (LastTuneFinished)
                {
                  
                    if (i >= CurrentLevelSequence.Length)
                    {
           
                        nextNoteTime = Time.time + noteInterval; 
                        
                    }
                    if (MissTune) {
                        i--;
                        Debug.Log("Minus one, now："+i);
                    }
                    int noteIndex = CurrentLevelSequence[i];
                    float intervalIndex = CurrentIntervalSequence[i];
                    var movingNoteObject = Instantiate(notePrefabs[noteIndex], movingNoteSpawnPoint.position, Quaternion.identity, movingNoteSpawnPoint);
                    var noteMovement = movingNoteObject.AddComponent<NoteMovement>();
                    noteMovement.requiredTime = intervalIndex;
                    movingNoteObject.GetComponent<Note>().noteIndex = noteIndex;
                    noteMovement.noteIndex = i;
                    noteMovement.SetContentPanel(displayArea);
                    noteMovement.noteSound = notePrefabs[noteIndex].GetComponent<Note>().noteSound;
                    LastTuneFinished = false;                
                    i++; 
                    nextNoteTime += noteInterval; 
                }
                else
                {

                    yield return null; 
                }
            }
          
        }
    }


    public void CheckCompletionAndShowResults()
    {
        foreach (Transform child in displayArea)
        {
            Note note = child.GetComponent<Note>();
            if (note != null && !note.isCompleted)
            {
                return; 
            }
        }

       
        StopPlayingAndPlayRewardSequence();
        int[] grades = FeedbackList != null ? FeedbackList.ToArray() : new int[0];
        int noteCount = CurrentLevelSequence != null ? CurrentLevelSequence.Length : 0;
        GameplayAnalytics.LevelCompleted(XogoGameId.MusicCafe, levelIndex, new CafeLevelCompletedPayload
        {
            variant = gameData != null && gameData.MusicCafeData != null
                ? gameData.MusicCafeData.MusicLevelVariant
                : 0,
            easyMode = requiredTimeScale > 1f,
            durationSec = Timer,
            attempts = Attempts,
            hitGrades = grades,
            noteCount = noteCount,
            notesMissedWithoutTap = notesMissedWithoutTap,
            easyModeScale = requiredTimeScale,
            noteSequence = CurrentLevelSequence != null ? (int[])CurrentLevelSequence.Clone() : new int[0],
            intervalSequence = CurrentIntervalSequence != null ? (float[])CurrentIntervalSequence.Clone() : new float[0]
        });
        ResetTimer();
        Attempts = 0;
        notesMissedWithoutTap = 0;
        FeedbackList = new List<int>();
    }
    public void StopPlayingAndPlayRewardSequence()
    {
        continuePlaying = false; 
        StartCoroutine(PlayRewardSequence()); 
    }
    IEnumerator PlayRewardSequence()
    {
        float juiceIncrement = maxJuiceScaleY / CurrentLevelSequence.Length;
        float currentJuiceScaleY = 0; 
        yield return new WaitForSeconds(2f);

        for (int i = 0; i < CurrentLevelSequence.Length; i++)
        {

            int noteIndex = CurrentLevelSequence[i];
            float intervalIndex = 2f;
            if (i != CurrentLevelSequence.Length - 1)
            {
                intervalIndex = CurrentIntervalSequence[i + 1];
            }
            else {
                intervalIndex = 1f;
            }
            if (noteIndex >= 0 && noteIndex < notePrefabs.Length)
            {
             
                if (displayArea.childCount > i)
                {
                    Note displayNote = displayArea.GetChild(i).GetComponent<Note>();
                    if (displayNote != null && displayNote.noteSound != null)
                    {
                        AudioSource.PlayClipAtPoint(displayNote.noteSound, displayNote.transform.position);
                        displayNote.SplashNote(); 

                      
                        juiceCount++;
                        currentJuiceColor = (currentJuiceColor * (juiceCount - 1) + displayNote.NoteColor) / juiceCount;
                        juiceObject.GetComponent<Renderer>().material.color = currentJuiceColor;
                    }
                }

                currentJuiceScaleY += juiceIncrement;
                juiceObject.transform.localScale = new Vector3(juiceObject.transform.localScale.x, currentJuiceScaleY, juiceObject.transform.localScale.z);

                yield return new WaitForSeconds(intervalIndex/2f);

            }
        }

       
        ShowCompletionPanel();
    }
    public void ClearMovingNotes()
    {
       
        foreach (Transform child in movingNoteSpawnPoint)
        {
            if (child.GetComponent<Note>())
            {
                Destroy(child.gameObject); 
            }
            
        }
    }

    public void TurnOnEasyMode() {
        requiredTimeScale = 1.5f;
    }
    public void TurnOffEasyMode() {

        requiredTimeScale = 1f;
    }


    void ShowCompletionPanel()
    {
        completionPanel.SetActive(true);
        FocusCompletionButton(completionPanel, "NextLevel");
    }

    public void ResetAttributes() {
        isReady = false;
        MissTune = false;
        LastTuneFinished = true;
        GameManager.currentItem = null;
        currentGameInputMode = GameInputMode.OneTap;
        continuePlaying = true;
        currentJuiceColor = Color.clear;
        juiceObject.GetComponent<Renderer>().material.color = currentJuiceColor;
        juiceObject.transform.localScale = new Vector3(juiceObject.transform.localScale.x, 0, juiceObject.transform.localScale.z); // Reset the juice amount to zero
        juiceCount = 0;
        currentGameInputMode = GameInputMode.OneTap;
        GameManager.currentButton = MusicButton;
        completionPanel.SetActive(false);
        completionPanel.GetComponent<UIContainer>().alpha = 1;
        levelSelectionPanel.GetComponent<UIContainer>().alpha = 0;
        levelSelectionPanel.SetActive(false);
        MusicButton.GetComponent<MusicButton>().FeedbackText.text = "";
        Attempts = 0;
        notesMissedWithoutTap = 0;
        FeedbackList = new List<int>();
    }
    public void RestartLevel()
    {
        ResetAttributes();
        ClearMovingNotes();
        GenerateNoteDisplay();   
        StopAllCoroutines();   
        StartCoroutine(LoopSequence());
        RecordLevelStarted();
    }
    public void LoadNextLevel()
    {
       
        levelIndex += 1;
        if (levelIndex == 1)
        {

            LoadLevelTwo(Random.Range(0, 2));
        }
        else if (levelIndex == 2)
        {

            LoadLevelThree(Random.Range(0, 2));
        }
        else {
            levelIndex = 0;
            LoadLevelOne();
        }
    
    }
    public void LoadLevelOne() {

        ResetAttributes();
        levelIndex = 0;
        CurrentLevelSequence = level1NoteSequence;
        CurrentIntervalSequence = level1IntervalSequence;
        gameData.MusicCafeData.CurrentLevel = 0;
        gameData.MusicCafeData.MusicGameInterval = CurrentIntervalSequence;
        gameData.MusicCafeData.MusicGameSequence = CurrentLevelSequence;
        GameManager.instance.SaveGameData();
        LevelOneEnvir.SetActive(true);
        LevelTwoEnvir.SetActive(false);
        LevelThreeEnvir.SetActive(false);
        if (!GameManager.isARMode)
        {
            Camera.main.clearFlags = CameraClearFlags.Skybox;
            
        }
        RenderSettings.fog = false;
        RenderSettings.skybox = Level1Skybox;

        ClearMovingNotes();

       
        GenerateNoteDisplay();

        
        StopAllCoroutines();

       
        StartCoroutine(LoopSequence());
        RecordLevelStarted();
    }
    public void LoadLevelTwo(int index)
    {
        ResetAttributes();
        levelIndex = 1;
        int choice = Random.Range(0, 2);
        if (index == 0)
        {
            CurrentLevelSequence = level2NoteSequence;
            CurrentIntervalSequence = level2IntervalSequence;
        }
        else
        {
            CurrentLevelSequence = level2NoteSequence2;
            CurrentIntervalSequence = level2IntervalSequence2;
        }
        gameData.MusicCafeData.CurrentLevel = 1;
        gameData.MusicCafeData.MusicLevelVariant = index;
        gameData.MusicCafeData.MusicGameInterval = CurrentIntervalSequence;
        gameData.MusicCafeData.MusicGameSequence = CurrentLevelSequence;
        GameManager.instance.SaveGameData();
      
        LevelOneEnvir.SetActive(false);
        LevelTwoEnvir.SetActive(true);
        LevelThreeEnvir.SetActive(false);
        if (!GameManager.isARMode)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = new Color(135f / 255f, 206f / 255f, 235f / 255f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogDensity = 0.28f;
        }
        else {
            Camera.main.backgroundColor = new Color(135f / 255f, 206f / 255f, 235f / 255f, 0.1f);
            RenderSettings.fog = true;
            RenderSettings.fogDensity = 0.02f;
        }
        
       
        Color colorFog;
        ColorUtility.TryParseHtmlString("#38B5FF", out colorFog);
        RenderSettings.fogColor = colorFog;

        ClearMovingNotes();

       
        GenerateNoteDisplay();

       
        StopAllCoroutines();

      
        StartCoroutine(LoopSequence());
        RecordLevelStarted();
    }
    public void LoadLevelThree(int index)
    {
        ResetAttributes();
        levelIndex = 2;
        Random.Range(0, 2);
        if (index == 0)
        {
            CurrentLevelSequence = level3NoteSequence;
            CurrentIntervalSequence = level3IntervalSequence;
        }
        else
        {
            CurrentLevelSequence = level3NoteSequence2;
            CurrentIntervalSequence = level3IntervalSequence2;
        }
        gameData.MusicCafeData.CurrentLevel = 2;
        gameData.MusicCafeData.MusicLevelVariant = index;
        gameData.MusicCafeData.MusicGameInterval = CurrentIntervalSequence;
        gameData.MusicCafeData.MusicGameSequence = CurrentLevelSequence;
        GameManager.instance.SaveGameData();
      
        LevelOneEnvir.SetActive(false);
        LevelTwoEnvir.SetActive(false);
        LevelThreeEnvir.SetActive(true);
        if (!GameManager.isARMode)
        {
            Camera.main.clearFlags = CameraClearFlags.Skybox;
        }
        RenderSettings.fogDensity = 0.0f;
        RenderSettings.fog = false;
        RenderSettings.skybox = Level3Skybox;

       
        ClearMovingNotes();   
        GenerateNoteDisplay();
        StopAllCoroutines();
        StartCoroutine(LoopSequence());
        RecordLevelStarted();
    }
    public override void QuitToMainMenu() => QuitMusicGame();

    public void QuitMusicGame() {
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");

    }
    public void GoToLevelOne()
    {
        StartCoroutine(SceneTransationManager.Instance.MusicGameGoToLevel(1,0));
    }
    public void GoToLevelTwo(int index)
    {
        StartCoroutine(SceneTransationManager.Instance.MusicGameGoToLevel(2, index));
    }
    public void GoToLevelThree(int index)
    {
        StartCoroutine(SceneTransationManager.Instance.MusicGameGoToLevel(3, index));
    }
    public void GoToNextLevel() {
        StartCoroutine(SceneTransationManager.Instance.TransitionWithFade(() => LoadNextLevel()));
    }
    public void GoRestartLevel()
    {
        StartCoroutine(SceneTransationManager.Instance.TransitionWithFade(() => RestartLevel()));
    }

    /// <summary>Raw record of one note's resolution, fired from NoteMovement on every hit or timeout.</summary>
    public void RecordNoteHit(CafeNoteHitPayload payload)
    {
        GameplayAnalytics.CafeNoteHit(levelIndex, payload);
    }

    private void RecordLevelStarted()
    {
        _recordedLevelStart = true;
        int noteCount = CurrentLevelSequence != null ? CurrentLevelSequence.Length : 0;
        int variant = gameData != null && gameData.MusicCafeData != null
            ? gameData.MusicCafeData.MusicLevelVariant
            : 0;
        GameplayAnalytics.LevelStarted(XogoGameId.MusicCafe, levelIndex, new CafeLevelStartedPayload
        {
            variant = variant,
            easyMode = requiredTimeScale > 1f,
            noteCount = noteCount
        });
    }
}
