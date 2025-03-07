using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public GameObject explosionPrefab;
    public List<GameObject> rockPrefabs;
    private CartMovement cart;
    public AudioClip explosionClip;
    public AudioClip collisionClip;
void Start()
{
    cart = FindAnyObjectByType<CartMovement>();

    if (rockPrefabs.Count > 0)
    {
        int randomIndex = Random.Range(0, rockPrefabs.Count);
        GameObject selectedRock = Instantiate(rockPrefabs[randomIndex], transform.position, transform.rotation, transform);

        NormalizeScale(selectedRock, 1.5f); 
    }
}




void NormalizeScale(GameObject obj, float targetSize)
{
    Renderer renderer = obj.GetComponentInChildren<Renderer>();
    if (renderer != null)
    {
        Vector3 boundsSize = renderer.bounds.size;
        float maxDimension = Mathf.Max(boundsSize.x, boundsSize.y, boundsSize.z);

        if (maxDimension > 0)
        {
            float scaleFactor = targetSize / maxDimension;
            obj.transform.localScale = Vector3.one * scaleFactor;
        }

        
        AdjustPositionToGround(obj, renderer);
    }
}
void AdjustPositionToGround(GameObject obj, Renderer renderer)
{
  
    float bottomY = renderer.bounds.min.y;

  
    float adjustment = obj.transform.position.y - bottomY;

   
    obj.transform.position = new Vector3(obj.transform.position.x, obj.transform.position.y + adjustment, obj.transform.position.z);
}



    private void OnTriggerEnter(Collider other){
        if (other.CompareTag("Player"))
        {
            PlayCollision();
            CartGameManager.Instance.health -= 10;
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
