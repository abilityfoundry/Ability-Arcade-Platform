using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FlowerBloom : MonoBehaviour
{
    // declaring the Animator component (which you need to add to this gameobject, and assign it into the "flowerAnim" field in the Inspector)
    public Animator flowerAnim;
    public bool bloom = false;
    // declaring the boolean condition to check whether the flower should bloom, or not
    //public bool bloom;

    // Start is called before the first frame update
    

    // Update is called once per frame
    public void Bloom()
    {
        // if pressing "SPACE" (you can change this to any other key -->)

        bloom = true;
        flowerAnim.SetBool("bloom", true);
        FlowerGameManager.Instance.CheckForCompletion();
        // if "bloom"/flower is open

    }

    public void ResetBloom()
    {
        bloom = false;
        flowerAnim.SetBool("bloom", false);
    }

}
