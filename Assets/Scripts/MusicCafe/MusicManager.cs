using System.Collections;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public GameObject MusicButton;
    public GameObject completionPanel, levelSelectionPanel;
    public static MusicManager Instance;
    public bool MissTune;
    public bool isReady = false;
    public bool LastTuneFinished=true;
    public bool continuePlaying = true; // 控制是否继续生成音符的标志
    public GameObject[] notePrefabs; // 存储不同音符的Prefabs
    public Transform displayArea; // 用于在展示区域生成静态音符的容器
    public Transform movingNoteSpawnPoint; // 音符滑动区的生成点
    public int[] CurrentLevelSequence;
    public float[] CurrentIntervalSequence;
    public int[] level1NoteSequence, level2NoteSequence, level3NoteSequence, level2NoteSequence2, level3NoteSequence2;
    public float[] level1IntervalSequence, level2IntervalSequence, level3IntervalSequence, level2IntervalSequence2, level3IntervalSequence2;// 当前关卡的音符序列，以Prefab索引表示
    public float noteInterval = 1.0f;
    public float rewardNoteInterval = 1.0f;// 生成滑动音符的时间间隔
    public GameObject juiceObject;
    public float loopDelay = 5.0f; // 每次循环之间的延迟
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
        DynamicInputManager.isOneTapMode = true;
        GameManager.currentButton = MusicButton;
        GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
        if (GameManager.instance.gameData.MusicGameLevel!=0)
        {
            if (GameManager.instance.gameData.MusicGameLevel == 1)
            {
                LoadLevelTwo(GameManager.instance.gameData.MusicLevelVariant);

            }
            else if (GameManager.instance.gameData.MusicGameLevel == 2) {

                LoadLevelThree(GameManager.instance.gameData.MusicLevelVariant);

            }
           
            Debug.Log("读档进入关卡" + GameManager.instance.gameData.MusicGameLevel);
        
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
        GameManager.currentOS = GameManager.MusicCafeOS;
        GameManager.AddOffset();
    }

    void GenerateNoteDisplay()
    {
        // 清空旧的音符展示
        foreach (Transform child in displayArea)
        {
            Destroy(child.gameObject);
        }

        // 根据levelNoteSequence生成新的音符展示
        for (int i = 0; i < CurrentLevelSequence.Length; i++)
        {
            int noteIndex = CurrentLevelSequence[i];
            
           
            if (noteIndex >= 0 && noteIndex < notePrefabs.Length)
            {
                var displayNoteObject = Instantiate(notePrefabs[noteIndex], displayArea);
             
                
                displayNoteObject.GetComponent<Note>().noteIndex = i;
                displayNoteObject.GetComponent<Note>().SetToGrayScale();// 赋予索引
            }
        }
    }

    IEnumerator LoopSequence()
    {
        ReadyPanel.SetActive(true);
        int i = 0; // 初始化音符索引
        float nextNoteTime = Time.time + noteInterval; // 初始化下一个音符应该生成的时间
        Debug.Log("是否继续产生新乐符"+continuePlaying);
        while (continuePlaying)
        {
            
//            Debug.Log("仍然在循环内");
            if (GameManager.isLookingAway||!isReady)
            {
                Debug.Log("暂停状态");
                yield return null; // 在玩家看向其他地方时暂停
                nextNoteTime = Time.time + noteInterval; // 重新计算下一个音符应该生成的时间
                continue; // 跳过当前循环的剩余部分，重新检查条件
            }
            if (continuePlaying)
            {
//                Debug.Log("未暂停"); // 检查是否到达了生成下一个音符的时间
                if (LastTuneFinished)
                {
                     Debug.Log("可以生成了");
                    if (i >= CurrentLevelSequence.Length)
                    {
                       
                        
                        
                      //  yield return new WaitForSeconds(loopDelay); // 在重新开始前等待
                        nextNoteTime = Time.time + noteInterval; // 重新计算下一个音符应该生成的时间
                        
                    }
                    if (MissTune) {
                        i--;
                        Debug.Log("减一位,现在是："+i);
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
//                    Debug.Log("生成新音符"+noteMovement.gameObject.name);
                    i++; // 准备生成下一个音符
                    nextNoteTime += noteInterval; // 更新下一个音符生成的时间
                }
                else
                {

                    yield return null; // 等待下一帧再次检查
                }
            }
          
        }
    }

    private void PlayNoteSound(int noteIndex)
    {
        if (noteIndex >= 0 && noteIndex < notePrefabs.Length)
        {
            var notePrefab = notePrefabs[noteIndex];
            var noteComponent = notePrefab.GetComponent<Note>();
            if (noteComponent != null && noteComponent.noteSound != null)
            {
                AudioSource.PlayClipAtPoint(noteComponent.noteSound, Camera.main.transform.position);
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
                return; // 如果有未完成的音符，直接返回
            }
        }

        // 所有音符都完成了
        StopPlayingAndPlayRewardSequence(); // 停止生成音符并播放奖励序列
        Debug.Log("全部完成");
        
    }
    public void StopPlayingAndPlayRewardSequence()
    {
        continuePlaying = false; // 停止生成新的音符
        StartCoroutine(PlayRewardSequence()); // 开始播放奖励序列
    }
    IEnumerator PlayRewardSequence()
    {
        float juiceIncrement = maxJuiceScaleY / CurrentLevelSequence.Length; // 计算每个音符对应的果汁增量
        float currentJuiceScaleY = 0; // 当前果汁的scale.y值
        yield return new WaitForSeconds(2f); // 确保所有之前正在进行的音乐播放都已停止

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
                // 获取展示区域内对应索引的音符并播放声音
                if (displayArea.childCount > i)
                {
                    Note displayNote = displayArea.GetChild(i).GetComponent<Note>();
                    if (displayNote != null && displayNote.noteSound != null)
                    {
                        AudioSource.PlayClipAtPoint(displayNote.noteSound, displayNote.transform.position);
                        displayNote.SplashNote(); // 应用动画效果

                        // 更新果汁颜色
                        juiceCount++;
                        currentJuiceColor = (currentJuiceColor * (juiceCount - 1) + displayNote.NoteColor) / juiceCount;
                        juiceObject.GetComponent<Renderer>().material.color = currentJuiceColor;
                    }
                }

                currentJuiceScaleY += juiceIncrement;
                juiceObject.transform.localScale = new Vector3(juiceObject.transform.localScale.x, currentJuiceScaleY, juiceObject.transform.localScale.z);

                yield return new WaitForSeconds(intervalIndex/2f);// 使用固定间隔时间等待后再播放下一个音符

            }
        }

        // 奖励序列播放完毕后显示完成窗口
        ShowCompletionPanel();
    }
    public void ClearMovingNotes()
    {
        // 遍历滑动区域的所有子对象
        foreach (Transform child in movingNoteSpawnPoint)
        {
            if (child.GetComponent<Note>())
            {
                Destroy(child.gameObject); // 销毁子对象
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
        DynamicInputManager.isOneTapMode = false;
        DynamicInputManager.isGameMode = false;// 假设你有一个完成窗口的GameObject
        completionPanel.SetActive(true);

        if (GameManager.instance.checkRecenterOverrideInput())
        {
            if (GameManager.RecenterButtonBuffers.Count > 0)
            {
                GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count-1] = completionPanel.transform.Find("NextLevel").gameObject;
                Debug.Log("在看外面，rencenterBuffer是" + GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count - 1]);
            }
         
            GameManager.bufferedGameMode = false;
            
        }
        else {
            GameManager.currentButton = completionPanel.transform.Find("NextLevel").gameObject;
            GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        }
     //   Debug.Log("进入选项界面"+DynamicInputManager.isOneTapMode);
    }
    public void RestartLevel()
    {
        isReady = false;
        MissTune = false;
        LastTuneFinished = true;
        // CurrentLevelSequence = level2NoteSequence;
        GameManager.currentItem = null;
        DynamicInputManager.isGameMode = true;
        continuePlaying = true; 
        currentJuiceColor = Color.clear; 
        juiceObject.GetComponent<Renderer>().material.color = currentJuiceColor; 
        juiceObject.transform.localScale = new Vector3(juiceObject.transform.localScale.x, 0, juiceObject.transform.localScale.z); // 重置果汁量为0
        juiceCount = 0; 
        DynamicInputManager.isOneTapMode = true; 
        GameManager.currentButton = MusicButton; 
        completionPanel.SetActive(false);
        completionPanel.GetComponent<UIContainer>().alpha = 1;
        levelSelectionPanel.GetComponent<UIContainer>().alpha = 0;
        levelSelectionPanel.SetActive(false);
        ClearMovingNotes();

      
        GenerateNoteDisplay();

        
        StopAllCoroutines();

        
        StartCoroutine(LoopSequence());
    }
    public void LoadNextLevel()
    {
        isReady = false;
        MissTune = false;
        LastTuneFinished = true;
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
       
        isReady = false;
        MissTune = false;
        LastTuneFinished = true;
        levelIndex = 0;
        CurrentLevelSequence = level1NoteSequence;
        CurrentIntervalSequence = level1IntervalSequence;
        GameManager.instance.gameData.MusicGameLevel = 0;
        GameManager.instance.gameData.MusicGameInterval = CurrentIntervalSequence;
        GameManager.instance.gameData.MusicGameSequence = CurrentLevelSequence;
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

        GameManager.currentItem = null;
        DynamicInputManager.isGameMode = true;
        continuePlaying = true; // 允许音符再次生成
        currentJuiceColor = Color.clear; // 重置果汁颜色为透明
        juiceObject.GetComponent<Renderer>().material.color = currentJuiceColor; // 应用颜色更改
        juiceObject.transform.localScale = new Vector3(juiceObject.transform.localScale.x, 0, juiceObject.transform.localScale.z); // 重置果汁量为0
        juiceCount = 0; // 重置果汁计数
        DynamicInputManager.isOneTapMode = true; // 重置输入模式
        GameManager.currentButton = MusicButton; // 重置当前按钮
        completionPanel.SetActive(false);
        completionPanel.GetComponent<UIContainer>().alpha = 1;
        levelSelectionPanel.GetComponent<UIContainer>().alpha = 0;
        levelSelectionPanel.SetActive(false);// 隐藏完成面板

        // 清空滑动区域内的音符
        ClearMovingNotes();

        // 清空并重新生成音符展示区
        GenerateNoteDisplay();

        // 停止当前正在播放的所有协程（如果有）
        StopAllCoroutines();

        // 重新开始音符生成循环
        StartCoroutine(LoopSequence());
    }

    public void LoadLevelTwo(int index)
    {
        isReady = false;
        MissTune = false;
        LastTuneFinished = true;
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
        GameManager.instance.gameData.MusicGameLevel = 1;
        GameManager.instance.gameData.MusicLevelVariant = index;
        GameManager.instance.gameData.MusicGameInterval = CurrentIntervalSequence;
        GameManager.instance.gameData.MusicGameSequence = CurrentLevelSequence;
        GameManager.instance.SaveGameData();
        Debug.Log("储存音乐关卡第二关");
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

        GameManager.currentItem = null;
        DynamicInputManager.isGameMode = true;
        continuePlaying = true; // 允许音符再次生成
        currentJuiceColor = Color.clear; // 重置果汁颜色为透明
        juiceObject.GetComponent<Renderer>().material.color = currentJuiceColor; // 应用颜色更改
        juiceObject.transform.localScale = new Vector3(juiceObject.transform.localScale.x, 0, juiceObject.transform.localScale.z); // 重置果汁量为0
        juiceCount = 0; // 重置果汁计数
        DynamicInputManager.isOneTapMode = true; // 重置输入模式
        GameManager.currentButton = MusicButton; // 重置当前按钮
        completionPanel.SetActive(false);
        completionPanel.GetComponent<UIContainer>().alpha = 1;
        levelSelectionPanel.GetComponent<UIContainer>().alpha = 0;
        levelSelectionPanel.SetActive(false);// 隐藏完成面板

        // 清空滑动区域内的音符
        ClearMovingNotes();

        // 清空并重新生成音符展示区
        GenerateNoteDisplay();

        // 停止当前正在播放的所有协程（如果有）
        StopAllCoroutines();

        Debug.Log("重新开始音符生成循环");
        StartCoroutine(LoopSequence());
    }
    public void LoadLevelThree(int index)
    {
        isReady = false;
        MissTune = false;
        LastTuneFinished = true;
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
        GameManager.instance.gameData.MusicGameLevel = 2;
        GameManager.instance.gameData.MusicLevelVariant = index;
        GameManager.instance.gameData.MusicGameInterval = CurrentIntervalSequence;
        GameManager.instance.gameData.MusicGameSequence = CurrentLevelSequence;
        GameManager.instance.SaveGameData();
        Debug.Log("储存音乐关卡第三关");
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

        GameManager.currentItem = null;
        DynamicInputManager.isGameMode = true;
        continuePlaying = true; // 允许音符再次生成
        currentJuiceColor = Color.clear; // 重置果汁颜色为透明
        juiceObject.GetComponent<Renderer>().material.color = currentJuiceColor; // 应用颜色更改
        juiceObject.transform.localScale = new Vector3(juiceObject.transform.localScale.x, 0, juiceObject.transform.localScale.z); // 重置果汁量为0
        juiceCount = 0; // 重置果汁计数
        DynamicInputManager.isOneTapMode = true; // 重置输入模式
        GameManager.currentButton = MusicButton; // 重置当前按钮
        completionPanel.SetActive(false);
        completionPanel.GetComponent<UIContainer>().alpha = 1;
        levelSelectionPanel.GetComponent<UIContainer>().alpha = 0;
        levelSelectionPanel.SetActive(false);// 隐藏完成面板

        // 清空滑动区域内的音符
        ClearMovingNotes();

        // 清空并重新生成音符展示区
        GenerateNoteDisplay();

        // 停止当前正在播放的所有协程（如果有）
        StopAllCoroutines();

        // 重新开始音符生成循环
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