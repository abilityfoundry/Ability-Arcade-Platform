using System.Collections;
using System.Collections.Generic;

using UnityEngine;

public class PointerMovement : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (GameManager.currentItem.GetComponent<GameItems>().isSelectable)
        {
            this.transform.position = GameManager.currentItem.transform.position + new Vector3(0, 2.5f, -0.1f);
        }
       
    }
}
