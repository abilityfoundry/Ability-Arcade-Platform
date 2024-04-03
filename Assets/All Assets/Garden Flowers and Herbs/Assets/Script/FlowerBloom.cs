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

        // 首先，使云彩变大然后变回原始大小
        transform.DOScale(transform.localScale * 1.2f, 0.5f) // 使云彩增大20%，持续时间为0.5秒
            .OnComplete(() =>
            {

                transform.DOScale(transform.localScale / 1.1f, 0.5f);
                FlowerGameManager.Instance.CheckForCompletion();
            }
            );
       

    }

    public void ResetBloom()
    {
        bloom = false;
        flowerAnim.SetBool("bloom", false);
        transform.DOScale(transform.localScale * (1.1f / 1.2f), 0f);
    }

}
