
using UnityEngine;

public class FishMovement : MonoBehaviour
{
    public float speed = 5.0f; // Movement speed
    public float movementRadius = 10.0f; // Radius of the fish movement area

    private Vector3 originalPosition; // Store the original school position
    private Vector3 targetPosition; // Target position

    private void Start()
    {
        originalPosition = transform.position; // Record the original school position at startup
        ChooseNewTarget();
    }

    private void Update()
    {
        MoveTowardsTarget();
        if (Vector3.Distance(transform.position, targetPosition) < 1.0f)
        {
            ChooseNewTarget();
        }
    }

    void MoveTowardsTarget()
    {
        float step = speed * Time.deltaTime; // Calculate the distance to move this frame
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, step);
    }

    void ChooseNewTarget()
    {
        // Choose a random target within a sphere around the original position
        targetPosition = originalPosition + Random.insideUnitSphere * movementRadius;
        targetPosition.y = originalPosition.y; // Keep the y coordinate fixed to prevent vertical movement

        // Turn the fish toward the new target
        transform.LookAt(targetPosition);
    }
}