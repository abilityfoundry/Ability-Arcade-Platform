using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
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

        // First enlarge the cloud, then return it to its original size
        transform.DOScale(transform.localScale * 1.2f, 0.5f) // Enlarge the cloud by 20% over 0.5 seconds
            .OnComplete(() =>
            {

                transform.DOScale(transform.localScale / 1.1f, 0.5f);
                FlowerGameManager.Instance.CheckForCompletion();
            }
            );
       

    }

   

}
