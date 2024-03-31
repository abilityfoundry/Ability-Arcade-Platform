using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FlowerBloom : MonoBehaviour
{
    // declaring the Animator component (which you need to add to this gameobject, and assign it into the "flowerAnim" field in the Inspector)
    public Animator flowerAnim;
    // declaring the boolean condition to check whether the flower should bloom, or not
    //public bool bloom;

    // Start is called before the first frame update
    

    // Update is called once per frame
    public void Bloom()
    {
        // if pressing "SPACE" (you can change this to any other key -->)
        
          
                flowerAnim.SetBool("bloom", true);
            
            // if "bloom"/flower is open
          
    }
    
}
