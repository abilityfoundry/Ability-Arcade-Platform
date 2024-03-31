using UnityEngine;

public class CloudMovement : MonoBehaviour
{
    public Transform leftBoundary;
    public Transform rightBoundary;
    public Transform OriginalTransform;
    private float leftLimit;
    private float rightLimit;
    public float speed = 2.0f;
    private bool movingRight = true;
    private bool isPaused = false;
    public bool canMove = false;

    // Start is called before the first frame update
    void Start()
    {
        // 记录初始时左右边界的世界坐标
        leftLimit = leftBoundary.position.x;
        rightLimit = rightBoundary.position.x;
        OriginalTransform = this.transform;
    }

    // Update is called once per frame
    void Update()
    {
        if (!canMove) return;
        if (isPaused) return;
        if (movingRight)
        {
            transform.position += Vector3.right * speed * Time.deltaTime;
            // 使用固定的边界坐标来判断
            if (transform.position.x >= rightLimit)
            {
                movingRight = false;
            }
        }
        else
        {
            transform.position += Vector3.left * speed * Time.deltaTime;
            // 使用固定的边界坐标来判断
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

    public void UpdateCloudMove() {
        this.transform.position = OriginalTransform.position;
        if (FlowerGameManager.Instance.currentLevelIndex > 0)
        {
            canMove = true;
        }
        else {
            canMove = false;
          
        }

    }
}