using System.Collections;
using UnityEngine;

/// <summary>
/// Controls the cart's forward movement, jumping, and lane switching.
/// The cart now spawns in a lane (left lane by default) and can switch lanes instantaneously.
/// </summary>
public class CartMovement : MonoBehaviour
{
    
    [Header("Movement Settings")]
    public float targetSpeed = 10f;
    public float acceleration = 0f;
    public float initialAcceleration = 5f;
    public float jumpForce = 8f;
    public GameObject bulletPrefab;


    [Header("Lane Switching Settings")]
    public float laneOffset = 2f;
    private int currentLane = 0; // Default spawn lane (left lane)
    
    public bool isTransitioning = false; 
    public float laneTransitionTime = 1f;
    [Header("Shooting Settings")]
    public AudioClip shootClip;
    public float shootCooldown = 0.8f;
    public float bulletSpeed = 30f;
    private float nextShootTime = 0f;
    [Header("Gravity Settings")]
    public float extraGravity = 2f;

    private float currentSpeed = 0f;
    private Vector3 forwardDirection = Vector3.forward;
    private Rigidbody rb;
    private float distanceTraveled = 0f;
    private Vector3 lastPosition;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("CartMovement requires a Rigidbody component.");
        }
        
        // Set Player tag for collision detection
        gameObject.tag = "Player";
        
        // Set initial horizontal position so the player spawns in a lane, not in the center.
        Vector3 lanePosition = new Vector3((currentLane * 2 - 1) * laneOffset, transform.position.y, transform.position.z);
        transform.position = lanePosition;
        lastPosition = transform.position;
    }

    void Update()
    {
        // Move the cart forward along the forwardDirection.
        Vector3 movement = forwardDirection * currentSpeed * Time.deltaTime;
        // Use World space to avoid affecting the lane position.
        transform.Translate(movement, Space.World);
        currentSpeed += acceleration * Time.deltaTime;

        // Update distance traveled.
        distanceTraveled += Vector3.Distance(transform.position, lastPosition);
        lastPosition = transform.position;
    }

    void FixedUpdate()
    {
        // Apply extra gravity when falling.
        if (rb.linearVelocity.y < 0)
        {
            rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
        }
    }

    /// <summary>
    /// Instantly switches lanes by toggling the currentLane and updating the cart's x-position.
    /// </summary>
    public void SwitchLane()
    {
        if(isTransitioning) return;
        CartGameManager.Instance.laneSwitchCount++;
        // Toggle lane: 0 becomes 1, and 1 becomes 0.
        currentLane = (currentLane == 0) ? 1 : 0;
        // Calculate target x position: left lane = -laneOffset, right lane = +laneOffset.
        Vector3 targetPosition = new Vector3((currentLane * 2 - 1) * laneOffset, transform.position.y, transform.position.z);
        // Set the position instantly.
        transform.position = targetPosition;
    }

     public void StartLaneTransition(bool oneLaneMode)
    {
        if (!isTransitioning)
        {
            StartCoroutine(LaneTransitionCoroutine(oneLaneMode));
        }
    }

    private IEnumerator LaneTransitionCoroutine(bool oneLaneMode)
    {
        isTransitioning = true;
        float elapsed = 0f;
        float startX = transform.position.x;
        float targetX = oneLaneMode ? 0f : -laneOffset; // default lane when reverting to two lanes is left lane

        while (elapsed < laneTransitionTime)
        {
            elapsed += Time.deltaTime;
            float newX = Mathf.Lerp(startX, targetX, elapsed / laneTransitionTime);
            transform.position = new Vector3(newX, transform.position.y, transform.position.z);
            yield return null;
        }
        transform.position = new Vector3(targetX, transform.position.y, transform.position.z);
        isTransitioning = false;
    }
 public void Shoot()
    {
       
        if (Time.time < nextShootTime) return;

        if (bulletPrefab == null)
        {
            Debug.LogError("Bullet Prefab is not assigned!");
            return;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("Main Camera not found!");
            return;
        }
        if(StyleManager.Instance.GetCurrentStyle().bulletPrefab!=null){
            bulletPrefab=StyleManager.Instance.GetCurrentStyle().bulletPrefab;
        }
   
        Vector3 shootPosition = transform.position;
        Vector3 shootDirection = mainCamera.transform.forward.normalized;
        Vector3 cartVelocity = transform.forward * 10f;
        Vector3 finalVelocity = cartVelocity + (shootDirection * bulletSpeed);
        CartGameAudio.Instance.PlayClipAtPoint3D(shootClip, shootPosition);
        GameObject bullet = Instantiate(bulletPrefab, shootPosition, Quaternion.identity);
        Rigidbody rb = bullet.GetComponent<Rigidbody>();
        CartGameManager.Instance.bulletsFired++;
        if (rb != null)
        {
            rb.linearVelocity = finalVelocity;
        }

        
        nextShootTime = Time.time + shootCooldown;
    }



    public void Jump()
    {
        if (rb != null && Mathf.Abs(rb.linearVelocity.y) < 0.01f)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
             CartGameManager.Instance.jumpCount++;
        }
    }

    /// <summary>
    /// Starts the acceleration coroutine to reach target speed.
    /// </summary>
    public void StartGame()
    {
        StartCoroutine(AccelerateToTargetSpeed());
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

    /// <summary>
    /// Returns the total distance traveled by the cart.
    /// </summary>
    public float GetDistanceTraveled()
    {
        return distanceTraveled;
    }

    public void StopGame()
    {
        currentSpeed = 0;
    }
}
