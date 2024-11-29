using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class NoteMovement : MonoBehaviour
{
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
    public void SetContentPanel(Transform panel)
    {
        contentPanel = panel;
    }
    private void Awake()
    {
        splashSprite = this.GetComponent<Note>().Splash;
        noteColor = this.GetComponent<Note>().NoteColor;
        noteImage = GetComponentInChildren<Image>();
        activationPoint = MusicManager.Instance.activePosition;
        inactivationPoint = MusicManager.Instance.inactivePosition;
       
        noteImage.DOFade(0, 0f);
        noteImage.DOFade(1, 0.3f); 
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

        if (GameManager.isLookingAway|| GameManager.instance.checkRecenterOverrideInput())
        {
           
            return;

        }
        Vector3 moveDirection = -transform.parent.up;

       
        transform.Translate(moveDirection * moveSpeed * Time.deltaTime, Space.World);
        if (ActiveCondition()){
            if (!isFinished&&!isActive)
            {
                ActiveTone();
            }
          
          
        }
       
        if (OutOfBoundCondition())
        {
            if (isActive&&!isFinished)
            {
                Debug.Log(gameObject.name + "Out of bound！");
                MissTone();
               
            }
          
          //  
        }
    }

    bool OutOfBoundCondition()
    {
       
       return this.GetComponent<RectTransform>().anchoredPosition.y < inactivationPoint.GetComponent<RectTransform>().anchoredPosition.y;
    }
    bool ActiveCondition() {
        return (GetComponent<RectTransform>().anchoredPosition.y < activationPoint.GetComponent<RectTransform>().anchoredPosition.y) && (transform.GetComponent<RectTransform>().anchoredPosition.y > inactivationPoint.GetComponent<RectTransform>().anchoredPosition.y);
    }
  public void ActiveTone()
    {

        GameManager.currentItem = this.gameObject;
        isActive = true;
       
       
       
    }
    public void MissTone()
    {
     
        if (GameManager.currentItem == this.gameObject) {
            GameManager.currentItem = null;
        }
        isActive = false;
        Debug.Log(this.gameObject.name+"can not be hit,LastTuneFinished set to true");
        MissEffect();
        MusicManager.Instance.MissTune = true;
        MusicManager.Instance.LastTuneFinished = true;

       
       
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
       // Destroy(gameObject);
    }
}


