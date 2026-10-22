using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class NoteMovement : MonoBehaviour
{
    public const float PerfectZoneRatio = 0.2f;
    public const float GreatZoneRatio = 0.6f;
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

    [Header("Grade Threshold Ratios")]
    public float perfectRatio = PerfectZoneRatio;
    public float greatRatio = GreatZoneRatio;
    public float goodRatio = GoodZoneRatio;

    private float activationLength;
    private float perfectY;
    private float _spawnTime;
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

    bool OutOfBoundCondition()
    {
        return rectTransform.anchoredPosition.y < MusicManager.Instance.HitZoneBottomY;
    }

    bool ActiveCondition()
    {
        float positionY = rectTransform.anchoredPosition.y;
        return positionY < MusicManager.Instance.HitZoneTopY &&
               positionY > MusicManager.Instance.HitZoneBottomY;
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
        float positionY = rectTransform.anchoredPosition.y;
        int feedback;

        float relativePosition = Mathf.Abs(positionY - perfectY) / (activationLength / 2f);

        if (relativePosition <= perfectRatio)
        {
            feedback = 3;
            Debug.Log("Perfect Hit!");
            HandlePerfectHit();
        }
        else if (relativePosition <= greatRatio)
        {
            feedback = 2;
            HandleGreatHit();
        }
        else if (relativePosition <= goodRatio)
        {
            feedback = 1;
            HandleGoodHit();
        }
        else
        {
            feedback = 0;
            Debug.Log(relativePosition+"/"+goodRatio);
            HandleMissHit();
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


