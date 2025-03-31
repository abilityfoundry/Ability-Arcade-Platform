using UnityEngine;

namespace Ursaanimation.CubicFarmAnimals
{
    public class AnimationController : MonoBehaviour
    {
        [Header("Animation Names")]
        public string idleAnimation = "idle";          // Idle动画名字（需要在Animator里有对应State）
        public string walkForwardAnimation = "walk_forward";
        public string walkBackwardAnimation = "walk_backwards";  // 视需要可用
        public string runForwardAnimation = "run_forward";       // 视需要可用
        public string turn90LAnimation = "turn_90_L";
        public string turn90RAnimation = "turn_90_R";
        public string trotAnimation = "trot_forward"; // 视需要可用
        public string sitToStandAnimation = "sit_to_stand";
        public string standToSitAnimation = "stand_to_sit";

        [Header("Roaming Settings")]
        public float roamRadius = 5f;      // 动物活动半径（以 Start 时的位置为中心）
        public float walkSpeed = 1.5f;     // 行走速度（若只想播动画，不想它真的移动，改小或改为0）
        public float minIdleTime = 2f;     // Idle 最短持续时间
        public float maxIdleTime = 5f;     // Idle 最长持续时间
        public float walkDuration = 3f;    // 每次行走的持续时间
        public float turnDuration = 1f;    // 每次转身动画的持续时间

        // 如果想让角色在转身动画期间真实旋转，可以用下列变量
        [Tooltip("真实转向时每次转身的角度")]
        public float turnAngle = 90f;      // turn_90_L/turn_90_R 对应的角度（左右各±90）

        private Animator animator;
        private Vector3 homePosition;      // “家”位置
        private Vector3 targetPosition;    // 走路时要去的目标点
        private float idleTimer;           // Idle计时
        private float currentIdleTime;     // 当前这一次 Idle 要持续多长时间

        private bool isWalking;
        private bool isTurning;

        // 用于转身动画时的真实旋转
        private float turnTimer = 0f;                 // 累计转身的时间
        private Quaternion initialRotation;           // 转身开始时的朝向
        private Quaternion targetRotation;            // 转完后的目标朝向

        void Start()
        {
            animator = GetComponent<Animator>();
            // 记录初始位置为“家”
            homePosition = transform.position;

            // 进入 Idle
            animator.Play(idleAnimation);

            // 随机一个 Idle 时间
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
