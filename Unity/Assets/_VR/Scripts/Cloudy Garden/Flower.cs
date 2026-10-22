using UnityEngine;
using DG.Tweening; // 引入DOTween命名空间

public class Flower : MonoBehaviour
{
    public float initialPunchScale = 0.8f; // 初始缩小比例
    public float punchScale = 1.4f; // 放大比例
    public float finalScale = 1.3f; // 最终大小，相对于原始大小的比例
    public float duration = 0.5f; // 动画持续时间
    public int vibrato = 10; // 震动次数，增加这个值会使动画更有"弹性"
    public float elasticity = 1f; // 弹性系数，更高的值会使动画结束时更有弹性
    public bool isWatered = false;
    private Vector3 originalScale; // 用于存储花原始的大小

    void Awake()
    {
        originalScale = transform.parent.localScale;
        Debug.Log("在开始时记录原始大小" + originalScale);// 在开始时记录原始大小
    }

    public void GetWatered()
    {
        Debug.Log("花被浇了");
        if (!isWatered) {
        isWatered = true;
           
            if (transform.parent.GetComponent<FlowerWobble>())
            {
                Debug.Log("停止移动");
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
        // 停止所有当前动画并重置到原始大小
        isWatered = false;
        transform.DOKill(); // 停止所有DOTween动画
        transform.parent.localScale = originalScale; // 直接重置大小
        if (transform.parent.GetComponent<FlowerWobble>()) {
            if(transform.parent.GetComponent<FlowerWobble>().enabled==true)
            transform.parent.GetComponent<FlowerWobble>().ResetTransform();
        }
    }
}