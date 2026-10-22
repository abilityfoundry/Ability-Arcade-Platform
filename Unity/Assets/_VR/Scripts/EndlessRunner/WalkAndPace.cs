using UnityEngine;
using System.Collections;

public class WalkAndPace : MonoBehaviour
{
    public float speed = 1.5f;
    public float distance = 5.0f;
    public float wobbleAmount = 5.0f;
    public float wobbleSpeed = 4.0f;
    public float rotationDuration = 0.5f;
    public float pauseDuration = 0.3f;

    private float direction = 1f;
    private float walkedDistance = 0f;
    private float startX;
    private float currentScaleX;
    private bool isTurning = false;
    private Vector3 baseRotation;

    void Start()
    {
        startX = transform.position.x;
        currentScaleX = transform.localScale.x;
        baseRotation = transform.eulerAngles;
    }

    void Update()
    {
        if (isTurning) return;

        float move = speed * direction * Time.deltaTime;
        transform.position += new Vector3(move, 0f, 0f);
        walkedDistance += Mathf.Abs(move);

        float wobble = Mathf.Sin(Time.time * wobbleSpeed) * wobbleAmount;
        transform.eulerAngles = new Vector3(baseRotation.x, baseRotation.y, baseRotation.z + wobble);

        if (walkedDistance >= distance)
        {
            StartCoroutine(TurnAround());
        }
    }

    IEnumerator TurnAround()
    {
        isTurning = true;

        yield return new WaitForSeconds(pauseDuration);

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
        walkedDistance = 0f;
        isTurning = false;
    }
}
