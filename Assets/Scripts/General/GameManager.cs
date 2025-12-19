using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Unity.XR.CoreUtils;
using UnityEngine.SceneManagement;
using System.IO;
using System;
using System.Text;
using DG.Tweening.Core.Easing;
using static DynamicInputManager;

public class GameManager : MonoBehaviour
{
    public GameData gameData;
    
    public static string currentClientId;
    public static string currentClientName;
    public static Sprite currentClientSprite;

    public int CurrentUserXogold
    {
        get => gameData.Xogold;
        set
        {
            gameData.Xogold = Mathf.Max(0, value); 
            OnCurrencyChanged?.Invoke(gameData.Xogold);
        }
    }


    public AACData aacData;
    public string[] saveSlots; 
    public int selectedSaveSlot = -1; 
    public static GameManager instance; 
    public GameObject OvertonePrefab;
    public static GameObject TTCControler; 

    public static List<GameObject> RecenterButtonBuffers = new List<GameObject>(); 
    public static bool isLookingAway; 
    [SerializeField] public static GameObject currentButton;

    private AudioSource audioSource; 
    [Header("BGM Normalization")]
    public bool normalizeBgmVolume = false; // If enabled, fade-in targets normalized volume
    [Range(0f,1f)] public float normalizedBgmTarget = 0.6f; // Target volume when normalization is on
    public static GameObject currentItem; 
    public static UIContainer CurrentPanel; 

    public static bool recenterOverrideInput = false; 
    public static bool isTTSOn = true; 
    public static GameInputMode bufferedGameInputMode; 

    public static GameObject playerOrigin;
    public static Transform playerOriginTransform; 
    public static Vector3 initialForward;
    public static bool isARMode = false; 


    public static float HeightOffset = 0;
    public static float DepthOffset = 0;
    public static float MonsterMashOS = 1f;
    public static float MusicCafeOS = 1f;
    public static float CloudyGardenOS = 1.5f;
    public static float currentOS = 1;
    public static float moveAmount = 0.3f;

    public static Vector3 initialPlayerOriginPosition;

    public static bool isGuestMode = true;
 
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
            Debug.Log("SceneManager.sceneLoaded event subscribed");  
          ResetOrigin();
            if (TTCControler == null)
            {
                TTCControler = GameObject.Instantiate(OvertonePrefab);
            }
            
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

  
    public bool checkRecenterOverrideInput() {

        return (RecenterButtonBuffers.Count > 0);
    }
    public void SetCurrentButton(GameObject newButton)
    {
        currentButton = newButton;
        Debug.Log("Current button set to: " + currentButton.name);
    }

    public static void ResetOrigin()
    {
        playerOrigin = GameObject.Find("PlayerOrigin");
        playerOriginTransform = playerOrigin.transform;
        Debug.Log("New PlayerOrigin is" + playerOriginTransform.localPosition);
        initialForward = playerOriginTransform.forward;
        initialPlayerOriginPosition = playerOriginTransform.position - new Vector3(0, 1.6f, 0); // Store initial position
      
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log("GameManager OnsceneLoaded");
        playerOrigin = GameObject.Find("PlayerOrigin");
        if (playerOrigin != null)
        {
            ResetOrigin();
            Debug.Log("ResetOrigin successfully called after loading scene: " + scene.name);
        }
        else
        {
            Debug.LogError("PlayerOrigin not found in the new scene: " + scene.name);
        }
        currentOS = 1;
    }

