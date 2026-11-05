using UnityEngine;

namespace Ursaanimation.CubicFarmAnimals
{
    public class AnimationController : MonoBehaviour
    {
        [Header("Animation Names")]
        public string idleAnimation = "idle";          // Idle animation name (requires a matching Animator state)
        public string walkForwardAnimation = "walk_forward";
        public string walkBackwardAnimation = "walk_backwards";  // Available if needed
        public string runForwardAnimation = "run_forward";       // Available if needed
        public string turn90LAnimation = "turn_90_L";
        public string turn90RAnimation = "turn_90_R";
        public string trotAnimation = "trot_forward"; // Available if needed
        public string sitToStandAnimation = "sit_to_stand";
        public string standToSitAnimation = "stand_to_sit";

        [Header("Roaming Settings")]
        public float roamRadius = 5f;      // Roaming radius centered on the position at Start
        public float walkSpeed = 1.5f;     // Walking speed (reduce or set to 0 to play the animation with little or no movement)
        public float minIdleTime = 2f;     // Minimum idle duration
        public float maxIdleTime = 5f;     // Maximum idle duration
        public float walkDuration = 3f;    // Duration of each walk
        public float turnDuration = 1f;    // Duration of each turn animation

        // Use these variables to rotate the character during the turn animation
        [Tooltip("Angle of each physical turn")]
        public float turnAngle = 90f;      // Angle for turn_90_L/turn_90_R (left/right, +/-90 degrees)

        private Animator animator;
        private Vector3 homePosition;      // Home position
        private Vector3 targetPosition;    // Walking target position
        private float idleTimer;           // Idle timer
        private float currentIdleTime;     // Duration of the current idle period

        private bool isWalking;
        private bool isTurning;

        // Physical rotation during the turn animation
        private float turnTimer = 0f;                 // Elapsed turn time
        private Quaternion initialRotation;           // Orientation at the start of the turn
        private Quaternion targetRotation;            // Target orientation after the turn

        void Start()
        {
            animator = GetComponent<Animator>();
            // Record the initial position as home
            homePosition = transform.position;

            // Enter idle
            animator.Play(idleAnimation);

            // Choose a random idle duration
            currentIdleTime = Random.Range(minIdleTime, maxIdleTime);
        }

        void Update()
        {
            if (!isWalking && !isTurning)
            {
                idleTimer += Time.deltaTime;
                if (idleTimer >= currentIdleTime)
                {
                   
                    DecideNextBehavior();
                    idleTimer = 0f;
                    currentIdleTime = Random.Range(minIdleTime, maxIdleTime);
                }
            }
            else if (isWalking)
            {

                walkDuration -= Time.deltaTime;
                Vector3 direction = (targetPosition - transform.position);
                Vector3 flatDir = new Vector3(direction.x, 0f, direction.z).normalized;


                if (flatDir.sqrMagnitude > 0.001f)
                {
                    float rotationSpeed = 2f; 
                    Quaternion wantedRot = Quaternion.LookRotation(flatDir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, wantedRot, Time.deltaTime * rotationSpeed);
                }

                transform.Translate(Vector3.forward * walkSpeed * Time.deltaTime);

                if (walkDuration <= 0f || Vector3.Distance(transform.position, targetPosition) < 0.3f)
                {
                    StopWalking();
                }
            }
            else if (isTurning)
            {
                turnTimer += Time.deltaTime;
                float fraction = turnTimer / turnDuration;
                transform.rotation = Quaternion.Slerp(initialRotation, targetRotation, fraction);

                if (turnTimer >= turnDuration)
                {
                    StopTurning();
                }
            }
        }

        private void DecideNextBehavior()
        {
            float rnd = Random.value;
            if (rnd < 0.6f)
            {
                StartWalking();
            }
            else
            {
                StartTurning();
            }
        }

        private void StartWalking()
        {
            isWalking = true;
            walkDuration = 3f;
            animator.Play(walkForwardAnimation);
            Vector2 randomCircle = Random.insideUnitCircle * roamRadius;
            targetPosition = homePosition + new Vector3(randomCircle.x, 0f, randomCircle.y);
        }

        private void StopWalking()
        {
            isWalking = false;
            animator.Play(idleAnimation);
        }

        private void StartTurning()
        {
            isTurning = true;
            turnTimer = 0f;    
            bool turnLeft = Random.value < 0.5f;
            if (turnLeft)
            {
                animator.Play(turn90LAnimation);
                initialRotation = transform.rotation;
                targetRotation = transform.rotation * Quaternion.Euler(0f, -turnAngle, 0f);
            }
            else
            {
                animator.Play(turn90RAnimation);
                initialRotation = transform.rotation;
                targetRotation = transform.rotation * Quaternion.Euler(0f, turnAngle, 0f);
            }
        }

        private void StopTurning()
        {
            isTurning = false;
            animator.Play(idleAnimation);
        }
    }
}
