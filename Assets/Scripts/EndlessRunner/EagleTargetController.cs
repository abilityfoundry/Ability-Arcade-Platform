using UnityEngine;
using DG.Tweening;

public class EagleTargetController : MonoBehaviour
{
    public enum EagleState { Appearing, Hovering, FlyAway }
    public EagleState currentState = EagleState.Appearing;

    public Transform hoverPoint;       
    public float appearScaleTime = 0.5f;
    public float hoverDuration = 10f;
    public float flyAwaySpeed = 10f;
    public int scoreOnHit = 300;

    public float driftRadius = 0f;
    public float driftMoveTime = 1.5f;

    public GameObject hitEffect;
    public AudioClip hitSound;

    float hoverTimer = 0f;
    bool isHit = false;
    Tween driftTween;
    public Transform targetCenter; 
    private void Start()
    {
      
        transform.position = hoverPoint.position;
        transform.localScale = Vector3.zero;

        transform.DOScale(new Vector3(30,30,30), appearScaleTime).SetEase(Ease.OutBack).OnComplete(() =>
        {
            currentState = EagleState.Hovering;
            hoverTimer = 0f;
            BeginDrift();
        });
    }

    private void Update()
    {
        switch (currentState)
        {
            case EagleState.Hovering:
                hoverTimer += Time.deltaTime;
                if (hoverTimer >= hoverDuration && !isHit)
                {
                    BeginFlyAway();
                }
                break;
            case EagleState.FlyAway:
                transform.position += Vector3.up * flyAwaySpeed * Time.deltaTime;
                if (transform.position.y > 100f) Destroy(gameObject);
                break;
        }
    }

    void BeginDrift()
    {
        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
        driftTween = StartDriftLoop();
    }

    Tween StartDriftLoop()
    {
        Vector2 offset2D = Random.insideUnitCircle * driftRadius;
        Vector3 target = hoverPoint.position + new Vector3(offset2D.x, 0, offset2D.y);

        return transform.DOMove(target, driftMoveTime)
            .SetEase(Ease.InOutSine)
            .OnComplete(() =>
            {
                if (currentState == EagleState.Hovering)
                    driftTween = StartDriftLoop();
            });
    }
 

public void CalculateScoreFromHit(Vector3 hitPoint)
{
    float distance = Vector3.Distance(hitPoint, targetCenter.position);

    float maxDistance = 1.5f;
    float normalized = Mathf.Clamp01(1f - (distance / maxDistance));

    int score = Mathf.RoundToInt(Mathf.Lerp(100, 300, normalized)); 

    CartGameManager.Instance.AddScore(score);
    Debug.Log($"Hit Distance: {distance:F2},Score: {score}");

   
    HitByArrow(); 
}
    public void HitByArrow()
    {
        if (isHit) return;
        isHit = true;
        currentState = EagleState.FlyAway;

        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();

        if (hitEffect != null)
            Instantiate(hitEffect, transform.position, Quaternion.identity);

        if (hitSound != null)
            CartGameAudio.Instance.PlayClipAtPoint3D(hitSound, transform.position);

        CartGameManager.Instance.AddScore(scoreOnHit);
    }

    public void BeginFlyAway()
    {
        currentState = EagleState.FlyAway;
        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
        transform.DOKill(); 
    }

    void OnDestroy()
    {
        if (driftTween != null && driftTween.IsActive()) driftTween.Kill();
    }

   public void HandleHitWithArrow(Collider arrowCollider)
{
    if (isHit) return;
    isHit = true;
    currentState = EagleState.FlyAway;

   
    Rigidbody rb = arrowCollider.GetComponent<Rigidbody>();
    if (rb) rb.isKinematic = true;

    
    arrowCollider.transform.SetParent(targetCenter); 
    arrowCollider.transform.position = arrowCollider.transform.position; 
    arrowCollider.transform.rotation = arrowCollider.transform.rotation;

    
    float distance = Vector3.Distance(arrowCollider.transform.position, targetCenter.position);
    float maxDistance = 1.5f;
    float normalized = Mathf.Clamp01(1f - (distance / maxDistance));
    int score = Mathf.RoundToInt(Mathf.Lerp(100, 300, normalized));

    CartGameManager.Instance.AddScore(score);
    Debug.Log($"🎯 命中距離 {distance:F2}，得分：{score}");

    if (hitEffect != null)
        Instantiate(hitEffect, arrowCollider.transform.position, Quaternion.identity);

    if (hitSound != null)
        CartGameAudio.Instance.PlayClipAtPoint3D(hitSound, arrowCollider.transform.position);

   
    DOVirtual.DelayedCall(1.5f, () =>
    {
        BeginFlyAway();
    });
}
}
