using System.Collections;
using UnityEngine;

public class RainDrop : MonoBehaviour
{
    public float fallSpeed = 5f; // 控制下落速度，可以在Inspector中调整
    public bool isFalling = true;
    private void Update()
    {
        if (!isFalling) return;// 向下移动雨滴
        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime, Space.World);
    }
    private void OnCollisionEnter(Collision other)
    {
        Debug.Log(other.gameObject.tag);
        if (other.gameObject.CompareTag("Flower"))
        {
            isFalling = false;
            // 找到花并设置Bloom属性为true
            var flowerBloom = other.gameObject.GetComponent<FlowerBloom>();
            if (flowerBloom != null)
            {
                flowerBloom.Bloom();
            }
            Debug.Log("浇花");
            // 开始逐渐变透明的过程
            StartCoroutine(FadeOutAndDestroy());
        }
        else if (other.gameObject.CompareTag("Terrain"))
        {
            isFalling = false;// 如果是地形，直接销毁雨滴
            StartCoroutine(FadeOutAndDestroy());
        }
        else if (other.gameObject.CompareTag("PauseUI"))
        {
            isFalling = false;// 如果是地形，直接销毁雨滴
            StartCoroutine(FadeOutAndDestroy());
        }
    }


    private IEnumerator FadeOutAndDestroy()
    {
        float fadeDuration = 1.0f; // 定义淡出时间，可以根据需要调整
        float elapsedTime = 0;

        // 获取所有子物体的Renderer组件
        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        // 初始化原始颜色数组
        Color[] originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            originalColors[i] = renderers[i].material.color;
        }

        while (elapsedTime < fadeDuration)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                float alpha = Mathf.Lerp(1.0f, 0.0f, elapsedTime / fadeDuration);
                renderers[i].material.color = new Color(originalColors[i].r, originalColors[i].g, originalColors[i].b, alpha);
            }

            elapsedTime += Time.deltaTime; // 更新经过的时间
            yield return null; // 等待下一帧
        }

        Destroy(gameObject); // 最后销毁自身
    }
}
