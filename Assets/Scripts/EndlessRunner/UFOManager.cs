using UnityEngine;

public class UFOManager : MonoBehaviour
{
    public static UFOManager Instance;

    public GameObject ufoPrefab;
    public Transform leftSpawnPoint;
    public Transform rightSpawnPoint;
    public float spawnScaleTime = 0.5f;
    public float spawnMoveTime = 1f;

    UFOController leftUFO;
    UFOController rightUFO;

    private void Awake()
    {
        Instance = this;
    }

    public void TrySpawnUFO()
    {
        float chance = 0.3f; 
        if (Random.value > chance) return; 
        if (leftUFO != null && rightUFO != null) return; 
        bool spawnLeft = DecideSpawnSide();
        if (spawnLeft)
        {
            if (!leftUFO) leftUFO = SpawnUFOAt(leftSpawnPoint, UFOController.SpawnSide.Left);
        }
        else
        {
            if (!rightUFO) rightUFO = SpawnUFOAt(rightSpawnPoint, UFOController.SpawnSide.Right);
        }
    }

    bool DecideSpawnSide()
    {
        if (!leftUFO && !rightUFO) return (Random.value < 0.5f);
        if (!leftUFO) return true;
        if (!rightUFO) return false;
        return false;
    }

    UFOController SpawnUFOAt(Transform spawnPoint, UFOController.SpawnSide side)
    {
        if (!ufoPrefab || !spawnPoint) return null;
        var obj = Instantiate(ufoPrefab, spawnPoint.position, spawnPoint.rotation);
        var c = obj.GetComponent<UFOController>();
        if (c)
        {
            c.spawnSide = side;
            c.anchor = spawnPoint;
            c.spawnScaleTime = spawnScaleTime;
            c.spawnMoveTime = spawnMoveTime;
        }
        return c;
    }
public void ForceAllFlyAway()
{
    if (leftUFO != null)
    {
        // 不管它是 Standby 还是 Attacking，都一起 FlyAway
        leftUFO.BeginFlyAwayForced();
    }
    if (rightUFO != null)
    {
        rightUFO.BeginFlyAwayForced();
    }
}

    public void OnUFODestroyed(UFOController ufo)
    {
        if (ufo == leftUFO) leftUFO = null;
        if (ufo == rightUFO) rightUFO = null;
    }
}
