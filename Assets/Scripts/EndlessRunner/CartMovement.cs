using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CartMovement : MonoBehaviour
{
    public float targetSpeed = 10f;
    public float acceleration = 0f;
    public float initialAcceleration = 5f;
    public float jumpForce = 8f;
    
    public float extraGravity = 2f;

    private float currentSpeed = 0f;
    private Vector3 forwardDirection = Vector3.forward;
    private Rigidbody rb;
  

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("CartMovement requires a Rigidbody component.");
        }

        StartCoroutine(AccelerateToTargetSpeed());
    }

    void Update()
    {
        Vector3 movement = forwardDirection * currentSpeed * Time.deltaTime;
        transform.Translate(movement);

        currentSpeed += acceleration * Time.deltaTime;

      
    }

    void FixedUpdate()
    {
        if (rb.velocity.y < 0)
        {
            rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
        }
    }

    private IEnumerator AccelerateToTargetSpeed()
    {
        while (currentSpeed < targetSpeed)
        {
            currentSpeed += initialAcceleration * Time.deltaTime;

            if (currentSpeed > targetSpeed)
            {
                currentSpeed = targetSpeed;
            }

            yield return null;
        }
    }

    public void Jump()
    {
        if (rb != null && Mathf.Abs(rb.velocity.y) < 0.01f)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        
           
        }
    }

  
}
