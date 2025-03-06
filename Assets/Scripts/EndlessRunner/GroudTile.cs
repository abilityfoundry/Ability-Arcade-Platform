using UnityEngine;

public class GroudTile : MonoBehaviour
{
    private GroundSpowner groundSpowner;
    public GameObject obstaclePrefab;
    public GameObject coinPrefab;
    public bool shouldSpawnObstacle = false;
    public int coinsPerGroup = 3;
    public float lowCoinHeight = 1f;
    public float highCoinHeight = 2f;
    public float coinSpacing = 2f;
    // Same laneOffset as in CartMovement
    public float laneOffset = 2f;

    private bool hasObstacle = false;
    private static bool lastCoinWasHigh = false;
    public static int globalTileCounter = 0;

    private bool isToggleTile = false;
    public static bool isOneLaneMode = false;
    

    private bool targetOneLaneMode;

    private void Awake()
    {
        globalTileCounter++;
        if (globalTileCounter % 20 == 0)
        {
            isToggleTile = true;
            targetOneLaneMode = !isOneLaneMode;
            isOneLaneMode = targetOneLaneMode;
        }
    }

    void Start()
    {
        groundSpowner = GroundSpowner.Instance;
        if (groundSpowner == null)
        {
            Debug.LogError("GroundSpowner instance is null!");
        }

        // Only spawn obstacles/coins if this is not a toggle tile.
        if (shouldSpawnObstacle && !isToggleTile)
        {
            SpawnObstacle();
        }

        if (!isToggleTile)
        {
            SpawnCoins();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if( other.CompareTag("Player"))
        {
            if (groundSpowner != null && CartGameManager.Instance.continuePlaying)
            {
                groundSpowner.SpawnTile();
            }
            // For toggle tiles, signal the player's mechanic change using the snapshot mode.
            if(isToggleTile)
            {
                if (other.CompareTag("Player"))
                {
                    CartGameManager.Instance.ChangeCartLane(targetOneLaneMode);
                }
                if (CartGameManager.Instance.currentCartMovementMode == CartGameManager.CartMovementMode.DualLane)
                    {
                        UFOManager.Instance.ForceAllFlyAway();
                    }

            }
           if(CartGameManager.Instance.currentCartMovementMode==CartGameManager.CartMovementMode.SingleLane)
           {
                UFOManager.Instance.TrySpawnUFO();
           }
          
        }
    }

    private void OnTriggerExit(Collider other)
    {
         if( other.CompareTag("Player"))
         {
            if(groundSpowner != null && CartGameManager.Instance.continuePlaying)
                Destroy(gameObject, 1f);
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
    
    if(isOneLaneMode)
    {
        // One-lane mode: spawn a single obstacle in the center.
        Vector3 obstaclePos = new Vector3(0, spawnPoint.position.y + 0.5f, spawnPoint.position.z);
        Instantiate(obstaclePrefab, obstaclePos, Quaternion.identity, transform);
        hasObstacle = true;
    }
    else
    {
        // Two-lane mode: spawn obstacles in left and/or right lanes.
        bool spawnLeft = (Random.value < 0.5f);
        bool spawnRight = (Random.value < 0.5f);

        // Ensure at least one lane gets an obstacle.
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

    /// <summary>
    /// Example: Spawns coins in each lane independently (randomly).
    /// You can adjust the random logic or spawn both lanes every time.
    /// </summary>
   void SpawnCoins()
{
    // Only spawn coins if random check passes (like original logic).
    if (Random.value > 2f / 3f)
    {
        Transform spawnPoint = transform.GetChild(2).transform;
        float coinHeight = DetermineCoinHeight();

        if (isOneLaneMode)
        {
            // In one-lane mode, spawn coins only in the center.
            SpawnCoinGroup(0, spawnPoint, coinHeight);
        }
        else
        {
            // Two-lane mode: decide randomly which lanes to spawn.
            bool spawnLeft = (Random.value < 0.5f);
            bool spawnRight = (Random.value < 0.5f);

            // Ensure at least one lane spawns coins.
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

    /// <summary>
    /// Determines whether coins spawn high or low, depending on obstacles and lastCoinWasHigh.
    /// </summary>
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

    /// <summary>
    /// Spawns a row (group) of coins in a single lane.
    /// </summary>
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
