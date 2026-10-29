using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class NoteMovement : MonoBehaviour
{
    // Half-heights of the timing bands, as fractions of the zone's half-height.
    // A fruit earns the innermost band that any of its visible pixels touch, so
    // Perfect is a thin line: the fruit itself is most of the zone's height.
    public const float PerfectZoneRatio = 0.12f;
    public const float GreatZoneRatio = 0.55f;
    public const float GoodZoneRatio = 1f;
    public Transform canvasTransform; 
    private float moveSpeed; 
    public AudioClip noteSound; 
    public int noteIndex; 
    private Transform contentPanel; 
    private Image noteImage; 
    private Sprite splashSprite;
    private Color noteColor;
    public Transform activationPoint, inactivationPoint; 
    public bool isActive = false;
    public bool isFinished = false;
    public float requiredTime;
    private RectTransform rectTransform;

    private float activationLength;
    private float perfectY;
    private float _spawnTime;
    private static readonly Dictionary<Sprite, Vector2> visibleRowsBySprite = new Dictionary<Sprite, Vector2>();
    public void SetContentPanel(Transform panel)
    {
        contentPanel = panel;
    }
    private void Awake()
    {
        _spawnTime = Time.time;
        splashSprite = this.GetComponent<Note>().Splash;
        noteColor = this.GetComponent<Note>().NoteColor;
        noteImage = GetComponentInChildren<Image>();
        activationPoint = MusicManager.Instance.activePosition;
        inactivationPoint = MusicManager.Instance.inactivePosition;
        rectTransform = GetComponent<RectTransform>();
        noteImage.DOFade(0, 0f);
        noteImage.DOFade(1, 0.3f);
        float activationY = MusicManager.Instance.HitZoneTopY;
        float inactivationY = MusicManager.Instance.HitZoneBottomY;
        activationLength = Mathf.Abs(activationY - inactivationY);
        perfectY = (activationY + inactivationY) / 2f;
    }

    private void Start()
    {
        
        canvasTransform = transform.parent.transform;

       
        float canvasHeight = canvasTransform.GetComponent<RectTransform>().rect.height;
        
      
        moveSpeed = canvasHeight / (requiredTime*MusicManager.Instance.requiredTimeScale) * 0.007f;



        
        transform.localRotation = Quaternion.identity;
        transform.localEulerAngles = Vector3.zero;

    }
    void Update()
    {

        if (ShouldSkipUpdate()) return;
        MoveNote();
        CheckActivation();
        CheckOutOfBounds();
    }
    bool ShouldSkipUpdate()
    {
        return GameManager.isLookingAway || GameManager.instance.checkRecenterOverrideInput();
    }
    void MoveNote()
    {
        Vector3 moveDirection = -transform.parent.up;
        transform.Translate(moveDirection * moveSpeed * Time.deltaTime, Space.World);
    }
 

    void CheckActivation()
    {
        if (ActiveCondition() && !isFinished && !isActive)
        {
            if (!isActive)
            {
                ActiveTone();
            }
          
          
        }
    }

    void CheckOutOfBounds()
    {
        if (OutOfBoundCondition() && isActive && !isFinished)
        {
            Debug.Log(gameObject.name + " Out of bound！");
            MissTone();
        }
    }

    // Out of bounds once the fruit's highest visible pixel has left the bottom of the zone.
    bool OutOfBoundCondition()
    {
        GetVisibleSpan(out _, out float top);
        return top < MusicManager.Instance.HitZoneBottomY;
    }

    bool ActiveCondition()
    {
        return IsTouchingHitZone();
    }

    /// <summary>True while any visible pixel of the fruit overlaps the timing zone.</summary>
    public bool IsTouchingHitZone()
    {
        GetVisibleSpan(out float bottom, out float top);
        return MusicManager.Instance.GradeForSpan(bottom, top) > 0;
    }

    /// <summary>
    /// Lowest and highest visible pixel of the fruit, in the note track's space (the same
    /// space as the zone markers). Uses the rendered Image rect, so every scale on the way
    /// is included, trimmed to the sprite's tight mesh so transparent margins do not count.
    /// </summary>
    public void GetVisibleSpan(out float bottom, out float top)
    {
        RectTransform image = noteImage.rectTransform;
        Rect rect = image.rect;
        Vector2 rows = VisibleRows(noteImage.sprite);
        Transform track = transform.parent;
        float a = track.InverseTransformPoint(image.TransformPoint(
            new Vector3(rect.center.x, rect.yMin + rect.height * rows.x, 0f))).y;
        float b = track.InverseTransformPoint(image.TransformPoint(
            new Vector3(rect.center.x, rect.yMin + rect.height * rows.y, 0f))).y;
        bottom = Mathf.Min(a, b);
        top = Mathf.Max(a, b);
    }

    // Bottom and top of the sprite's opaque area, as fractions of its rect height.
    static Vector2 VisibleRows(Sprite sprite)
    {
        if (sprite == null) return new Vector2(0f, 1f);
        if (visibleRowsBySprite.TryGetValue(sprite, out Vector2 rows)) return rows;

        Vector2[] vertices = sprite.vertices;
        float height = sprite.rect.height;
        if (vertices.Length == 0 || height <= 0f)
        {
            rows = new Vector2(0f, 1f);
        }
        else
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (Vector2 v in vertices)
            {
                // Sprite vertices are in units around the pivot; convert back to pixel rows.
                float row = v.y * sprite.pixelsPerUnit + sprite.pivot.y;
                min = Mathf.Min(min, row);
                max = Mathf.Max(max, row);
            }
            rows = new Vector2(Mathf.Clamp01(min / height), Mathf.Clamp01(max / height));
        }
        visibleRowsBySprite[sprite] = rows;
        return rows;
    }

    public void ActiveTone()
    {
        GameManager.currentItem = this.gameObject;
        isActive = true;
    }

    public void MissTone()
    {

        EvaluateGrade(wasPressed: false);
        if (GameManager.currentItem == this.gameObject)
        {
            GameManager.currentItem = null;
        }
        isActive = false;
        Debug.Log(this.gameObject.name + " cannot be hit, LastTuneFinished set to true");
        MissEffect();
        MusicManager.Instance.MissTune = true;
        MusicManager.Instance.LastTuneFinished = true;
        MusicManager.Instance.AddNoteMissedWithoutTap();
    }

   public int EvaluateGrade(bool wasPressed = true)
    {
        GetVisibleSpan(out float bottom, out float top);
        int feedback = MusicManager.Instance.GradeForSpan(bottom, top);
        // Analytics keep the old meaning: centre distance over the zone's half-height.
        float relativePosition = Mathf.Abs(rectTransform.anchoredPosition.y - perfectY) / (activationLength / 2f);

        switch (feedback)
        {
            case 3:
                Debug.Log("Perfect Hit!");
                HandlePerfectHit();
                break;
            case 2:
                HandleGreatHit();
                break;
            case 1:
                HandleGoodHit();
                break;
            default:
                Debug.Log(relativePosition + " outside the zone");
                HandleMissHit();
                break;
        }

        MusicHitZoneView view = MusicManager.Instance.HitZoneView;
        if (view != null)
        {
            view.PlayJudgement(feedback, (bottom + top) * 0.5f, top - bottom);
        }

        Note note = GetComponent<Note>();
        MusicManager.Instance.RecordNoteHit(new CafeNoteHitPayload
        {
            noteIndex = noteIndex,
            noteType = note != null ? note.noteType.ToString() : "",
            grade = feedback,
            timingError = relativePosition,
            reactionTimeSec = Time.time - _spawnTime,
            wasPressed = wasPressed,
            requiredTimeSec = requiredTime
        });

        return feedback;
    }

    void HandlePerfectHit()
    {
     
        Debug.Log("Perfect hit processing...");
    }

    void HandleGreatHit()
    {
       
        Debug.Log("Great hit processing...");
    }

    void HandleGoodHit()
    {
       
        Debug.Log("Good hit processing...");
    }
    void HandleMissHit()
    {

        Debug.Log("Miss hit ");
    }
    public void HitEffect()
    {
        if (GameManager.currentItem == this.gameObject)
        {
            GameManager.currentItem = null;
        }
        transform.DOScale(200f, 0.2f);
        noteImage.sprite = splashSprite;
        noteImage.color = noteColor;
        noteImage.DOFade(0, 0.3f).OnComplete(() => Destroy(gameObject));
    }

    public void MissEffect()
    {

        noteImage.DOFade(0, 0.5f).OnComplete(() => Destroy(gameObject));
    }
    Note FindDisplayNoteByIndex(int index)
    {
        foreach (Transform child in contentPanel)
        {
            Note note = child.GetComponent<Note>();
            if (note != null && note.noteIndex == index)
            {
                return note;
            }
        }
        return null;
    }

    public void PlayNoteSound() {
        AudioSource.PlayClipAtPoint(noteSound, Camera.main.transform.position);
        HitEffect();
        MusicManager.Instance.MissTune = false;
        MusicManager.Instance.LastTuneFinished = true;
        isFinished = true;
        Note displayNote = FindDisplayNoteByIndex(noteIndex);
        if (displayNote != null)
        {
            displayNote.RestoreOriginalColor();
            displayNote.isCompleted = true;
            MusicManager.Instance.CheckCompletionAndShowResults();
        }
     
    }
}


