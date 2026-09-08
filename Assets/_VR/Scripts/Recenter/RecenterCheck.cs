using System.Collections;
using UnityEngine;

public class RecenterCheck : MonoBehaviour
{
    public float threshold = 40f;
    [SerializeField]
    private float Timer;
    float angle;
    public CanvasGroup canvasGroup;
    public float showDuration = 2.0f;
    public float hideDuration = 0.5f;
    [SerializeField]
    private bool isTextShown = false;
    public GameObject firstHUDButton;
    private Camera playerCamera;

    private void Awake()
    {
        playerCamera = Camera.main;
    }
    void Start()
    {
        Timer = 0;
        if (firstHUDButton != null)
        {
            var button = firstHUDButton.GetComponent<BaseButton>();
            if (button != null)
            {
                button.tag = XogoCopy.Get(XogoCopy.Key.Recenter);
            }
        }
    }

    void Update()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            if (playerCamera == null)
            {
                return;
            }
        }

        Vector3 currentForward = playerCamera.transform.forward;
        angle = Vector3.Angle(GameManager.initialForward, currentForward);

        if (angle > threshold)
        {
            Timer += Time.deltaTime;
            GameManager.isLookingAway = true;
            if (Timer > 5f && !isTextShown)
            {
                ShowRecenterText();
                GameManager.BufferButton(firstHUDButton);
                isTextShown = true;
                InputProfile.currentGameInputMode = InputProfile.GameInputMode.None;
            }
        }
        else
        {
            GameManager.isLookingAway = false;
            if (isTextShown)
            {
                HideRecenterText();
                GameManager.ReleaseBuffer();
                isTextShown = false;
            }
            Timer = 0;
        }

        if (GazeRay.HitsTag(playerCamera, 5f, "PauseUI"))
        {
            Timer = 0;
        }
    }

   

  

    public void ShowRecenterText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToFullAlpha(showDuration));
    }

    public void HideRecenterText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToZeroAlpha(hideDuration));
    }

    public IEnumerator FadeTextToFullAlpha(float time)
    {
        canvasGroup.alpha = 0;
        while (canvasGroup.alpha < 1.0f)
        {
            canvasGroup.alpha += Time.deltaTime / time;
            yield return null;
        }
    }

    public IEnumerator FadeTextToZeroAlpha(float time)
    {
        canvasGroup.alpha = 1;
        while (canvasGroup.alpha > 0.0f)
        {
            canvasGroup.alpha -= Time.deltaTime / time;
            yield return null;
        }
    }
}
