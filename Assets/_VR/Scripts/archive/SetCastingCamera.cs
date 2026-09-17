using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SetCastingCamera : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        if(WebRTCStreamer.Instance!=null)
        WebRTCStreamer.Instance.CaptureCamera = this.gameObject.GetComponent<Camera>();
#endif
    }

   
}
