using UnityEngine;

public class setCurrentXROrigin : MonoBehaviour
{
    private void Awake()
    {
        GameManager.xrOriginTransform = transform;
    }
}
