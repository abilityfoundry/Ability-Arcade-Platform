using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public GameObject explosionPrefab;
    private CartMovement cart;
    public AudioClip explosionClip;
    public AudioClip collisionClip;
    public int healthDamage = 10; 
    void Start()
{
    cart = FindAnyObjectByType<CartMovement>();
}
    private void OnTriggerEnter(Collider other){
        if (other.CompareTag("Player"))
        {
            PlayCollision();
             CartGameManager.Instance.obstacleHits++;
            CartGameManager.Instance.takeHealthHit(healthDamage);
           
            Destroy(gameObject);
        }
        else if (other.CompareTag("Bullet"))
        {
            PlayExplosion();
            Explode();
            Destroy(gameObject);
            Destroy(other.gameObject);
        }
    }

    void Explode()
{
    if (explosionPrefab != null)
    {
        Instantiate(explosionPrefab, transform.position, Quaternion.identity);
    }

    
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
