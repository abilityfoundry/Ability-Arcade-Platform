using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Unity.XR.CoreUtils;
using UnityEngine.SceneManagement;
using UnityEngine.SocialPlatforms;
//using static UnityEditor.VersionControl.Asset;
using System.IO;
public class GameManager : MonoBehaviour
{
    public GameData gameData;
    public string[] saveSlots = new string[] { "saveSlot1.json", "saveSlot2.json", "saveSlot3.json" };
    public int selectedSaveSlot = -1; 
    public static GameManager instance;
    public GameObject OvertonePrefab;
    public static GameObject TTCControler;

    public static List<GameObject> RecenterButtonBuffers =new List<GameObject>();
    public static bool isLookingAway;
    [SerializeField] public static GameObject currentButton;

    private AudioSource audioSource;
    public static GameObject currentItem;
    public static UIContainer CurrentPanel;

    public static bool recenterOverrideInput = false;
    public static bool isTTSOn = true;
    public static bool bufferedGameMode;
   
    public static GameObject playerOrigin;
    public static Transform playerOriginTransform;
    public static Vector3 initialForward;
    public static bool isARMode = false;


    //Offsets for View in different Games
    public static float HeightOffset = 0;
    public static float DepthOffset = 0;
    public static float MonsterMashOS=1f;
    public static float MusicCafeOS=1f;
    public static float CloudyGardenOS=1.5f;
    public static float currentOS = 1;
    public static float moveAmount = 0.3f;
    public static Vector3 initialPlayerOriginPosition;
    private bool _isDesaturated = false;
    public bool IsDesaturated
    {
        get => _isDesaturated;
        set
        {
            if (_isDesaturated != value)
            {
                _isDesaturated = value;
                OnDesaturationChanged?.Invoke(_isDesaturated);
            }
        }
    }

    public delegate void DesaturationChange(bool isDesaturated);
    public event DesaturationChange OnDesaturationChanged;

    private bool _isColorEnhencedMode = false;
    public bool isColorEnhencedMode
    {
        get => _isColorEnhencedMode;
        set
        {
            if (_isColorEnhencedMode != value)
            {
                _isColorEnhencedMode = value;
                OnContrastChanged?.Invoke(_isColorEnhencedMode);
            }
        }
    }

