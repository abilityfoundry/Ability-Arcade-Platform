using UnityEngine;
using System.Collections;

public class JumpAndTurn : MonoBehaviour
{
    public float speed = 3.0f;
    public float distance = 5.0f;
    public float jumpHeight = 1.0f;
    public float jumpDuration = 1.0f;
    public float pauseBetweenJumps = 1.0f;
    public float rotationDuration = 0.5f;
    public float pauseDuration = 0.5f;

    private Vector3 startPos;
    private float currentScaleX;
    private float direction = 1f;
    private bool isJumping = false;
    private float totalDistanceTraveled = 0.0f;

    void Start()
    {
        startPos = transform.position;
        currentScaleX = transform.localScale.x;
        float initialDelay = Random.Range(0f, pauseBetweenJumps);
        Invoke(nameof(StartJumping), initialDelay);
    }

    void StartJumping()
    {
        StartCoroutine(JumpRoutine());
    }

    IEnumerator JumpRoutine()
    {
        while (totalDistanceTraveled < distance)
        {
            if (!isJumping)
            {
                isJumping = true;
                yield return StartCoroutine(Jump());
                isJumping = false;

                float waitTime = pauseBetweenJumps + Random.Range(-0.2f, 0.2f);
                yield return new WaitForSeconds(Mathf.Max(0f, waitTime));
            }
            yield return null;
        }

        StartCoroutine(TurnAround());
    }

    IEnumerator Jump()
    {
        float elapsedTime = 0f;
        Vector3 jumpStartPos = transform.position;
        float randomHeight = jumpHeight * Random.Range(0.9f, 1.1f);

        while (elapsedTime < jumpDuration)
        {
            float height = Mathf.Sin(Mathf.PI * elapsedTime / jumpDuration) * randomHeight;
            float newX = jumpStartPos.x + (speed * direction * elapsedTime / jumpDuration);
            float z = startPos.z;

            transform.position = new Vector3(newX, startPos.y + height, z);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        float finalX = jumpStartPos.x + speed * direction * jumpDuration;
        transform.position = new Vector3(finalX, startPos.y, startPos.z);

        totalDistanceTraveled += speed * jumpDuration;
    }

    IEnumerator TurnAround()
    {
        float pause = pauseDuration + Random.Range(-0.2f, 0.2f);
        yield return new WaitForSeconds(Mathf.Max(0f, pause));

        float time = 0f;

        while (time < rotationDuration)
        {
            float newScaleX = Mathf.Lerp(currentScaleX, -currentScaleX, time / rotationDuration);
            transform.localScale = new Vector3(newScaleX, transform.localScale.y, transform.localScale.z);
            time += Time.deltaTime;
            yield return null;
        }

        currentScaleX = -currentScaleX;
        transform.localScale = new Vector3(currentScaleX, transform.localScale.y, transform.localScale.z);

        direction *= -1f;
        totalDistanceTraveled = 0f;
        startPos = transform.position;

        StartCoroutine(JumpRoutine());
    }
}
