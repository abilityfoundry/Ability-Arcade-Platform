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
            if (GameManager.currentItem.GetComponent<Door>())
            {
                this.transform.position = GameManager.currentItem.GetComponent<Door>().fixedPointerPosition.position + new Vector3(0, 0.6f, -0.1f); 
            }
            else {
                this.transform.position = GameManager.currentItem.transform.position + new Vector3(0, 0.6f, -0.1f);

            }
        }
       
    }
}
