using UnityEngine;

public class DesaturateControl : MonoBehaviour
{
    public Material material; // 将使用DesaturateShader的材质拖拽到这个字段
    public float desaturationLevel = 1.0f; // 初始的去饱和级别

    void Update()
    {
        if (material != null)
        {
            // 动态更新_Desaturation的值
            material.SetFloat("_Desaturation", desaturationLevel);
        }
    }

    // 可以通过这个方法从其他脚本调整去饱和度
    public void SetDesaturation(float level)
    {
        desaturationLevel = level;
    }
}