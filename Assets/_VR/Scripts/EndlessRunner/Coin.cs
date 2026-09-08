using UnityEngine;
using DG.Tweening;

public class Coin : MonoBehaviour
{
    [Header("Effects")]
    public int coinValue = 10;     
    public int waterValue ;     
    public int healthValue ;   

    [Header("FX")]
    public AudioClip coinClip;

    private void Start()
    {
        
        transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);

       
        transform.DOScale(transform.localScale * 1.2f, 0.5f)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);

        
        float randomDuration = Random.Range(1.5f, 2.5f);
        float randomDelay = Random.Range(0f, 0.5f);
        transform.DOLocalRotate(new Vector3(0, 360f, 0), randomDuration, RotateMode.FastBeyond360)
            .SetRelative()
            .SetDelay(randomDelay)
            .SetLoops(-1, LoopType.Incremental)
            .SetEase(Ease.Linear);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (coinClip != null)
            {
                CartGameAudio.Instance.PlayClipAtPoint3D(coinClip, transform.position);
            }

            if (coinValue > 0)
            {
                CartGameManager.Instance.coinCount++;
                CartGameManager.Instance.AddScore(coinValue);
                FloatingTextManager.Instance.ShowFloatingText(
                    "+" + coinValue, transform.position, Color.yellow, 1.2f, 1.5f);
            }

            if (waterValue > 0)
            {
                CartGameManager.Instance.water =
                    Mathf.Min(100, CartGameManager.Instance.water + waterValue);
            }

            if (healthValue > 0)
            {
                CartGameManager.Instance.health =
                    Mathf.Min(100, CartGameManager.Instance.health + healthValue);
            }

            Destroy(gameObject); 
        }
    }
}
