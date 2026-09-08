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
    
    [Header("Feedback Images")]
    public Image FeedbackImage; // 用于显示反馈图片的Image组件
    public Sprite goodHitSprite; // Good Hit 图片
    public Sprite greatHitSprite; // Great Hit 图片
    public Sprite perfectHitSprite; // Perfect Hit 图片（可以为null）
    public Sprite missSprite; // Miss 图片（可以为null）
    
    Vector3 originScale;
    void Awake()
    {
        originScale = FeedbackText.transform.localScale;
        initialPosition = GetComponent<RectTransform>().anchoredPosition;
        initialPositionEffect = Effect.GetComponent<RectTransform>().anchoredPosition;
        
        // 调试信息：检查组件和图片设置
        Debug.Log($"MusicButton初始化 - FeedbackImage: {FeedbackImage}");
        Debug.Log($"图片设置状态 - goodHitSprite: {goodHitSprite}, greatHitSprite: {greatHitSprite}");
        Debug.Log($"图片设置状态 - perfectHitSprite: {perfectHitSprite}, missSprite: {missSprite}");
        
        // 如果有FeedbackImage，也设置其初始缩放
        if (FeedbackImage != null)
        {
            FeedbackImage.transform.localScale = originScale;
            Debug.Log("FeedbackImage初始缩放设置完成");
        }
        else
        {
            Debug.LogWarning("FeedbackImage组件未设置！请在Inspector中拖拽一个Image组件到FeedbackImage字段");
        }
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
                    Sprite feedbackSprite = null;

                    switch (feedback)
                    {
                        case 1:
                            feedbackText = XogoCopy.Get(XogoCopy.Key.MusicGood);
                            feedbackColor = Color.green;
                            peakScale = 1.2f;
                            feedbackSprite = XogoLocalizedSprite.Resolve(goodHitSprite);
                            break;
                        case 2:
                            feedbackText = XogoCopy.Get(XogoCopy.Key.MusicGreat);
                            feedbackColor = Color.yellow;
                            peakScale = 1.3f;
                            feedbackSprite = XogoLocalizedSprite.Resolve(greatHitSprite);
                            break;
                        case 3:
                            feedbackText = XogoCopy.Get(XogoCopy.Key.MusicPerfect);
                            feedbackColor = Color.red;
                            peakScale = 1.4f;
                            feedbackSprite = XogoLocalizedSprite.Resolve(perfectHitSprite);
                            break;
                        default:
                            feedbackText = "Error";
                            feedbackColor = Color.white;
                            peakScale = 1.1f;
                            feedbackSprite = null;
                            break;
                    }

                    // 显示反馈 - 优先使用图片，如果没有图片则使用文本
                    ShowFeedback(feedbackSprite, feedbackText, feedbackColor, peakScale);
                    
                    effectImageComponent.color = noteComponent.NoteColor;

                    MusicManager.Instance.AddAttempts();
                    MusicManager.Instance.AddFeedback(feedback);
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
                    
                    // Miss情况的处理
                    ShowFeedback(XogoLocalizedSprite.Resolve(missSprite), XogoCopy.Get(XogoCopy.Key.MusicMiss), Color.white, 1.1f);
                    
                    MusicManager.Instance.AddAttempts();
                    MusicManager.Instance.AddFeedback(0);
                }
            }
        }
    }
    
    private void ShowFeedback(Sprite feedbackSprite, string fallbackText, Color feedbackColor, float peakScale)
    {
        // 调试信息
        Debug.Log($"ShowFeedback called - feedbackSprite: {feedbackSprite}, FeedbackImage: {FeedbackImage}, fallbackText: {fallbackText}");
        
        // 如果有图片且FeedbackImage组件存在，使用图片
        if (feedbackSprite != null && FeedbackImage != null)
        {
            Debug.Log("使用图片显示反馈");
            
            // 隐藏文本，显示图片
            if (FeedbackText != null) FeedbackText.gameObject.SetActive(false);
            FeedbackImage.gameObject.SetActive(true);
            
            FeedbackImage.sprite = feedbackSprite;
            FeedbackImage.color = Color.white; // 图片使用白色，保持原始颜色
            
            // 对图片应用动画
            FeedbackImage.transform.localScale = originScale;
            FeedbackImage.transform
                .DOScale(originScale * peakScale, 0.3f)
                .SetEase(Ease.OutBack)
                .OnComplete(() =>
                {
                    FeedbackImage.transform
                        .DOScale(Vector3.zero, 0.2f)
                        .SetDelay(0.5f)
                        .SetEase(Ease.InBack)
                        .OnComplete(() =>
                        {
                            FeedbackImage.gameObject.SetActive(false);
                        });
                });
        }
        else
        {
            // 使用文本作为fallback
            if (feedbackSprite == null)
            {
                Debug.Log("使用文本显示反馈 - 原因：feedbackSprite为null");
            }
            else if (FeedbackImage == null)
            {
                Debug.Log("使用文本显示反馈 - 原因：FeedbackImage组件为null");
            }
            
            if (FeedbackImage != null) FeedbackImage.gameObject.SetActive(false);
            if (FeedbackText != null) 
            {
                FeedbackText.gameObject.SetActive(true);
                FeedbackText.text = fallbackText;
                FeedbackText.color = feedbackColor;
                
                // 对文本应用动画
                FeedbackText.transform.localScale = originScale;
                FeedbackText.transform
                    .DOScale(originScale * peakScale, 0.3f)
                    .SetEase(Ease.OutBack)
                    .OnComplete(() =>
                    {
                        FeedbackText.transform
                            .DOScale(Vector3.zero, 0.2f)
                            .SetDelay(0.5f)
                            .SetEase(Ease.InBack)
                            .OnComplete(() =>
                            {
                                FeedbackText.gameObject.SetActive(true); // 保持文本激活状态以备下次使用
                            });
                    });
            }
        }
    }
}
