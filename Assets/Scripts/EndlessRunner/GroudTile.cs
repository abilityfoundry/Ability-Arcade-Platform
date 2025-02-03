using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GroudTile : MonoBehaviour
{
    private GroundSpowner groundSpowner;
    public GameObject obstaclePrefab;
    public bool shouldSpawnObstacle = false; 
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
}
