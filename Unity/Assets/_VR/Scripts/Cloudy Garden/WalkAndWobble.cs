using UnityEngine;
using System.Collections;

public class WalkAndWobble : MonoBehaviour
{
    public float speed = 3.0f;  // Forward speed
    public float distance = 5.0f;  // Distance traveled before turning
    public float wobbleAmount = 15.0f;  // Wobble amplitude
    public float wobbleSpeed = 10.0f;  // Wobble speed
    public float rotationDuration = 0.5f;  // Turn animation duration
    public float pauseDuration = 0.5f;  // Pause duration before turning
      // Store the initial rotation
    private Vector3 originalPosition;
    private Vector3 originalRotation;
    private float currentScaleX;  // Current scale.x value
    private float direction = 1;  // Start moving left
    private float totalDistanceTraveled = 0.0f;  // Total distance traveled
    private bool isTurning = false;
    public StandUpAnimation standUpAnimation;
    void Start()
    {
        originalRotation = transform.eulerAngles;
        currentScaleX = transform.localScale.x;  // Read and store the current scale.x value
        StartCoroutine(WalkRoutine());
    }

    IEnumerator WalkRoutine()
    {
        while (totalDistanceTraveled < distance)
        {
            if (!isTurning)
            {
                yield return StartCoroutine(WobbleMovement());
                if (totalDistanceTraveled >= distance)
                {
                    StartCoroutine(TurnAround());
                }
            }
            yield return null;
        }
    }

    IEnumerator WobbleMovement()
    {
        float startTime = Time.time;
        while (Time.time - startTime < 1.0f / wobbleSpeed)
        {
            float wobble = Mathf.Sin(Time.time * wobbleSpeed) * wobbleAmount;
            transform.eulerAngles = new Vector3(originalRotation.x, originalRotation.y, originalRotation.z + wobble);
            transform.position += Vector3.right * speed * direction * Time.deltaTime;
            totalDistanceTraveled += speed * Time.deltaTime;
            yield return null;
        }
        // Reset rotation
        transform.eulerAngles = originalRotation;
    }

    IEnumerator TurnAround()
    {
        isTurning = true;
        yield return new WaitForSeconds(pauseDuration);  // Pause briefly
        float time = 0;
        while (time < rotationDuration)
        {
            float newScaleX = Mathf.Lerp(currentScaleX, -currentScaleX, time / rotationDuration);
            transform.localScale = new Vector3(newScaleX, transform.localScale.y, transform.localScale.z);
            time += Time.deltaTime;
            yield return null;
        }
        currentScaleX = -currentScaleX;  // Update the current scale.x value
        transform.localScale = new Vector3(currentScaleX, transform.localScale.y, transform.localScale.z);  // Complete the turn
        direction *= -1;
        totalDistanceTraveled = 0;  // Reset the distance counter
        isTurning = false;
        StartCoroutine(WalkRoutine());  // Restart the walking loop
    }
}