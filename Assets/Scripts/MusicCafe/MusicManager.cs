using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static DynamicInputManager;

public class MusicManager : MonoBehaviour
{
    public GameObject MusicButton;
    public GameObject completionPanel, levelSelectionPanel;
    public static MusicManager Instance;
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
    public float[] level1IntervalSequence, level2IntervalSequence, level3IntervalSequence, level2IntervalSequence2, level3IntervalSequence2;// 当前关卡的音符序列，以Prefab索引表示
    public float noteInterval = 1.0f;
    public float rewardNoteInterval = 1.0f;
    public GameObject juiceObject;
    public float loopDelay = 5.0f;
    public float requiredTimeScale = 1f;
    private float maxJuiceScaleY = 0.15f;
    private Color currentJuiceColor = Color.clear;
    private int juiceCount = 0;
    public Transform activePosition, inactivePosition;
    public GameObject LevelOneEnvir, LevelTwoEnvir,LevelThreeEnvir;
    public Material Level1Skybox, Level3Skybox;
    public AudioClip backgroundMusic;
    public int levelIndex = 0;
    public GameObject ReadyPanel;
    private GameData gameData;
    private float Timer;
    private int Attempts = 0;
    private List<int> FeedbackList;
    private bool canRecordTime = false;

    private void Awake()
    {
        GameManager.isLookingAway = false;
        GameManager.RecenterButtonBuffers.Clear();
        GameManager.recenterOverrideInput = false;

        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
        FeedbackList = new List<int>();
        currentGameInputMode = GameInputMode.OneTap;
        GameManager.currentButton = MusicButton;
        GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
        gameData= GameManager.instance.gameData;
        if (gameData.MusicCafeData.CurrentLevel!=0)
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

    private void Start()
    {    
        GenerateNoteDisplay();
        StartCoroutine(LoopSequence());
      
        SceneObjectsManager.Instance.AddChildrenToHideList(LevelOneEnvir);
        SceneObjectsManager.Instance.AddChildrenToHideList(LevelTwoEnvir);
        SceneObjectsManager.Instance.AddChildrenToHideList(LevelThreeEnvir);
        SceneObjectsManager.Instance.ApplyARMode(GameManager.isARMode);
        
        // Debug: Log positions before applying offset
        Debug.Log("=== MUSIC CAFE DEBUG ===");
        Debug.Log("PlayerOrigin position before offset: " + GameManager.playerOrigin.transform.position);
        Debug.Log("XROrigin position before offset: " + DynamicInputManager.instance.xROrigin.transform.position);
        Debug.Log("HeightOffset value: " + GameManager.HeightOffset);
        Debug.Log("DepthOffset value: " + GameManager.DepthOffset);
        Debug.Log("initialPlayerOriginPosition: " + GameManager.initialPlayerOriginPosition);
        
        GameManager.currentOS = GameManager.MusicCafeOS;
        GameManager.AddOffset();
        
        // Debug: Log positions after applying offset
        Debug.Log("PlayerOrigin position after offset: " + GameManager.playerOrigin.transform.position);
        Debug.Log("XROrigin position after offset: " + DynamicInputManager.instance.xROrigin.transform.position);
        Debug.Log("========================");
    }

    private void Update()
    {
        if (canRecordTime)
        {
            Timer += Time.deltaTime;
        }
    }
    public void ActiveTimer() {

        Timer = 0;
        canRecordTime = true;
    }
    public void AddAttempts() {
        Attempts++;
    }
    public void AddFeedback(int feedback) {
        FeedbackList.Add(feedback);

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
        var levelData = GameManager.instance.gameData.MusicCafeData.GetLevelData(levelIndex);
        levelData.SessionRecords.Add(new MusicCafeSessionRecord(Timer, Attempts, FeedbackList));
         int correctCount = 0;
    foreach (var f in FeedbackList)
        if (f > 0) correctCount++;

    var sessionData = new Dictionary<string, object>
    {
        { "game", "MusicCafe" },
        { "level", levelIndex },
        { "reactionTime", Timer },
        { "attempts", Attempts },
        { "feedback", FeedbackList },
        { "accuracy", Attempts > 0 
            ? (float)correctCount / Attempts 
            : 0f }
    };
    SessionLogger.LogSession(sessionData);
        Timer = 0;
        canRecordTime = false;
        Attempts = 0;
        FeedbackList.Clear();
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
        currentGameInputMode = GameInputMode.None;
        completionPanel.SetActive(true);

        if (GameManager.instance.checkRecenterOverrideInput())
        {
            if (GameManager.RecenterButtonBuffers.Count > 0)
            {
                GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count-1] = completionPanel.transform.Find("NextLevel").gameObject;
                Debug.Log("在看外面，rencenterBuffer是" + GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count - 1]);
            }

            GameManager.bufferedGameInputMode = GameInputMode.None;


        }
        else {
            GameManager.currentButton = completionPanel.transform.Find("NextLevel").gameObject;
            GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        }
   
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
        juiceObject.transform.localScale = new Vector3(juiceObject.transform.localScale.x, 0, juiceObject.transform.localScale.z); // 重置果汁量为0
        juiceCount = 0;
        currentGameInputMode = GameInputMode.OneTap;
        GameManager.currentButton = MusicButton;
        completionPanel.SetActive(false);
        completionPanel.GetComponent<UIContainer>().alpha = 1;
        levelSelectionPanel.GetComponent<UIContainer>().alpha = 0;
        levelSelectionPanel.SetActive(false);
        MusicButton.GetComponent<MusicButton>().FeedbackText.text = "";
    }
    public void RestartLevel()
    {
        ResetAttributes();
        ClearMovingNotes();
        GenerateNoteDisplay();   
        StopAllCoroutines();   
        StartCoroutine(LoopSequence());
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
    }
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

    

} 