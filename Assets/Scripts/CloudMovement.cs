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
    public bool canMove = false;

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
        if (isPaused) return;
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
    }

    public void UpdateCloudMove()
    {
       // Debug.Log("UpdateCloudMove called. Current level index: " + FlowerGameManager.Instance.currentLevelIndex);
        this.transform.position = OriginalPosition;
        canMove = FlowerGameManager.Instance.currentLevelIndex > 0;
        isPaused = false; // 确保不是暂停状态
       // Debug.Log($"Cloud canMove: {canMove}, isPaused: {isPaused}");
    }
}