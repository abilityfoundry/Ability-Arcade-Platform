using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Unity.XR;
using Unity.XR.CoreUtils;
public class setCurrentXROrigin : MonoBehaviour
{
   // Start is called before the first frame update
    void Awake()
    {
        DynamicInputManager.instance.xROrigin = this.gameObject.GetComponent<XROrigin>();
        Debug.Log("设置XROrigin");
    }

    
}
