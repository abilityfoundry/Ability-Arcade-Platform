using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GroundSpowner : MonoBehaviour
{
    public static GroundSpowner Instance;
    public GameObject groundTile;
    private Vector3 nextSpawnPoint;
    private int tilesSinceLastObstacle = 0;
    public int minTilesBeforeObstacle = 2;
    public float obstacleSpawnChance = 0.5f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SpawnTile()
    {
        GameObject temp = Instantiate(groundTile, nextSpawnPoint, Quaternion.identity);
        if (temp.transform.childCount > 1)
        {
            nextSpawnPoint = temp.transform.GetChild(1).transform.position;
        }
        else
        {
            Debug.LogError("GroundTile prefab is missing required child objects!");
        }

        GroudTile groudTile = temp.GetComponent<GroudTile>();
        if (groudTile != null)
        {
            if (tilesSinceLastObstacle >= minTilesBeforeObstacle && Random.value < obstacleSpawnChance)
            {
                groudTile.shouldSpawnObstacle = true;
                tilesSinceLastObstacle = 0;
            }
            else
            {
                groudTile.shouldSpawnObstacle = false;
                tilesSinceLastObstacle++;
            }
        }
    }

    public void InitialSpawnTile()
    {
        for (int i = 0; i < 10; i++)
        {
            SpawnTile();
        }
    }
}
