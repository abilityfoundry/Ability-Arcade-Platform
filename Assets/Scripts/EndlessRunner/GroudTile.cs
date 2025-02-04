using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GroudTile : MonoBehaviour
{
    private GroundSpowner groundSpowner;
    public GameObject obstaclePrefab;
    public GameObject coinPrefab; 
    public bool shouldSpawnObstacle = false;
    public int coinsPerGroup = 3; 
    public float lowCoinHeight = 1f; 
    public float highCoinHeight = 2.5f; 
    public float coinSpacing = 2f;

    void Start()
    {
        groundSpowner = GroundSpowner.Instance;

        if (groundSpowner == null)
        {
            Debug.LogError("GroundSpowner instance is null!");
        }

        if (shouldSpawnObstacle)
        {
            SpawnObstacle();
        }

        SpawnCoins();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (groundSpowner != null)
        {
            groundSpowner.SpawnTile();
            Destroy(gameObject, 2f);
        }
    }

    void SpawnObstacle()
    {
        Transform spawnPoint = transform.GetChild(2).transform;
        Instantiate(obstaclePrefab, spawnPoint.position + new Vector3(0, 0.5f, 0), Quaternion.identity, transform);
    }

    void SpawnCoins()
    {
        Transform spawnPoint = transform.GetChild(2).transform;
        float coinHeight = (Random.value > 0.5f) ? highCoinHeight : lowCoinHeight; 

        for (int i = 0; i < coinsPerGroup; i++)
        {
            Vector3 coinPosition = spawnPoint.position + new Vector3(0, coinHeight, i * coinSpacing - (coinsPerGroup - 1) * coinSpacing / 2);
            Instantiate(coinPrefab, coinPosition, Quaternion.identity, transform);
        }
    }
}
