using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GroundSpawner : MonoBehaviour
{
    public static GroundSpawner Instance;
   
    private Vector3 nextSpawnPoint;
    private Vector3 nextTerrainSpawnPoint;
    private int tilesSinceLastObstacle = 0;
    public int minTilesBeforeObstacle = 2;
    public float obstacleSpawnChance = 0.5f;
    public bool shouldSpawnTunnel = false;
    public int tunelLength = 15;
    public static int totalTilesSpawned = 0;

    private GameObject currentTile;
    private void Awake()
    {
        totalTilesSpawned = 0;
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SpawnTile()
    {
        GameObject Tile= StyleManager.Instance.GetApplyingStyle().GroundPrefab;
        GameObject temp = Instantiate(Tile, nextSpawnPoint, Quaternion.identity);
        currentTile = temp;
        if (temp.transform.childCount > 1)
        {
            nextSpawnPoint = temp.transform.GetChild(1).transform.position;
        }
        else
        {
            Debug.LogError("GroundTile prefab is missing required child objects!");
        }
       
        GroundTile GroundTile = temp.GetComponent<GroundTile>();
        if (GroundTile != null)
        {
            if (tilesSinceLastObstacle >= minTilesBeforeObstacle && Random.value < obstacleSpawnChance)
            {
                GroundTile.shouldSpawnObstacle = true;
                tilesSinceLastObstacle = 0;
            }
            else
            {
                GroundTile.shouldSpawnObstacle = false;
                tilesSinceLastObstacle++;
            }
        }

        if (shouldSpawnTunnel)
        {
           shouldSpawnTunnel = false;
           CreateTunnelTransition(tunelLength);
           
        }
    }
    public void SpawnTunnelTile(){
        GameObject Tile= StyleManager.Instance.GetCurrentStyle().tunnelTilePrefab;
        GameObject temp = Instantiate(Tile, nextSpawnPoint, Quaternion.identity);
        currentTile = temp;
        if (temp.transform.childCount > 1)
        {
            nextSpawnPoint = temp.transform.GetChild(1).transform.position;
        }
        else
        {
            Debug.LogError("GroundTile prefab is missing required child objects!");
        }
       
        GroundTile GroundTile = temp.GetComponent<GroundTile>();
        if (GroundTile != null)
        {
            GroundTile.isTunnelTile = true;
            if (tilesSinceLastObstacle >= minTilesBeforeObstacle && Random.value < obstacleSpawnChance)
            {
                GroundTile.shouldSpawnObstacle = true;
                tilesSinceLastObstacle = 0;
            }
            else
            {
               GroundTile.shouldSpawnObstacle = false;
                tilesSinceLastObstacle++;
            }
        }


    }
    public IEnumerator InitialSpawnTile()
    {
        for (int i = 0; i < 20; i++)
        {
            SpawnTile();
            yield return null;
        }
    }

    public void SpawnTunnel(bool isStyleChangingTile=false)
    {
       
        GameObject temp=Instantiate(StyleManager.Instance.GetCurrentStyle().tunnelPrefab, nextSpawnPoint, Quaternion.identity);
        SpawnTunnelTile();
        temp.transform.parent = currentTile.transform;
        if(isStyleChangingTile){
            GroundTile GroundTile = currentTile.GetComponent<GroundTile>();
            if (GroundTile != null)
            {
                GroundTile.isStyleChangingTile = true;
            }
        }
    }

      public void SpawnEndTunnel()
    {
       
        GameObject temp=Instantiate(StyleManager.Instance.GetCurrentStyle().endTunnelPrefab, nextSpawnPoint, Quaternion.identity);
        SpawnTunnelTile();
        temp.transform.parent = currentTile.transform;    
        
    }
    public void CreateTunnelTransition(int length, int styleIndex=-1)
    {
       StartCoroutine(TunnelTransition(length, styleIndex));
    }
    public IEnumerator TunnelTransition(int length, int styleIndex = -1)
{
    StyleManager.Instance.SetStyle(styleIndex);
    StyleManager.Instance.MarkNextStyleActive();

    Debug.Log("Creating Tunnel Transition with length: " + length);

   
    tunelLength = (length < 4) ? 4 : length;

  
    SpawnTunnel();
 
    yield return null;

  
    SpawnTunnel(true);
    yield return null;

    
    for (int i = 2; i < length - 1; i++)
    {
        SpawnTunnel();
        yield return null;  
    }

   
    SpawnEndTunnel();
    yield return null;  
}

}
