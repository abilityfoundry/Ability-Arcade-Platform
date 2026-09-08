using UnityEngine;

public class SlowRotator : MonoBehaviour
{
    public Vector3 rotationAxis = Vector3.left;
    public float rotationSpeed = 5f;         

    void Update()
    {
        transform.Rotate(rotationAxis, rotationSpeed * Time.deltaTime, Space.Self);
    }
}
