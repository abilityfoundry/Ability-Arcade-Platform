using UnityEngine;

public class CloudMovement : MonoBehaviour
{
    public Transform leftBoundary;
    public Transform rightBoundary;
    public Vector3 OriginalPosition;
    private float leftLimit;
    private float rightLimit;
    public float speed = 2.0f;
    private bool movingRight = true;
    private bool isPaused = false;
    private bool isFrozen = false;
    public bool canMove = false;

    public bool IsMoving => canMove && !isPaused && !isFrozen;

    // Start is called before the first frame update
    void Awake()
    {
       
        leftLimit = leftBoundary.position.x;
        rightLimit = rightBoundary.position.x;
        OriginalPosition = this.transform.position;
        Debug.Log(OriginalPosition);
    }

    // Update is called once per frame
    void Update()
    {
        if (!canMove) return;
        if (isPaused || isFrozen) return;
        if (movingRight)
        {
            transform.position += Vector3.right * speed * Time.deltaTime;
            
            if (transform.position.x >= rightLimit)
            {
                movingRight = false;
            }
        }
        else
        {
            transform.position += Vector3.left * speed * Time.deltaTime;
           
            if (transform.position.x <= leftLimit)
            {
                movingRight = true;
            }
        }


    }

    public void SwitchMovement()
    {
        if (!canMove) return;
        isPaused = !isPaused;
        FlowerGameManager.Instance.RecordCloudToggle(!isPaused, transform.position.x);
    }

    /// <summary>
    /// Holds the cloud while the game is paused, without touching the stop/start
    /// state the player chose, so it carries on as it was on resume.
    /// </summary>
    public void SetFrozen(bool frozen)
    {
        isFrozen = frozen;
    }

    public void UpdateCloudMove()
    {
        isFrozen = false;
       // Debug.Log("UpdateCloudMove called. Current level index: " + FlowerGameManager.Instance.currentLevelIndex);
        this.transform.position = OriginalPosition;
        canMove = FlowerGameManager.Instance.currentLevelIndex > 0;
        isPaused = false; // 确保不是暂停状态
       // Debug.Log($"Cloud canMove: {canMove}, isPaused: {isPaused}");
    }
}