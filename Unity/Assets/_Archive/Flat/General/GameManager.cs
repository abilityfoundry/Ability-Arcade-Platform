using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Non-VR stand-in for the VR project's persistent game state. Monster Mash
/// uses currency, level progress, background music, and the current item/button.
/// </summary>
public class GameManager : MonoBehaviour
{
    public GameData gameData = new GameData();

    public static GameManager instance;
    public static GameObject TTCControler;
    public static GameObject currentButton;
    public static GameObject currentItem;
    public static UIContainer CurrentPanel;
    public static bool isTTSOn;
    public static float HeightOffset;
    public static float DepthOffset;
    public static float MonsterMashOS = 1f;
    public static float MusicCafeOS = 1f;
    public static float CloudyGardenOS = 1.5f;
    public static float currentOS = 1f;
    public static float moveAmount = 0.3f;
    public static Transform xrOriginTransform;

    public event Action<int> OnCurrencyChanged;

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

    private AudioSource audioSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        TTCControler = null;
        currentButton = null;
        currentItem = null;
        CurrentPanel = null;
        isTTSOn = false;
        HeightOffset = 0f;
        DepthOffset = 0f;
        currentOS = 1f;
        xrOriginTransform = null;
    }

    private void Awake()
    {
        instance = this;
        if (gameData == null)
        {
            gameData = new GameData();
        }
        isTTSOn = false;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.loop = true;
        audioSource.playOnAwake = false;
    }

    public void SwitchBackgroundMusic(AudioClip newClip, float fadeDuration = 1f)
    {
        if (newClip == null || audioSource == null)
        {
            return;
        }
        StopAllCoroutines();
        StartCoroutine(SwitchMusicCoroutine(newClip, fadeDuration));
    }

    private IEnumerator SwitchMusicCoroutine(AudioClip newClip, float fadeDuration)
    {
        float startVolume = audioSource.volume;
        float duration = Mathf.Max(0.01f, fadeDuration);
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            audioSource.volume = Mathf.Lerp(startVolume, 0f, t / duration);
            yield return null;
        }
        audioSource.Stop();
        audioSource.clip = newClip;
        audioSource.volume = 0f;
        audioSource.Play();
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            audioSource.volume = Mathf.Lerp(0f, startVolume <= 0f ? 1f : startVolume, t / duration);
            yield return null;
        }
        audioSource.volume = startVolume <= 0f ? 1f : startVolume;
    }

    public void SaveGameData()
    {
        if (gameData == null)
        {
            return;
        }
        gameData.SaveTime = DateTime.UtcNow.ToString("o");
        PlayerPrefs.SetString("XogoGameData", JsonUtility.ToJson(gameData));
        PlayerPrefs.Save();
    }

    public void UpdateCurrency(int amount)
    {
        CurrentUserXogold += amount;
    }

    public static void AddOffset()
    {
        // VR moved the headset rig. A desktop camera is already placed in the scene.
    }

    public static void SwitchNarrator()
    {
        isTTSOn = !isTTSOn;
    }

    public static void SwitchNarrator(bool narrator)
    {
        isTTSOn = narrator;
    }
}
