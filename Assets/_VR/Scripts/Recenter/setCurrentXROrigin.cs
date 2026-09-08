using UnityEngine;
using Unity.XR.CoreUtils;

public class setCurrentXROrigin : MonoBehaviour
{
    private void Awake()
    {
        var origin = GetComponent<XROrigin>();
        if (origin != null)
        {
            GameManager.xrOriginTransform = origin.transform;
        }
        else
        {
            GameManager.xrOriginTransform = transform;
        }
    }
}