    public delegate void ContrastChange(bool isColorEnhenced);
    public event ContrastChange OnContrastChanged;
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            // SceneManager.sceneUnloaded += OnSceneUnloaded;
            ResetOrigin();
            if (TTCControler == null)
            {
                TTCControler = GameObject.Instantiate(OvertonePrefab);
            }
            gameData = new GameData();
            // 初始化或加载保存的游戏数据
           // LoadGameData();
            Debug.Log("Persistent Data Path: " + Application.persistentDataPath);
            audioSource = GetComponent<AudioSource>();
            DontDestroyOnLoad(TTCControler);
            DontDestroyOnLoad(this.gameObject);
        }
        else
        {
            Destroy(this.gameObject);
        }
        currentButton = EventSystem.current.firstSelectedGameObject;

    }

    private void Update()
    {
        if (RecenterButtonBuffers.Count == 0)
        {
            recenterOverrideInput = false;
        }
        else {

            recenterOverrideInput = true;

        }

    }

    public void SetCurrentButton(GameObject newButton)
    {
        currentButton = newButton;
    }


    public static void ResetOrigin()
    {
        playerOrigin = GameObject.Find("PlayerOrigin");
        playerOriginTransform = playerOrigin.transform;
        initialForward = playerOriginTransform.forward;
        initialPlayerOriginPosition = playerOriginTransform.position-new Vector3(0,1.6f,0); // 存储初始位置
        Debug.Log("重新绑定位置和存储初始位置");
    }


    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResetOrigin();
        currentOS = 1;
        
       
    }

    public static void BufferButton(GameObject button) {
       
        bufferedGameMode = DynamicInputManager.isGameMode;
        //Debug.Log("记录当前是否为游戏模式" + bufferedGameMode);
        DynamicInputManager.isGameMode = false;
        Debug.Log("需要储存的按钮为：" + currentButton);
        RecenterButtonBuffers.Add(currentButton.gameObject);
        // currentButton.GetComponent<BaseButton>().DeHighlighted();
        currentButton = button;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        Debug.Log("设置完之后的当前按钮为：" + currentButton);
        currentButton.GetComponent<BaseButton>().Highlighted();
        //GameManager.currentButton.GetComponent<UAP_BaseElement>().SelectItem();
        if (isTTSOn)
            TTCControler.GetComponent<OvertoneManager>().ReadText();
        // currentButton.GetComponent<BaseButton>().Highlighted();
    }
    public static void ReleaseBuffer()
    {
        currentButton.GetComponent<BaseButton>().DeHighlighted();
        if (RecenterButtonBuffers.Count > 0)
        {
            currentButton = RecenterButtonBuffers[RecenterButtonBuffers.Count - 1];
        }
        RecenterButtonBuffers.Remove(currentButton);
        Debug.Log("当前按钮恢复为：" + currentButton);
        DynamicInputManager.isGameMode = bufferedGameMode;
        if (MusicManager.Instance)
        {
            DynamicInputManager.isOneTapMode = !MusicManager.Instance.completionPanel.activeSelf;
            Debug.Log("恢复时音乐游戏active状态为：" + !MusicManager.Instance.completionPanel.activeSelf);
        }
        if (DynamicInputManager.isGameMode)
        {
            Debug.Log(GameManager.currentItem);
            EventSystem.current.SetSelectedGameObject(GameManager.currentItem);
            Debug.Log("当前选择：" + EventSystem.current.currentSelectedGameObject.name);
        }
        else {
            EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
            Debug.Log("当前选择：" + EventSystem.current.currentSelectedGameObject.name);
            currentButton.GetComponent<BaseButton>().Highlighted();
        }

        if (isTTSOn)
            TTCControler.GetComponent<OvertoneManager>().ReadText();
        ////  GameManager.currentButton.GetComponent<UAP_BaseElement>().SelectItem();
        //  OvertoneManager.instance.ReadText();
        // currentButton.GetComponent<BaseButton>().Highlighted();
    }

    public static void SwitchNarrator(){

        if (isTTSOn)
        {
            TTCControler.GetComponent<OvertoneManager>().ttsPlayer.enabled = false;
            isTTSOn = false;
        }
        else
        {
            TTCControler.GetComponent<OvertoneManager>().ttsPlayer.enabled = true;
            isTTSOn = true;
        }
    }
    public static void SwitchNarrator(bool narrator)
    {

        if (!narrator)
        {
            TTCControler.GetComponent<OvertoneManager>().ttsPlayer.enabled = false;
            isTTSOn = false;
        }
        else
        {
            TTCControler.GetComponent<OvertoneManager>().ttsPlayer.enabled = true;
            isTTSOn = true;
        }
    }
    public void SwitchBackgroundMusic(AudioClip newClip, float fadeDuration = 1f)
    {
        if (newClip != audioSource.clip)
        {
            StartCoroutine(SwitchMusicCoroutine(newClip, fadeDuration));
        }
        
    }
    private IEnumerator SwitchMusicCoroutine(AudioClip newClip, float fadeDuration)
    {
        // 淡出当前音乐
        float startVolume = audioSource.volume;
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            audioSource.volume = Mathf.Lerp(startVolume, 0, t / fadeDuration);
            yield return null;
        }
        audioSource.Stop();
        audioSource.volume = startVolume;

        // 更换音乐并播放
        audioSource.clip = newClip;
        audioSource.Play();

        // 淡入新音乐
        audioSource.volume = 0;
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            audioSource.volume = Mathf.Lerp(0, startVolume, t / fadeDuration);
            yield return null;
        }

        // 恢复原始音量
        audioSource.volume = startVolume;
    }

    public static void RaiseView() {
        HeightOffset += moveAmount;
        if (DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            Debug.Log("老位置" + playerOrigin.transform.position);
            DynamicInputManager.instance.xROrigin.transform.position += Vector3.up * moveAmount;
            playerOrigin.transform.position += Vector3.up * moveAmount;
            Debug.Log("新位置" + playerOrigin.transform.position + "高度差" + HeightOffset);
        }
    }
    public static void LowerView() {
        HeightOffset -= moveAmount;
        if (DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            Debug.Log("老位置" + playerOrigin.transform.position);
            DynamicInputManager.instance.xROrigin.transform.position -= Vector3.up * moveAmount;
            playerOrigin.transform.position -= Vector3.up * moveAmount;
            Debug.Log("新位置" + playerOrigin.transform.position + "高度差" + HeightOffset);
        }
    }
    public static void ZoomIn()
    {
        DepthOffset += moveAmount;
        if (DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            // 向上移动XR Origin和Player Origin
            DynamicInputManager.instance.xROrigin.transform.position += Vector3.forward * moveAmount;
            playerOrigin.transform.position += Vector3.forward * moveAmount;
        }
    }
    public static void ZoomOut()
    {
        DepthOffset -= moveAmount;
        if (DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            // 向上移动XR Origin和Player Or=[\/
            DynamicInputManager.instance.xROrigin.transform.position -= Vector3.forward * moveAmount;
            playerOrigin.transform.position -= Vector3.forward * moveAmount;
        }
    }
    public static void AddOffset()
    {
        if (DynamicInputManager.instance != null && DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            // 获取局部的向上和前进方向
            Vector3 localUp = DynamicInputManager.instance.xROrigin.transform.up * HeightOffset*currentOS;
            Vector3 localForward = DynamicInputManager.instance.xROrigin.transform.forward * DepthOffset*currentOS;

            // 应用位置更新
            DynamicInputManager.instance.xROrigin.transform.position += localUp + localForward;
            playerOrigin.transform.position += localUp + localForward;
        }
        else
        {
            // 错误日志
            Debug.LogError("DynamicInputManager instance or origins are not set properly.");
        }
    }
    public static void DesaturateSwitch() {

        GameManager.instance.IsDesaturated = !GameManager.instance.IsDesaturated;
    }
    public static void HighContrastSwitch()
    {

        GameManager.instance.isColorEnhencedMode = ! GameManager.instance.isColorEnhencedMode;
    }
    public static void AdjustHeightBasedOnViewAngle()
    {
        if (DynamicInputManager.instance != null && DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            // 获取摄像机的前向向量
            Vector3 cameraForward = Camera.main.transform.forward;
            cameraForward.y = 0; // 移除Y分量以获取水平方向的向量

            // 计算视线与水平方向的夹角
            float angle = Vector3.Angle(cameraForward, Camera.main.transform.forward);

            // 检查视线是向上还是向下
            //float heightOffset = 0;
            if (Camera.main.transform.forward.y > 0) // 视线向上
            {
                HeightOffset = -Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
            }
            else // 视线向下
            {
                HeightOffset = Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
            }

            // 应用高度偏移，始终基于初始位置
            Vector3 newPosition = initialPlayerOriginPosition + (DynamicInputManager.instance.xROrigin.transform.up * HeightOffset*currentOS);
            playerOrigin.transform.position = newPosition;
            DynamicInputManager.instance.xROrigin.transform.position= newPosition;
            Debug.Log("新位置:"+newPosition +"初始位置:"+ initialPlayerOriginPosition + "高度差:"+HeightOffset);
        }
        else
        {
            Debug.LogError("DynamicInputManager instance or origins are not set properly.");
        }
    }


    public void SaveGameData()
    {
        if (selectedSaveSlot == -1 || AllSlotsEmpty())
        {
            selectedSaveSlot = 0; // 默认保存到第一个存档槽
        }

        // 更新保存日期为当前日期
        gameData.saveDate = System.DateTime.Now.ToString("yyMMddHHmm");

        string filePath = Application.persistentDataPath + "/" + saveSlots[selectedSaveSlot];
        string jsonData = JsonUtility.ToJson(gameData);
        File.WriteAllText(filePath, jsonData);
    }

    public void LoadGameData(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= saveSlots.Length) return; // 检查存档槽索引是否有效

        string filePath = Application.persistentDataPath + "/" + saveSlots[slotIndex];
        if (File.Exists(filePath))
        {
            string jsonData = File.ReadAllText(filePath);
            gameData = JsonUtility.FromJson<GameData>(jsonData);
            selectedSaveSlot = slotIndex; // 更新当前选定的存档槽
        }
        else
        {
            gameData = new GameData(); // 如果文件不存在，则创建新的GameData实例
        }
    }
    public void SelectSaveSlotAndLoadData(int slotIndex)
    {
        LoadGameData(slotIndex);
        // 这里可以添加加载后的逻辑，例如更新界面或通知玩家
    }
    private bool AllSlotsEmpty()
    {
        foreach (var slot in saveSlots)
        {
            if (File.Exists(Application.persistentDataPath + "/" + slot))
            {
                return false; // 找到一个存在的文件，返回false
            }
        }
        return true; // 所有槽位都空，返回true
    }
}
