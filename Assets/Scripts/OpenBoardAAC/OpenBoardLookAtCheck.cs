// OpenBoardLookAtCheck.cs
//
// Show the AAC panel when the player gazes at it long enough, and restore
// the last highlighted OpenBoard button.
//
// Author: ChatGPT – 2025-06-04
// -----------------------------------------------------------------------

using System.Collections;
using UnityEngine;

public class OpenBoardLookAtCheck : MonoBehaviour
{
    // ─────────────── Inspector – gaze detection
    [Header("Gaze Settings")]
    public Transform cameraTransform;          // usually Camera.main.transform
    public float maxDistance     = 10f;        // ray-cast distance
    public float activationDelay = 0.3f;       // seconds to stare before showing UI

    // ─────────────── Inspector – fade
    [Header("Fade")]
    public float fadeInDuration  = 0.4f;
    public float fadeOutDuration = 0.4f;
    public CanvasGroup canvasGroup;            // the panel’s CanvasGroup

    // ─────────────── Inspector – optional fallback
    [Header("Optional Fallback")]
    public BaseButton inspectorFallbackButton; // drag-in if UI manager not ready

    // ─────────────── Private state
    private float stareTimer      = 0f;
    private bool  isPanelVisible  = false;
    private GameObject cachedButton = null;    // remember last highlighted OB button

    // ─────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Update()
    {
        bool shouldShow = IsUserStaringAtPanel();

        if (shouldShow != isPanelVisible)      // state changed → act once
        {
            if (shouldShow) ShowPanel();
            else            HidePanel();
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Return true if player has stared at an object tagged "PauseUI"
    /// for ≥ activationDelay seconds.</summary>
    private bool IsUserStaringAtPanel()
    {
        RaycastHit hit;
        if (Physics.Raycast(cameraTransform.position,
                            cameraTransform.forward,
                            out hit,
                            maxDistance))
        {
            if (hit.collider.CompareTag("PauseUI"))
            {
                stareTimer += Time.deltaTime;
                return stareTimer >= activationDelay;
            }
        }

        // miss or hit something else → reset timer
        stareTimer = 0f;
        return false;
    }

    // ─────────────────────────────────────────────────────────────────────
    private void ShowPanel()
    {
        isPanelVisible = true;
        StopAllCoroutines();
        StartCoroutine(FadeCanvasGroup(0f, 1f, fadeInDuration));

        // choose which button to buffer-highlight
        GameObject targetBtnGO = cachedButton;

        if (targetBtnGO == null)
        {
            // try UI manager’s default fallback
            if (OpenBoardUIManager.instance != null &&
                OpenBoardUIManager.instance.defaultFallbackBtn != null)
            {
                targetBtnGO =
                    OpenBoardUIManager.instance.defaultFallbackBtn.gameObject;
            }
            else if (inspectorFallbackButton != null)
            {
                targetBtnGO = inspectorFallbackButton.gameObject;
            }
        }

        if (targetBtnGO != null)
        {
            GameManager.BufferButton(targetBtnGO);
        }
    }

    private void HidePanel()
    {
        isPanelVisible = false;

        // remember where we were inside the AAC
        cachedButton = GameManager.currentButton;

        StopAllCoroutines();
        StartCoroutine(FadeCanvasGroup(1f, 0f, fadeOutDuration));

        GameManager.ReleaseBuffer();
        stareTimer = 0f;
    }

    // ─────────────────────────────────────────────────────────────────────
    private IEnumerator FadeCanvasGroup(float from, float to, float duration)
    {
        if (canvasGroup == null) yield break;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }

        canvasGroup.alpha = to;
    }
}
