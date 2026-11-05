using UnityEngine;
using DG.Tweening; // Import the DOTween namespace

public class Flower : MonoBehaviour
{
    public float initialPunchScale = 0.8f; // Initial shrink scale
    public float punchScale = 1.4f; // Enlargement scale
    public float finalScale = 1.3f; // Final scale relative to the original size
    public float duration = 0.5f; // Animation duration
    public int vibrato = 10; // Number of oscillations; increase for a springier animation
    public float elasticity = 1f; // Elasticity; higher values make the animation finish with more bounce
    public bool isWatered = false;
    private Vector3 originalScale; // Stores the flower's original scale

    void Awake()
    {
        originalScale = transform.parent.localScale;
        Debug.Log("Record the original scale at startup" + originalScale);// Record the original scale at startup
    }

    public void GetWatered()
    {
        Debug.Log("Flower watered");
        if (!isWatered) {
        isWatered = true;
        FlowerGameManager.Instance.RecordFlowerBloomed(this);

            if (transform.parent.GetComponent<FlowerWobble>())
            {
                Debug.Log("Stop movement");
                transform.parent.GetComponent<FlowerWobble>().ResetRotation();
                transform.parent.GetComponent<FlowerWobble>().enabled = false;
            }
        
        transform.parent.DOScale(originalScale * initialPunchScale, duration * 0.5f).OnComplete(() =>
        {
            transform.parent.DOScale(originalScale * punchScale, duration).SetEase(Ease.OutElastic, elasticity, vibrato).OnComplete(() =>
            {
                transform.parent.DOScale(originalScale * finalScale, duration * 0.5f);
            });
        });
            GameObject.Find("Frog").GetComponent<Animator>().Play("backflip");
            FlowerGameManager.Instance.CheckForCompletion();
        }
    }


    public void ResetBloom()
    {
        // Stop all active animations and reset to the original scale
        isWatered = false;
        transform.DOKill(); // Stop all DOTween animations
        transform.parent.localScale = originalScale; // Reset the scale directly
        if (transform.parent.GetComponent<FlowerWobble>()) {
            if(transform.parent.GetComponent<FlowerWobble>().enabled==true)
            transform.parent.GetComponent<FlowerWobble>().ResetTransform();
        }
    }
}