using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SetCastingCamera : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        ScreenStreamerUDP.Instance.captureCamera = this.gameObject.GetComponent<Camera>(); 
    }

   
}
