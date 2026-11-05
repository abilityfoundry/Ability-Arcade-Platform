using UnityEngine;

public class FlowerWobble : MonoBehaviour
{
    public float boundaryOffset = 5.0f;  // Boundary offset
    public float speed = 3.0f;  // Movement speed
    public float wobbleAmount = 15.0f;  // Wobble amplitude
    public float wobbleSpeed = 10.0f;  // Wobble speed

    private float originalX;  // Initial X position
    private float leftBoundary;  // Calculated left boundary
    private float rightBoundary;  // Calculated right boundary
    private float direction = 1.0f;  // Movement direction
    private Quaternion originalRotation;  // Store the initial rotation
    private Vector3 originalPosition;
    void Start()
    {
        originalX = transform.position.x;
        originalRotation = transform.rotation;  // Store the initial rotation
        originalPosition = transform.position;
        leftBoundary = originalX - boundaryOffset;
        rightBoundary = originalX + boundaryOffset;
    }

    void Update()
    {
        // Update position using the current direction and speed
        transform.position += new Vector3(direction * speed * Time.deltaTime, 0, 0);

        // Wobble effect
        float wobble = Mathf.Sin(Time.time * wobbleSpeed) * wobbleAmount;
        transform.rotation = Quaternion.Euler(90, 0, wobble);

        // Check whether either boundary has been reached
        if (transform.position.x >= rightBoundary || transform.position.x <= leftBoundary)
        {
            // Reverse movement direction
            direction *= -1;
        }
    }

    // Public method to reset rotation
    public void ResetTransform()
    {
        transform.rotation = originalRotation;
        transform.position = originalPosition;
    }
    public void ResetRotation()
    {
        transform.rotation = originalRotation;
    
    }
}
