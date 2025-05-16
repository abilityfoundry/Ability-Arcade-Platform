using UnityEngine;

public class CloudMover : MonoBehaviour
{
    private Vector3 direction;
    private float speed;
    private float lifetime;
    private float spawnTime;

    public void Init(Vector3 moveDir, float moveSpeed, float life)
    {
        direction = moveDir.normalized;
        speed = moveSpeed;
        lifetime = life;
        spawnTime = Time.time;
    }

    void Update()
    {
        transform.position += direction * speed * Time.deltaTime;

        if (Time.time - spawnTime >= lifetime)
            Destroy(gameObject);
    }
}
