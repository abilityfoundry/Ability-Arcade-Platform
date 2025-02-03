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
    public string[] saveSlots; // Save slots
    public int selectedSaveSlot = -1; // Index of selected save slot
    public static GameManager instance; // Singleton instance
    public GameObject OvertonePrefab; // Prefab for Overtone
    public static GameObject TTCControler; // TTC controller instance

    public static List<GameObject> RecenterButtonBuffers = new List<GameObject>(); // List of buffered buttons
    public static bool isLookingAway; // Boolean indicating if the player is looking away
    [SerializeField] public static GameObject currentButton; // Current button selected

    private AudioSource audioSource; // Audio source for background music
    public static GameObject currentItem; // Current item selected
    public static UIContainer CurrentPanel; // Current UI panel

    public static bool recenterOverrideInput = false; // Boolean for recenter override input
    public static bool isTTSOn = true; // Boolean indicating if TTS is on
    public static bool bufferedGameMode; // Buffered game mode

    public static GameObject playerOrigin; // Player origin game object
    public static Transform playerOriginTransform; // Transform of player origin
    public static Vector3 initialForward; // Initial forward vector of player origin
    public static bool isARMode = false; // Boolean indicating if AR mode is on

    // Offsets for view in different games
    public static float HeightOffset = 0;
    public static float DepthOffset = 0;
    public static float MonsterMashOS = 1f;
    public static float MusicCafeOS = 1f;
    public static float CloudyGardenOS = 1.5f;
    public static float currentOS = 1;
    public static float moveAmount = 0.3f;

    public static Vector3 initialPlayerOriginPosition;

    public static bool isGuestMode = true;
    // Desaturation property with change event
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

    // Color enhancement property with change event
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
            //gameData = new GameData();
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
        bufferedGameMode = DynamicInputManager.isGameMode;
        DynamicInputManager.isGameMode = false;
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
        DynamicInputManager.isGameMode = bufferedGameMode;
        if (MusicManager.Instance)
        {
            DynamicInputManager.isOneTapMode = !MusicManager.Instance.completionPanel.activeSelf;
        }
        if (DynamicInputManager.isGameMode)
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
            audioSource.volume = Mathf.Lerp(0, startVolume, t / fadeDuration);
            yield return null;
        }
        audioSource.volume = startVolume;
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

            // 通知所有 UI 更新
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
