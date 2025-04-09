using UnityEngine;

public class EagleManager : MonoBehaviour
{
    public static EagleManager Instance;

    public GameObject eaglePrefab;
    public Transform hoverPoint;
    private EagleTargetController currentEagle;

    private void Awake()
    {
        Instance = this;
    }

    public void TrySpawnEagle()
    {
        if (currentEagle != null) return;
        if (StyleManager.Instance.GetCurrentStyleName() != "Forest") return;

        GameObject eagle = Instantiate(eaglePrefab, hoverPoint.position, Quaternion.identity);
        currentEagle = eagle.GetComponent<EagleTargetController>();
        if (currentEagle != null)
        {
            currentEagle.hoverPoint = hoverPoint;
        }
    }

    public void OnEagleDestroyed()
    {
        currentEagle = null;
    }

    public void ForceFlyAway()
    {
        if (currentEagle != null)
        {
            currentEagle.BeginFlyAway();
        }
    }
}
