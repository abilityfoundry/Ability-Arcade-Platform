using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.IO;
using System;
using System.Text;
using DG.Tweening.Core.Easing;
using static InputProfile;

/// <summary>
/// Must Awake before scene gameplay managers (PotGameManager, MusicManager, …)
/// that call <see cref="instance"/> from their own Awake. Flat Mash hosts
/// GameManager in the same scene as PotGameManager; without an explicit order,
/// SceneRoots put PotGameManager first and <c>instance</c> is still null.
/// After InputRuntime (-400) and GameplayBootstrap (-200); before managers (0).
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public GameData gameData;
    
    public static string currentClientId;
    public static string currentClientName;
    public static Sprite currentClientSprite;

    public int CurrentUserXogold
    {
        get => gameData != null ? gameData.Xogold : 0;
        set
        {
            if (gameData == null)
            {
                return;
            }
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
    private static GameObject focusedButton;
    public static GameObject currentButton
    {
        get => focusedButton;
        set
        {
            if (focusedButton == value)
            {
                return;
            }
            if (focusedButton != null)
            {
                focusedButton.GetComponent<BaseButton>()?.CancelCharge();
            }
            focusedButton = value;
        }
    }

    private AudioSource audioSource;
    private bool _hasStarted;
    /// <summary>
    /// Default BGM level on the Calibration GameManager AudioSource (m_Volume: 0.075).
    /// Flat scenes create GameManager without a serialized AudioSource; matching this
    /// keeps Music Cafe note SFX audible over the cafe bed.
    /// </summary>
    public const float DefaultBgmVolume = 0.075f;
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
    public static Transform xrOriginTransform; 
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

    /// <summary>
    /// Restores every static field to its declared default before a play session
    /// starts. Statics survive scene loads, and they also survive entering play mode
    /// when "Reload Domain" is turned off, which would otherwise carry stale
    /// references and settings from the previous run into the next one.
    /// Mirrors <c>GameManager.ResetStatics</c> in the Flat shell.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        currentClientId = null;
        currentClientName = null;
        currentClientSprite = null;
        instance = null;
        TTCControler = null;
        RecenterButtonBuffers.Clear();
        isLookingAway = false;
        currentButton = null;
        currentItem = null;
        CurrentPanel = null;
        recenterOverrideInput = false;
        isTTSOn = true;
        bufferedGameInputMode = GameInputMode.None;
        playerOrigin = null;
        playerOriginTransform = null;
        xrOriginTransform = null;
        initialForward = Vector3.zero;
        isARMode = false;
        HeightOffset = 0f;
        DepthOffset = 0f;
        MonsterMashOS = 1f;
        MusicCafeOS = 1f;
        CloudyGardenOS = 1.5f;
        currentOS = 1f;
        moveAmount = 0.3f;
        initialPlayerOriginPosition = Vector3.zero;
        isGuestMode = true;
    }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ResetOrigin();
            if (gameData == null)
            {
                gameData = new GameData();
            }
            if (!Narration.UsesUnityAccessibility && !Narration.UsesRealtimeSpeech &&
                TTCControler == null && OvertonePrefab != null)
            {
                TTCControler = GameObject.Instantiate(OvertonePrefab);
            }
            
            Debug.Log("Persistent Data Path: " + Application.persistentDataPath);
            EnsureAudioSource();
            if (TTCControler != null)
            {
                DontDestroyOnLoad(TTCControler);
            }
            DontDestroyOnLoad(this.gameObject);
            EnsurePersistenceConfigured();
            ApplyCurrentSaveToRuntime();
            Narration.Initialize();
        }
        else
        {
            Destroy(this.gameObject);
            return;
        }
        if (EventSystem.current != null)
        {
            currentButton = EventSystem.current.firstSelectedGameObject;
        }
    }

    private void Start()
    {
        _hasStarted = true;
    }

    private void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }

        // sceneLoaded is a static event, so leaving this attached would keep calling
        // back into a destroyed GameManager.
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }

    private void OnApplicationQuit()
    {
        GameplayAnalytics.OnWillLeaveScene();
    }

    private bool _persistenceConfigured;

    public void EnsurePersistenceConfigured()
    {
        if (_persistenceConfigured && GameplayAnalytics.Sessions != null)
        {
            return;
        }

        PersistenceBootstrap.EnsureForCurrentPlatform(gameObject);
        _persistenceConfigured = true;
    }

    /// <summary>
    /// Copies the shared PlayerSave into <see cref="gameData"/>. Never invents
    /// default progress when a current save already exists.
    /// </summary>
    public void ApplyCurrentSaveToRuntime()
    {
        PlayerSave save = GameplayAnalytics.CurrentSave;
        if (save == null)
        {
            if (!GameplayAnalytics.IsAuthenticated)
            {
                return;
            }

            if (CloudSyncHost.Instance != null && CloudSyncHost.Instance.IsIdentityPending)
            {
                return;
            }

            save = PersistenceBootstrap.LoadOrCreateCurrentSave();
        }

        if (save != null)
        {
            ApplyPlayerSave(save);
        }
    }

    public void LoadAuthenticatedPlayerSave()
    {
        if (!GameplayAnalytics.IsAuthenticated)
        {
            Debug.Log("Guest / unauthenticated: PlayerSave will not be loaded.");
            return;
        }

        PlayerSave save = PersistenceBootstrap.LoadOrCreateCurrentSave();
        if (save == null)
        {
            return;
        }

        currentClientId = save.playerId;
        ApplyPlayerSave(save);
        SyncRuntimeIntoPlayerSave();
        GameplayAnalytics.Saves?.Save(save);
        Debug.Log($"PlayerSave loaded for {save.playerId}");
        CloudSyncHost.Instance?.RequestFlush();
    }

    public void ApplyPlayerSave(PlayerSave save)
    {
        if (save == null)
        {
            return;
        }

        if (gameData == null)
        {
            gameData = new GameData();
        }

        GameDataPlayerSaveAdapter.ApplyToGameData(save, gameData);
        GameplayAnalytics.SetCurrentSave(save);

        if (save.settings != null)
        {
            XogoLocale.ApplySavedCode(save.settings.locale);
            Narration.SetEnabled(save.settings.ttsOn);
            isARMode = save.settings.arMode;
            IsDesaturated = save.settings.desaturated;
            isColorEnhencedMode = save.settings.contrastEnhanced;
            RaySelection.Enabled = save.settings.raySelection;
        }

        if (save.inputCalibration != null)
        {
            InputProfile.ApplySaved(save.inputCalibration);
        }

        OnCurrencyChanged?.Invoke(gameData.Xogold);
        CloudSyncHost.Instance?.ReportRuntimeHydration();
    }

    public void SyncRuntimeIntoPlayerSave()
    {
        PlayerSave save = GameplayAnalytics.CurrentSave;
        if (save == null)
        {
            if (!GameplayAnalytics.IsAuthenticated)
            {
                return;
            }

            save = PlayerSave.CreateNew(
                GameplayAnalytics.Identity.PlayerId,
                XogoPlatform.Current(),
                System.DateTime.UtcNow);
            GameplayAnalytics.SetCurrentSave(save);
        }

        if (gameData == null)
        {
            gameData = new GameData();
        }

        string now = XogoTime.ToIso(System.DateTime.UtcNow);
        if (string.IsNullOrEmpty(save.createdAt))
        {
            save.createdAt = now;
        }

        save.schemaVersion = XogoGameId.SchemaVersion;
        save.playerId = GameplayAnalytics.Identity.PlayerId;
        save.updatedAt = now;
        save.lastPlatform = XogoPlatform.Current();
        save.xogold = gameData.Xogold;
        save.unlockedItemIds = gameData.unlockedItems != null
            ? gameData.unlockedItems.ToArray()
            : new string[0];
        save.games.monsterMash.currentLevel = gameData.MonsterMashData != null
            ? gameData.MonsterMashData.CurrentLevel
            : 0;
        save.games.musicCafe.currentLevel = gameData.MusicCafeData != null
            ? gameData.MusicCafeData.CurrentLevel
            : 0;
        save.games.musicCafe.levelVariant = gameData.MusicCafeData != null
            ? gameData.MusicCafeData.MusicLevelVariant
            : 0;
        save.games.cloudyGarden.currentLevel = gameData.CloudyGardenData != null
            ? gameData.CloudyGardenData.CurrentLevel
            : 0;
        save.settings.locale = XogoLocale.CurrentCode();
        save.settings.ttsOn = isTTSOn;
        save.settings.arMode = isARMode;
        save.settings.desaturated = IsDesaturated;
        save.settings.contrastEnhanced = isColorEnhencedMode;
        save.settings.raySelection = RaySelection.Enabled;
        InputProfile.CaptureTo(save.inputCalibration);
        gameData.SaveTime = now;
        gameData.UserId = save.playerId;

        if (GameplayAnalytics.Sessions != null &&
            GameplayAnalytics.Sessions.Current != null &&
            GameplayAnalytics.Sessions.Current.IsOpen)
        {
            save.lastGame = GameplayAnalytics.Sessions.Current.game;
            save.lastPlayedAt = now;
        }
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
        if (playerOrigin == null)
        {
            return;
        }

        playerOriginTransform = playerOrigin.transform;
        initialForward = playerOriginTransform.forward;
        initialPlayerOriginPosition = playerOriginTransform.position - new Vector3(0, 1.6f, 0);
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
        currentOS = 1;
        if (GameSceneCatalog.TryGetGame(scene.name, out string game))
        {
            EnsurePersistenceConfigured();
            GameplayAnalytics.EnsureSession(game, GameplayAnalytics.CurrentLevelFor(game));
        }
    }

    public static void BufferButton(GameObject button)
    {
        bufferedGameInputMode = currentGameInputMode;
        currentGameInputMode = GameInputMode.None;
        RecenterButtonBuffers.Add(currentButton);
        currentButton = button;
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(currentButton);
        }
        var highlighted = currentButton != null ? currentButton.GetComponent<BaseButton>() : null;
        if (highlighted != null)
        {
            highlighted.Highlighted();
        }
        Narration.SpeakCurrentButton();
    }

    public static void ReleaseBuffer()
    {
        if (currentButton != null)
        {
            var current = currentButton.GetComponent<BaseButton>();
            if (current != null)
            {
                current.DeHighlighted();
            }
        }

        if (RecenterButtonBuffers.Count > 0)
        {
            currentButton = RecenterButtonBuffers[RecenterButtonBuffers.Count - 1];
            RecenterButtonBuffers.RemoveAt(RecenterButtonBuffers.Count - 1);
        }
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
        if (currentGameInputMode == GameInputMode.Regular)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(currentItem);
            }
        }
        else if (currentButton != null)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(currentButton);
            }
            var highlighted = currentButton.GetComponent<BaseButton>();
            if (highlighted != null)
            {
                highlighted.Highlighted();
            }
        }
        Narration.SpeakCurrentButton();
    }

    public static void SwitchNarrator()
    {
        Narration.SetEnabled(!isTTSOn);
        GameplayAnalytics.PersistSave();
    }

    public static void SwitchNarrator(bool narrator)
    {
        Narration.SetEnabled(narrator);
        GameplayAnalytics.PersistSave();
    }

    public void SwitchBackgroundMusic(AudioClip newClip, float fadeDuration = 1f)
    {
        if (newClip == null)
        {
            return;
        }

        try
        {
            EnsureAudioSource();
            if (audioSource == null)
            {
                Debug.LogWarning("[GameManager] SwitchBackgroundMusic skipped: AudioSource missing");
                return;
            }

            if (audioSource.clip == newClip)
            {
                return;
            }

            // Before GameManager.Start, fade coroutines started from another object's
            // Awake (Flat Mash) have thrown NullReferenceException on WebGL.
            if (!_hasStarted || !isActiveAndEnabled || !gameObject.activeInHierarchy)
            {
                ApplyBackgroundMusicImmediate(newClip);
                return;
            }

            StartCoroutine(SwitchMusicCoroutine(newClip, Mathf.Max(0.01f, fadeDuration)));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[GameManager] SwitchBackgroundMusic failed, applying immediately: " + e.Message);
            try
            {
                ApplyBackgroundMusicImmediate(newClip);
            }
            catch (Exception inner)
            {
                Debug.LogWarning("[GameManager] ApplyBackgroundMusicImmediate failed: " + inner.Message);
            }
        }
    }

    private void ApplyBackgroundMusicImmediate(AudioClip newClip)
    {
        EnsureAudioSource();
        if (audioSource == null || newClip == null)
        {
            return;
        }

        audioSource.Stop();
        audioSource.clip = newClip;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        // Preserve the GameManager AudioSource level (VR Calibration uses 0.075).
        // Forcing 1f here made Flat Music Cafe BGM drown out note SFX.
        if (normalizeBgmVolume)
        {
            audioSource.volume = normalizedBgmTarget;
        }
        audioSource.Play();
    }

    private void EnsureAudioSource()
    {
        if (audioSource != null)
        {
            return;
        }
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = true;
            audioSource.volume = DefaultBgmVolume;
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
        if (xrOriginTransform != null && playerOrigin != null)
        {
            xrOriginTransform.position += Vector3.up * moveAmount;
            playerOrigin.transform.position += Vector3.up * moveAmount;
        }
    }

    public static void LowerView()
    {
        HeightOffset -= moveAmount;
        if (xrOriginTransform != null && playerOrigin != null)
        {
            xrOriginTransform.position -= Vector3.up * moveAmount;
            playerOrigin.transform.position -= Vector3.up * moveAmount;
        }
    }

    public static void ZoomIn()
    {
        DepthOffset += moveAmount;
        if (xrOriginTransform != null && playerOrigin != null)
        {
            xrOriginTransform.position += Vector3.forward * moveAmount;
            playerOrigin.transform.position += Vector3.forward * moveAmount;
        }
    }

    public static void ZoomOut()
    {
        DepthOffset -= moveAmount;
        if (xrOriginTransform != null && playerOrigin != null)
        {
            xrOriginTransform.position -= Vector3.forward * moveAmount;
            playerOrigin.transform.position -= Vector3.forward * moveAmount;
        }
    }

    public static void AddOffset()
    {
        if (xrOriginTransform == null || playerOrigin == null)
        {
            return;
        }
        Vector3 localUp = xrOriginTransform.up * HeightOffset * currentOS;
        Vector3 localForward = xrOriginTransform.forward * DepthOffset * currentOS;
        xrOriginTransform.position += localUp + localForward;
        playerOrigin.transform.position += localUp + localForward;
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
        if (xrOriginTransform != null && playerOrigin != null)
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

            Vector3 newPosition = initialPlayerOriginPosition + (xrOriginTransform.up * HeightOffset * currentOS);
            playerOrigin.transform.position = newPosition;
            xrOriginTransform.position = newPosition;
            Debug.Log("New position: " + newPosition + " Initial position: " + initialPlayerOriginPosition + " Height offset: " + HeightOffset);
        }
        else
        {
            Debug.LogError("XR origin or player origin are not set properly.");
        }
    }

    public void SaveGameData()
    {
        if (isGuestMode || !GameplayAnalytics.IsAuthenticated)
        {
            Debug.Log("Guest mode: Game data will not be saved.");
            return;
        }

        SyncRuntimeIntoPlayerSave();
        if (GameplayAnalytics.CurrentSave != null && GameplayAnalytics.Saves != null)
        {
            GameplayAnalytics.Saves.Save(GameplayAnalytics.CurrentSave);
            Debug.Log($"PlayerSave written for {GameplayAnalytics.CurrentSave.playerId}");
            CloudSyncHost.Instance?.RequestFlush();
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
    public void UpdateCurrency(int amount, string reason = "")
    {
        CurrentUserXogold += amount;
        if (!string.IsNullOrEmpty(reason) || amount != 0)
        {
            GameplayAnalytics.XogoldChanged(amount, reason, CurrentUserXogold);
        }
    }

    public bool IsItemUnlocked(string itemId)
    {
        return gameData.unlockedItems.Contains(itemId);
    }
    public void UnlockItem(string itemId, int price = 0)
    {
        if (!gameData.unlockedItems.Contains(itemId))
        {
            gameData.unlockedItems.Add(itemId);
            GameplayAnalytics.ContentUnlocked(itemId, price, CurrentUserXogold);
            SaveGameData();
        }
    }

    public void QuitApplication() {
        Application.OpenURL("oculus://quit");
    }
}