    public static void BufferButton(GameObject button)
    {
        bufferedGameInputMode = currentGameInputMode;
        currentGameInputMode = GameInputMode.None;
        RecenterButtonBuffers.Add(currentButton);
        currentButton = button;
        EventSystem.current.SetSelectedGameObject(currentButton);
        currentButton.GetComponent<BaseButton>().Highlighted();
        if (isTTSOn)
            TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    public static void ReleaseBuffer()
    {
        Debug.Log("ReleaseBuffer,current button is" + RecenterButtonBuffers[RecenterButtonBuffers.Count - 1]);
        currentButton.GetComponent<BaseButton>().DeHighlighted();
        if (RecenterButtonBuffers.Count > 0)
        {
            currentButton = RecenterButtonBuffers[RecenterButtonBuffers.Count - 1];
        }
        RecenterButtonBuffers.Remove(currentButton);
        currentGameInputMode = bufferedGameInputMode;
        if (MusicManager.Instance)
        {
            if (MusicManager.Instance.completionPanel.activeSelf)
            {
                currentGameInputMode = GameInputMode.None;
            }
            else {

                currentGameInputMode = bufferedGameInputMode;
            }
        }
        if (currentGameInputMode ==GameInputMode.Regular)
        {
            EventSystem.current.SetSelectedGameObject(currentItem);
        }
        else
        {
            EventSystem.current.SetSelectedGameObject(currentButton);
            currentButton.GetComponent<BaseButton>().Highlighted();
        }
        if (isTTSOn)
            TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    public static void SwitchNarrator()
    {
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

    // Background music volume controls
    public float GetBackgroundMusicVolume()
    {
        return audioSource != null ? audioSource.volume : 1f;
    }

    public void SetBackgroundMusicVolume(float volume)
    {
        if (audioSource == null) return;
        audioSource.volume = Mathf.Clamp01(volume);
    }

    private IEnumerator SwitchMusicCoroutine(AudioClip newClip, float fadeDuration)
    {
        float startVolume = audioSource.volume;
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            audioSource.volume = Mathf.Lerp(startVolume, 0, t / fadeDuration);
            yield return null;
        }
        audioSource.Stop();
        audioSource.volume = startVolume;
        audioSource.clip = newClip;
        audioSource.Play();
        audioSource.volume = 0;
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            float target = normalizeBgmVolume ? normalizedBgmTarget : startVolume;
            audioSource.volume = Mathf.Lerp(0, target, t / fadeDuration);
            yield return null;
        }
        audioSource.volume = normalizeBgmVolume ? normalizedBgmTarget : startVolume;
    }

    public static void RaiseView()
    {
        HeightOffset += moveAmount;
        if (DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            DynamicInputManager.instance.xROrigin.transform.position += Vector3.up * moveAmount;
            playerOrigin.transform.position += Vector3.up * moveAmount;
        }
    }

    public static void LowerView()
    {
        HeightOffset -= moveAmount;
        if (DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            DynamicInputManager.instance.xROrigin.transform.position -= Vector3.up * moveAmount;
            playerOrigin.transform.position -= Vector3.up * moveAmount;
        }
    }

    public static void ZoomIn()
    {
        DepthOffset += moveAmount;
        if (DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            DynamicInputManager.instance.xROrigin.transform.position += Vector3.forward * moveAmount;
            playerOrigin.transform.position += Vector3.forward * moveAmount;
        }
    }

    public static void ZoomOut()
    {
        DepthOffset -= moveAmount;
        if (DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            DynamicInputManager.instance.xROrigin.transform.position -= Vector3.forward * moveAmount;
            playerOrigin.transform.position -= Vector3.forward * moveAmount;
        }
    }

    public static void AddOffset()
    {
        if (DynamicInputManager.instance == null)
        {
            Debug.LogError("DynamicInputManager.instance is null.");
        }
        else if (DynamicInputManager.instance.xROrigin == null)
        {
            Debug.LogError("DynamicInputManager.instance.xROrigin is null.");
        }
        else if (playerOrigin == null)
        {
            Debug.LogError("playerOrigin is null.");
        }
        else
        {
            Vector3 localUp = DynamicInputManager.instance.xROrigin.transform.up * HeightOffset * currentOS;
            Vector3 localForward = DynamicInputManager.instance.xROrigin.transform.forward * DepthOffset * currentOS;
            DynamicInputManager.instance.xROrigin.transform.position += localUp + localForward;
            playerOrigin.transform.position += localUp + localForward;
        }
    }

    public static void DesaturateSwitch()
    {
        GameManager.instance.IsDesaturated = !GameManager.instance.IsDesaturated;
    }

    public static void HighContrastSwitch()
    {
        GameManager.instance.isColorEnhencedMode = !GameManager.instance.isColorEnhencedMode;
    }

    public static void AdjustHeightBasedOnViewAngle()
    {
        if (DynamicInputManager.instance != null && DynamicInputManager.instance.xROrigin != null && playerOrigin != null)
        {
            Vector3 cameraForward = Camera.main.transform.forward;
            cameraForward.y = 0;
            float angle = Vector3.Angle(cameraForward, Camera.main.transform.forward);

            if (Camera.main.transform.forward.y > 0)
            {
                HeightOffset = -Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
            }
            else
            {
                HeightOffset = Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
            }

            Vector3 newPosition = initialPlayerOriginPosition + (DynamicInputManager.instance.xROrigin.transform.up * HeightOffset * currentOS);
            playerOrigin.transform.position = newPosition;
            DynamicInputManager.instance.xROrigin.transform.position = newPosition;
            Debug.Log("New position: " + newPosition + " Initial position: " + initialPlayerOriginPosition + " Height offset: " + HeightOffset);
        }
        else
        {
            Debug.LogError("DynamicInputManager instance or origins are not set properly.");
        }
    }

    public void SaveGameData()
    {
       
        if (isGuestMode)
        {
            Debug.Log("Guest mode: Game data will not be saved.");
            return;
        }

       
        string localFilePath = Application.persistentDataPath + "/" + currentClientId + ".json";

      
        gameData.SaveTime = DateTime.UtcNow.ToString("o");;

       
        try
        {
            string localJson = JsonUtility.ToJson(gameData, true); 
            System.IO.File.WriteAllText(localFilePath, localJson); 
            Debug.Log($"Game data saved locally at {localFilePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to save game data locally: {e.Message}");
            return;
        }

      
        try
        {
            byte[] jsonData = Encoding.UTF8.GetBytes(JsonUtility.ToJson(gameData)); 
            DataSyncHandler.instance.UploadGameData(jsonData);
            Debug.Log("Game data uploaded to the server.");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to upload game data to the server: {e.Message}");
        }
    }


   public static void UpdateCurrentUser(string clientId, string clientName, Sprite clientSprite)
        {
            currentClientId = clientId;
            currentClientName = clientName;
            currentClientSprite = clientSprite;

            if (UserProfileManager.instance != null)
            {
                UserProfileManager.instance.UpdateAllUIElements();
            }
        }
    public event Action<int> OnCurrencyChanged;
    public void UpdateCurrency(int amount)
    {
        CurrentUserXogold += amount;
    }

    public bool IsItemUnlocked(string itemId)
    {
        return gameData.unlockedItems.Contains(itemId);
    }
    public void UnlockItem(string itemId)
    {
        if (!gameData.unlockedItems.Contains(itemId))
        {
            gameData.unlockedItems.Add(itemId);
            SaveGameData();
        }
    }

    public void QuitApplication() {
        Application.OpenURL("oculus://quit");
    }
}
