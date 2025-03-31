using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class EndTunnelController : MonoBehaviour
{
    public void OpenDoor(){
        this.gameObject.GetComponent<Animator>().Play("EndTunnelOpen");
    }
}
