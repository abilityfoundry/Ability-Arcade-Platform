using UnityEngine;

public class Coin : MonoBehaviour
{
    public int coinValue = 1; 

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) 
        {
            CartGameManager.Instance.AddScore(coinValue);
            Destroy(gameObject);
        }
    }
}
