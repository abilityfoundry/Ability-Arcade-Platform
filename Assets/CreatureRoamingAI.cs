using UnityEngine;
using Controller;

[RequireComponent(typeof(CreatureMover))]
public class CreatureRoamingAI : MonoBehaviour
{
    private enum AIState { Idle, Move }

    [Header("Roaming Settings")]
    [Tooltip("The character roams within this radius, centered on its initial position.")]
    public float roamRadius = 5f;

    [Tooltip("Minimum and maximum duration of the Idle state.")]
    public float minIdleTime = 2f;
    public float maxIdleTime = 5f;

    [Tooltip("Duration of the Move state; after which it returns to Idle.")]
    public float moveTime = 3f;

    [Tooltip("Turning speed (degrees per second) used during the Move state.")]
    public float turnSpeed = 90f;

    [Header("Probability")]
    [Tooltip("Probability (0~1) of switching from Idle to Move; otherwise remains Idle.")]
    [Range(0f, 1f)]
    public float moveChance = 0.4f;

    private CreatureMover mover;
    private Vector3 homePosition;
    private AIState currentState;
    private float stateTimer;

    private Vector2 axis;
    private Vector3 lookTarget;
    private Vector3 wanderDir;

    void Start()
    {
        mover = GetComponent<CreatureMover>();
        homePosition = transform.position;
        EnterIdle();
    }

    void Update()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            if (currentState == AIState.Idle)
            {
                if (Random.value < moveChance) EnterMove();
                else EnterIdle();
            }
            else
            {
                EnterIdle();
            }
        }

        mover.SetInput(axis, lookTarget, false, false);

        if (currentState == AIState.Move)
        {
            UpdateTurning();
        }
    }

    private void EnterIdle()
    {
        currentState = AIState.Idle;
        stateTimer = Random.Range(minIdleTime, maxIdleTime);
        axis = Vector2.zero;
        lookTarget = transform.position;
    }

    private void EnterMove()
    {
        currentState = AIState.Move;
        stateTimer = moveTime;
        axis = new Vector2(0f, 1f);

        Vector2 randomCircle = Random.insideUnitCircle.normalized;
        wanderDir = new Vector3(randomCircle.x, 0f, randomCircle.y);
        lookTarget = homePosition + wanderDir * roamRadius;
    }

    private void UpdateTurning()
    {
        Vector3 dir = (lookTarget - transform.position).normalized;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRot,
                turnSpeed * Time.deltaTime
            );
        }
    }
}
