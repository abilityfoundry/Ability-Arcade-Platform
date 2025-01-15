using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class MusicButton : MonoBehaviour
{
    private Vector2 initialPosition, initialPositionEffect;
    public float moveDistance = 5f;
    public Material normalMaterial;
    public Material glowMaterial;
    public Image buttonImage;
    public GameObject Effect;
    public TMP_Text FeedbackText;
    Vector3 originScale;
    void Awake()
    {
        originScale = FeedbackText.transform.localScale;
        initialPosition = GetComponent<RectTransform>().anchoredPosition;
        initialPositionEffect = Effect.GetComponent<RectTransform>().anchoredPosition;
    }

    public void AnimateButtonDown()
    {
        GetComponent<RectTransform>().anchoredPosition = new Vector2(initialPosition.x, initialPosition.y - moveDistance);
        Effect.GetComponent<RectTransform>().anchoredPosition = new Vector2(initialPositionEffect.x, initialPositionEffect.y - moveDistance);
        Effect.GetComponent<Animator>().Play("MusicButtonEffect", -1, 0);
        buttonImage.material = glowMaterial;
    }

    public void AnimateButtonUp()
    {
        GetComponent<RectTransform>().anchoredPosition = initialPosition;
        Effect.GetComponent<RectTransform>().anchoredPosition = initialPositionEffect;
        buttonImage.material = normalMaterial;
    }

    public void MusicGameButton()
    {
        if (!MusicManager.Instance.isReady)
        {
            MusicManager.Instance.isReady = true;
            MusicManager.Instance.ReadyPanel.GetComponent<ReadyPanel>().HitEffect();
            MusicManager.Instance.ReadyPanel.SetActive(false);
            MusicManager.Instance.ActiveTimer();
        }
        else
        {
            if (GameManager.currentItem && Effect)
            {
                Note noteComponent = GameManager.currentItem.GetComponent<Note>();
                Image effectImageComponent = Effect.GetComponent<Image>();

                if (noteComponent != null && effectImageComponent != null && MusicManager.Instance.continuePlaying)
                {
                    int feedback = GameManager.currentItem.GetComponent<NoteMovement>().EvaluateGrade();
                    GameManager.currentItem.GetComponent<NoteMovement>().PlayNoteSound();

                    string feedbackText = "";
                    Color feedbackColor = Color.white;
                    float peakScale = 1.0f;

                    switch (feedback)
                    {
                        case 1:
                            feedbackText = "Good Hit!";
                            feedbackColor = Color.green;
                            peakScale = 1.2f;
                            break;
                        case 2:
                            feedbackText = "Great Hit!";
                            feedbackColor = Color.yellow;
                            peakScale = 1.3f;
                            break;
                        case 3:
                            feedbackText = "Perfect Hit!";
                            feedbackColor = Color.red;
                            peakScale = 1.4f;
                            break;
                        default:
                            feedbackText = "Error";
                            feedbackColor = Color.white;
                            peakScale = 1.1f;
                            break;
                    }

                    FeedbackText.text = feedbackText;
                    FeedbackText.color = feedbackColor;
                    effectImageComponent.color = noteComponent.NoteColor;

                    MusicManager.Instance.AddAttempts();
                    MusicManager.Instance.AddFeedback(feedback);

                    // Scale-based animation (origin -> peak -> 0)
                    

                    // Start from originScale
                    FeedbackText.transform.localScale = originScale;

                    FeedbackText.transform
                        .DOScale(originScale * peakScale, 0.3f)
                        .SetEase(Ease.OutBack)
                        .OnComplete(() =>
                        {
                            // Go back to 0 instead of originScale
                            FeedbackText.transform
                                .DOScale(Vector3.zero, 0.2f)
                                .SetDelay(0.5f)
                                .SetEase(Ease.InBack);
                        });
                }
                else
                {
                    Debug.Log("Note Component or Image Component not found");
                }
            }
            else
            {
                if (Effect && Effect.GetComponent<Image>())
                {
                    Effect.GetComponent<Image>().color = Color.white;
                    FeedbackText.text = "Miss!";
                    MusicManager.Instance.AddAttempts();
                    MusicManager.Instance.AddFeedback(0);

                    // You can add a similar scale animation for "Miss!" if needed
                }
            }
        }
    }
}
