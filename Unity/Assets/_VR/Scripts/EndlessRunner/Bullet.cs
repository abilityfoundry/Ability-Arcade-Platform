using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float lifetime = 3f;
    public float rotationSpeed = 360f; 
    private Rigidbody rb;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Set forward direction once
        transform.forward = rb.linearVelocity.normalized;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
       
        transform.Rotate(0, 0, rotationSpeed * Time.deltaTime, Space.Self);
    }
}