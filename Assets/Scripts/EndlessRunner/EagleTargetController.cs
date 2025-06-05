using UnityEngine;
using DG.Tweening;

public class EagleTargetController : MonoBehaviour
{
    public enum EagleState { Appearing, Hovering, FlyAway }
    public EagleState currentState = EagleState.Appearing;

    [Header("Anchor & Spawn")]
    public Transform hoverPoint;
    public float appearScaleTime = 0.5f;

    [Header("Hover Behaviour")]
    public float hoverDuration = 15f;
    public float driftRadius = 1f;
    public float driftMoveTime = 1.5f;

    [Header("Fly‑away Behaviour")]
    public float flyAwaySpeed = 10f;
    public float flyAwayDestroyHeight = 100f;

    [Header("Scoring")]
    public int scoreOnHit = 300;
    public Transform targetCenter;
    public Transform targetRadius;

    [Header("FX")]
    public GameObject hitEffect;
    public AudioClip hitSound;

    float hoverTimer;
    bool isHit;
    Tween driftTween;
    Vector3 driftOffset;
    float baseX, baseY;

    void Start()
    {
        if (!hoverPoint)
        {
            Debug.LogError("EagleTargetController: hoverPoint not assigned.");
            enabled = false;
            return;
        }

        baseX = hoverPoint.position.x;
        baseY = hoverPoint.position.y;

        transform.position = new Vector3(baseX, baseY, hoverPoint.position.z);
        transform.localScale = Vector3.zero;

        transform.DOScale(Vector3.one * 300f, appearScaleTime)
                 .SetEase(Ease.OutBack)
                 .OnUpdate(FollowHoverPoint)
                 .OnComplete(() =>
                 {
                     currentState = EagleState.Hovering;
                     hoverTimer = 0f;
                     BeginDrift();
                 });
    }

    void Update()
    {
        switch (currentState)
        {
            case EagleState.Appearing:
            case EagleState.Hovering:
                FollowHoverPoint();
                break;

            case EagleState.FlyAway:
                transform.position += Vector3.up * flyAwaySpeed * Time.deltaTime;
                if (transform.position.y > flyAwayDestroyHeight)
                    Destroy(gameObject);
                break;
        }
    }

    void OnDestroy()
    {
        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
        transform.DOKill();
    }

    // ─────────────── Drifting ───────────────
    void BeginDrift()
    {
        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
        StartDriftLoop();
    }

    void StartDriftLoop()
    {
        Vector2 rnd = Random.insideUnitCircle * driftRadius;
        Vector3 target = new Vector3(rnd.x, 0f, rnd.y);

        driftTween = DOTween.To(() => driftOffset,
                                x => { driftOffset = x; FollowHoverPoint(); },
                                target,
                                driftMoveTime)
                            .SetEase(Ease.InOutSine)
                            .OnComplete(() => { if (currentState == EagleState.Hovering) StartDriftLoop(); });
    }

    void FollowHoverPoint()
    {
        if (!hoverPoint) return;
        float z = hoverPoint.position.z;
        transform.position = new Vector3(baseX, baseY, z) + driftOffset;
    }

    // ─────────────── Hit / Scoring ───────────────
    float GetMaxScoreRadius()
    {
        if (targetCenter && targetRadius)
            return Vector3.Distance(targetCenter.position, targetRadius.position);
        return 1.5f; // fallback
    }

    public void HandleHitWithArrow(Collider arrow)
{
    if (isHit) return;
    isHit = true;
    currentState = EagleState.FlyAway;

    Rigidbody rb = arrow.GetComponent<Rigidbody>();
    if (rb) rb.isKinematic = true;

    arrow.transform.SetParent(targetCenter);
    arrow.transform.position = arrow.transform.position;
    arrow.transform.rotation = arrow.transform.rotation;

    float dist = Vector3.Distance(arrow.transform.position, targetCenter.position);
    float radius = GetMaxScoreRadius();
    float ratio = dist / radius;

    int score = 0;

    if (ratio <= 0.1f)
        score = 1000;
    else if (ratio <= 0.3f)
        score = 800;
    else if (ratio <= 0.6f)
        score = 600;
    else if (ratio <= 1.0f)
        score = 300;
    else
        score = 0; 

    CartGameManager.Instance.AddScore(score);
    CartGameManager.Instance.eagleHits++;
    CartGameManager.Instance.eagleHitAccuracies.Add(ratio);

    Debug.Log($"Hit/Radius: {ratio:F2}, Score: {score}");
    FloatingTextManager.Instance.ShowFloatingText("+" + score, arrow.transform.position, Color.yellow, 50f, 1.8f, 10f);

    if (hitEffect) Instantiate(hitEffect, arrow.transform.position, Quaternion.identity);
    if (hitSound) CartGameAudio.Instance.PlayClipAtPoint3D(hitSound, arrow.transform.position);

    DOVirtual.DelayedCall(1.5f, BeginFlyAway);
}


    // ─────────────── State ───────────────
    public void BeginFlyAway()
    {
        if (currentState == EagleState.FlyAway) return;
        currentState = EagleState.FlyAway;

        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
        transform.DOKill();
    }

    // ─────────────── Debug ───────────────
    void OnDrawGizmosSelected()
    {
        if (targetCenter != null && targetRadius != null)
        {
            Gizmos.color = Color.yellow;
            float r = Vector3.Distance(targetCenter.position, targetRadius.position);
            Gizmos.DrawWireSphere(targetCenter.position, r);
        }
    }
}
