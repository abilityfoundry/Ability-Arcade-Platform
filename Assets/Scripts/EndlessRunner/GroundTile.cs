using UnityEngine;

public class GroundTile : MonoBehaviour
{
    private GroundSpawner groundSpawner;
    public GameObject obstaclePrefab;
    public GameObject coinPrefab;
    public bool shouldSpawnObstacle = false;
    public int coinsPerGroup = 3;
    public float lowCoinHeight = 1f;
    public float highCoinHeight = 2f;
    public float coinSpacing = 2f;
    
    public float laneOffset = 2f;

    private bool hasObstacle = false;
    private static bool lastCoinWasHigh = false;

    public bool isStyleChangingTile = false;
    public bool isTunnelTile = false;
    [SerializeField]
    private bool isToggleTile = false;
    public static bool isOneLaneMode = false;
    private bool localOneLaneMode;
    public GameObject Tunnel;

    private bool targetOneLaneMode;

    private void Awake()
    {
        int tileIndex=++GroundSpawner.totalTilesSpawned;
        Debug.Log("Tile Index: " + tileIndex);
        groundSpawner=GroundSpawner.Instance;
        if (tileIndex % 20 == 0)
        {
            Debug.Log("Toggle Tile Activated"+tileIndex);
            isToggleTile = true;
            targetOneLaneMode = !isOneLaneMode;
            isOneLaneMode = targetOneLaneMode;
        }
         if (tileIndex % 70 == 0)
        {
            Debug.Log("Change Style Activated"+tileIndex);
            groundSpawner.shouldSpawnTunnel = true;
        }
        localOneLaneMode = isOneLaneMode;
    }

    void Start()
    {
        groundSpawner = GroundSpawner.Instance;
        if (groundSpawner == null)
        {
            Debug.LogError("groundSpawner instance is null!");
        }
        if(!isTunnelTile)
        {
        
      
        if (shouldSpawnObstacle && !isToggleTile)
        {
            obstaclePrefab = StyleManager.Instance.GetRandomObstaclePrefab();
            SpawnObstacle();
        }

        if (!isToggleTile)
        {
            coinPrefab = StyleManager.Instance.GetApplyingStyle().coinPrefab;
            SpawnCoins();
        }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if( other.CompareTag("Player"))
        {
            if (groundSpawner != null && CartGameManager.Instance.continuePlaying)
            {
                if(!isTunnelTile)
                {
                groundSpawner.SpawnTile();
                }

            }
            if(isToggleTile)
            {
                if (other.CompareTag("Player"))
                {
                    CartGameManager.Instance.ChangeCartLane(targetOneLaneMode);
                }
                if (CartGameManager.Instance.currentCartMovementMode == CartGameManager.CartMovementMode.DualLane)
                    {
                        UFOManager.Instance.ForceAllFlyAway();
                        EagleManager.Instance.ForceFlyAway();
                    }

            }
            if(isTunnelTile)
            {
              //
            }
            if(isStyleChangingTile)
            {
                if (other.CompareTag("Player"))
                {
                UFOManager.Instance.ForceAllFlyAway();
                EagleManager.Instance.ForceFlyAway();
                StyleManager.Instance.ApplyNextStyle();                
                EndTunnelController endTunnelController = FindObjectOfType<EndTunnelController>();
                if (endTunnelController != null){
                    endTunnelController.OpenDoor();
                }
                }
            }
           if(CartGameManager.Instance.currentCartMovementMode==CartGameManager.CartMovementMode.SingleLane&&!isTunnelTile)
           {
            switch (StyleManager.Instance.GetCurrentStyleName())
            {
                case "OuterSpace":
                    UFOManager.Instance.TrySpawnUFO();
                    break;
                case "Forest":
                    EagleManager.Instance.TrySpawnEagle();  
                    break;
                default:
                   
                    break;
            }   
           }
          
        }
    }

    private void OnTriggerExit(Collider other)
    {
         if( other.CompareTag("Player"))
         {
            if(groundSpawner != null && CartGameManager.Instance.continuePlaying)
                Destroy(gameObject, 5f);
         }
          if(isToggleTile)
            {
                if (other.CompareTag("Player"))
                {
                    
                }
            }
    }

    void SpawnObstacle()
{
    Transform spawnPoint = transform.GetChild(2).transform;
    
    if(localOneLaneMode)
    {

        Vector3 obstaclePos = new Vector3(0, spawnPoint.position.y + 0.5f, spawnPoint.position.z);
        Instantiate(obstaclePrefab, obstaclePos, Quaternion.identity, transform);
        hasObstacle = true;
    }
    else
    {
       
        bool spawnLeft = (Random.value < 0.5f);
        bool spawnRight = (Random.value < 0.5f);

        if (!spawnLeft && !spawnRight)
        {
            spawnLeft = true;
        }

        if (spawnLeft)
        {
            Vector3 obstaclePosLeft = new Vector3(-laneOffset, spawnPoint.position.y + 0.5f, spawnPoint.position.z);
            Instantiate(obstaclePrefab, obstaclePosLeft, Quaternion.identity, transform);
            hasObstacle = true;
        }

        if (spawnRight)
        {
            Vector3 obstaclePosRight = new Vector3(laneOffset, spawnPoint.position.y + 0.5f, spawnPoint.position.z);
            Instantiate(obstaclePrefab, obstaclePosRight, Quaternion.identity, transform);
            hasObstacle = true;
        }
    }
}


   void SpawnCoins()
{
   
    if (Random.value > 2f / 3f)
    {
        Transform spawnPoint = transform.GetChild(2).transform;
        float coinHeight = DetermineCoinHeight();

        if (localOneLaneMode)
        {
   
            SpawnCoinGroup(0, spawnPoint, coinHeight);
        }
        else
        {
  
            bool spawnLeft = (Random.value < 0.5f);
            bool spawnRight = (Random.value < 0.5f);

 
            if (!spawnLeft && !spawnRight)
            {
                spawnLeft = true;
            }

            if (spawnLeft)
            {
                SpawnCoinGroup(-laneOffset, spawnPoint, coinHeight);
            }
            if (spawnRight)
            {
                SpawnCoinGroup(laneOffset, spawnPoint, coinHeight);
            }
        }
    }
}

    
    float DetermineCoinHeight()
    {
        if (hasObstacle)
        {
            return highCoinHeight;
        }
        else
        {
            float chosenHeight = lastCoinWasHigh
                ? lowCoinHeight
                : (Random.value > 0.5f ? highCoinHeight : lowCoinHeight);
            lastCoinWasHigh = (chosenHeight == highCoinHeight);
            return chosenHeight;
        }
    }


    void SpawnCoinGroup(float laneX, Transform spawnPoint, float coinHeight)
    {
        for (int i = 0; i < coinsPerGroup; i++)
        {
            Vector3 coinPosition = new Vector3(
                laneX,
                spawnPoint.position.y + coinHeight,
                spawnPoint.position.z + i * coinSpacing - (coinsPerGroup - 1) * coinSpacing / 2
            );
            Instantiate(coinPrefab, coinPosition, Quaternion.identity, transform);
        }
    }
}
