using UnityEngine;
using DG.Tweening;

public class UFOController : MonoBehaviour
{
    public enum UFOState { Spawning, Standby, Attacking, FlyAway }
    public enum SpawnSide { Left, Right }
    public GameObject explosionPrefab;
    public UFOState currentState = UFOState.Spawning;
    public SpawnSide spawnSide;
    public Transform anchor;
    public Vector3 spawnLocalOffset;
    public float spawnScaleTime = 0.5f;
    public float spawnMoveTime = 1f;
    public float timeBeforeAttackMin = 5f;
    public float timeBeforeAttackMax = 10f;
    public float attackSpeed = 20f;
    public float flyAwaySpeed = 10f;
    public float flyAwayDistance = 30f;
    public float rotationSpeed = 60f;
    public int damageToPlayer = 15;

    public float driftRadius = 2f;
    public float driftMoveTime = 1.5f;
     public AudioClip explosionClip;
    public AudioClip collisionClip;

    
    float timeBeforeAttack;
    float standbyTimer;
    bool spawning = true;
    Vector3 startFlyAwayPos;
    Vector3 flyAwayDir;
    Transform player;
    Tween driftTween;

    public bool IsAttacking => currentState == UFOState.Attacking;
    public bool IsStandby => currentState == UFOState.Standby;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p) player = p.transform;
        if (anchor)
        {
            transform.SetParent(anchor, false);
            transform.localPosition = spawnLocalOffset;
            transform.localScale = Vector3.zero;
        }
        timeBeforeAttack = Random.Range(timeBeforeAttackMin, timeBeforeAttackMax);
        currentState = UFOState.Spawning;
        Sequence seq = DOTween.Sequence();
        seq.Append(transform.DOScale(Vector3.one, spawnScaleTime));
        seq.Append(transform.DOLocalMove(Vector3.zero, spawnMoveTime));
        seq.OnComplete(() =>
        {
            spawning = false;
            currentState = UFOState.Standby;
            standbyTimer = 0f;
            BeginStandbyDrift();
        });
    }

    void Update()
    {
        if (!player) return;
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
        switch (currentState)
        {
            case UFOState.Spawning:
                if (!spawning) currentState = UFOState.Standby;
                break;
            case UFOState.Standby:
                HandleStandby();
                break;
            case UFOState.Attacking:
               // HandleAttack();
                break;
            case UFOState.FlyAway:
                HandleFlyAway();
                break;
        }
    }

    void HandleStandby()
    {
        standbyTimer += Time.deltaTime;
        if (standbyTimer >= timeBeforeAttack) BeginAttack();
    }

    void HandleAttack()
    {
        transform.SetParent(null, true);
        var dir = (player.position - transform.position).normalized;
        transform.position += dir * attackSpeed * Time.deltaTime;
    }

    void HandleFlyAway()
    {
        transform.SetParent(null, true);
        transform.position += flyAwayDir * flyAwaySpeed * Time.deltaTime;
        var d = Vector3.Distance(startFlyAwayPos, transform.position);
        if (d >= flyAwayDistance) Destroy(gameObject);
    }

    void BeginStandbyDrift()
    {
        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
        driftTween = StartRandomDrift();
    }

    Tween StartRandomDrift()
    {
        var r = Random.insideUnitCircle * driftRadius;
        var target = new Vector3(r.x, 0f, r.y);
        return transform.DOLocalMove(target, driftMoveTime).SetEase(Ease.InOutSine).OnComplete(() =>
        {
            if (currentState == UFOState.Standby) driftTween = StartRandomDrift();
        });
    }

    public void BeginAttack()
    {
        currentState = UFOState.Attacking;
        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
    }

    public void BeginFlyAway()
    {
        if (currentState == UFOState.Standby)
        {
            if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
            currentState = UFOState.FlyAway;
            startFlyAwayPos = transform.position;
            flyAwayDir = spawnSide == SpawnSide.Left ? Vector3.left : Vector3.right;
        }
    }
public void BeginFlyAwayForced()
{
    if (currentState == UFOState.FlyAway) return;
    if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
    currentState = UFOState.FlyAway;
    transform.SetParent(null, true);
    startFlyAwayPos = transform.position;
    flyAwayDir = spawnSide == SpawnSide.Left ? Vector3.left : Vector3.right;
}
    
    void OnTriggerEnter(Collider o)
    {
        if (o.CompareTag("Player"))
        {
            PlayCollision();
            CartGameManager.Instance.health -= damageToPlayer;
            Destroy(gameObject);
        }
        else if (o.CompareTag("Bullet"))
        {
            CartGameManager.Instance.ufoKills++;
            CartGameManager.Instance.AddScore(500);
            PlayExplosion();
            Explode();
            Destroy(o.gameObject);
            Destroy(gameObject);
        }
    }
    void Explode()
{
    if (explosionPrefab != null)
    {
        Instantiate(explosionPrefab, transform.position, Quaternion.identity);
    }
}
    void OnDestroy()
    {
        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
    }

    public void PlayExplosion()
    {
        CartGameAudio.Instance.PlayClipAtPoint3D(explosionClip, transform.position);
    }

    public void PlayCollision()
    {
        CartGameAudio.Instance.PlayClipAtPoint3D(collisionClip, transform.position);
    }
}
