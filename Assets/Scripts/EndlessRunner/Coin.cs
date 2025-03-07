using UnityEngine;

public class Coin : MonoBehaviour
{
    public int coinValue = 10; 
    public AudioClip coinClip;
    private void OnTriggerEnter(Collider other)
    {
       if (other.CompareTag("Player"))
       {
            CartGameAudio.Instance.PlayClipAtPoint3D(coinClip, transform.position);
            CartGameManager.Instance.AddScore(coinValue);
            Destroy(gameObject);
    }
    }
}
