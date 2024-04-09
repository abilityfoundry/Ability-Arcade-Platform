using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class NoteMovement : MonoBehaviour
{
    public Transform canvasTransform; // 引用Canvas Transform
    private float moveSpeed; // 音符的移动速度
    public AudioClip noteSound; // 音符的声音
    public int noteIndex; // 音符索引
    private Transform contentPanel; // 存储对展示区域的引用
    private Image noteImage; // 音符的Image组件
    private Sprite splashSprite;
    private Color noteColor;
    public Transform activationPoint, inactivationPoint; // 激活点，可以是一个空GameObject，放置在玩家需要按下按键的位置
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
       // Debug.Log("新音符生成");
        // 音符生成时的透明度从0到1的效果
        noteImage.DOFade(0, 0f);
        noteImage.DOFade(1, 0.3f); // 假设0.5秒内透明度从0变为1
    }
    public void HitEffect()
    {
        if (GameManager.currentItem == this.gameObject)
        {
            GameManager.currentItem = null;
        }// 音符成功击中时的放大和透明度降低效果
        transform.DOScale(200f, 0.2f);
        noteImage.sprite = splashSprite;
        noteImage.color = noteColor;
        noteImage.DOFade(0, 0.3f).OnComplete(() => Destroy(gameObject));
    }

    public void MissEffect()
    {
        // 音符未击中时继续向下滑动，透明度降低为0然后消失
      noteImage.DOFade(0, 0.5f).OnComplete(() => Destroy(gameObject));
    }
    private void Start()
    {
        // 确定Canvas Transform
        canvasTransform = transform.parent.transform;

        // 假设Canvas的高度为60单位，需要的时间为2秒
        float canvasHeight = canvasTransform.GetComponent<RectTransform>().rect.height;
        
        // 计算移动速度
        moveSpeed = canvasHeight / (requiredTime*MusicManager.Instance.requiredTimeScale) * 0.007f;

//        Debug.Log("移动速度为:" + moveSpeed);

        // 重置旋转
        transform.localRotation = Quaternion.identity;
        transform.localEulerAngles = Vector3.zero;

        // 开始变为Active的Coroutine
      //  StartCoroutine(BeActiveAfterDelay(timeRequired - 0.2f));
      //  StartCoroutine(BeInActiveAfterDelay(timeRequired+0.5f));
    }

    void Update()
    {

        if (GameManager.isLookingAway||GameManager.recenterOverrideInput)
        {
            Debug.Log("是否覆盖" + GameManager.recenterOverrideInput);
            return;

        }// 使用Canvas局部坐标系中的上方（up）的反方向作为移动方向
        Vector3 moveDirection = -transform.parent.up;

        // 让音符沿计算出的方向移动
        transform.Translate(moveDirection * moveSpeed * Time.deltaTime, Space.World);
        if (ActiveCondition()){
            if (!isFinished&&!isActive)
            {
                ActiveTone();
            }
          
          //  Debug.Log("已激活");
        }
        // 添加逻辑以判断何时销毁音符
        if (OutOfBoundCondition())
        {
            if (isActive&&!isFinished)
            {
                Debug.Log(gameObject.name + "出界！");
                MissTone();
               
            }
          
          //  
        }
    }

    bool OutOfBoundCondition()
    {
        // 示例条件：如果音符在某个特定的Y轴位置以下，则认为超出边界
       return this.GetComponent<RectTransform>().anchoredPosition.y < inactivationPoint.GetComponent<RectTransform>().anchoredPosition.y;
    }
    bool ActiveCondition() {
        return (GetComponent<RectTransform>().anchoredPosition.y < activationPoint.GetComponent<RectTransform>().anchoredPosition.y) && (transform.GetComponent<RectTransform>().anchoredPosition.y > inactivationPoint.GetComponent<RectTransform>().anchoredPosition.y);
    }
  public void ActiveTone()
    {
//        Debug.Log(gameObject.name + "激活");
        GameManager.currentItem = this.gameObject;
        isActive = true;
        //MusicManager.Instance.MissTune = true;
       
       
    }
    public void MissTone()
    {
     
        if (GameManager.currentItem == this.gameObject) {
            GameManager.currentItem = null;
        }
        isActive = false;
        Debug.Log(this.gameObject.name+"已不可被击中,LastTuneFinished设置为true");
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
//        Debug.Log(this.gameObject.name+"击中，可以生成下一个,LastTuneFinished设置为true");
        // 在展示区找到对应索引的音符并触发动画
        Note displayNote = FindDisplayNoteByIndex(noteIndex);
        if (displayNote != null)
        {
            // 假设有一个AnimateNote方法来执行放大再恢复的动画
            displayNote.AnimateNote();
            displayNote.RestoreOriginalColor();
            displayNote.isCompleted = true;
            MusicManager.Instance.CheckCompletionAndShowResults();
        }
       // Destroy(gameObject);
    }
}


