using UnityEngine;
using System;

public class RealTimeDayNightCycle : MonoBehaviour
{
    public Light directionalLight;
    public AnimationCurve lightCurve; // 用于调整光强的动画曲线
    public AnimationCurve ambientCurve; // 用于调整环境光的动画曲线
    public bool debugMode = false; // 调试模式开关
    public float debugCycleDuration = 60f; // 调试模式下的昼夜循环周期（秒）

    private float debugTime = 0f;

    void Start()
    {
        // 初始化环境光曲线，如果未设置
        if (ambientCurve == null)
        {
            ambientCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(1, 1));
        }

        // 初始化光强曲线，如果未设置
        if (lightCurve == null)
        {
            lightCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(1, 1));
        }
    }

    void Update()
    {
        float cycle;

        if (debugMode)
        {
            // 调试模式下，使用debugTime来模拟时间循环
            debugTime += Time.deltaTime;
            cycle = (debugTime % debugCycleDuration) / debugCycleDuration;
        }
        else
        {
            // 获取当前时间
            DateTime currentTime = DateTime.Now;
            float hours = currentTime.Hour + currentTime.Minute / 60f + currentTime.Second / 3600f;

            // 将当前时间转换为一天中的比例
            cycle = hours / 24f;
        }

        // 映射当前时间到太阳角度，确保中午时太阳在最高点，半夜时在最低点
        float angle = Mathf.Lerp(-90, 270, cycle);
        directionalLight.transform.rotation = Quaternion.Euler(angle, 90, 0);

        // 通过动画曲线调整光强
        float lightIntensity = lightCurve.Evaluate(cycle);
        directionalLight.intensity = lightIntensity;

        // 调整环境光强度
        float ambientIntensity = ambientCurve.Evaluate(cycle);
        RenderSettings.ambientIntensity = ambientIntensity;

        // 输出当前时间和对应的亮度
    //    Debug.Log($"当前模式: {(debugMode ? "调试模式" : "实时模式")}, 当前时间: {(debugMode ? "模拟时间" : DateTime.Now.ToString("HH:mm:ss"))}, 光强: {lightIntensity}, 环境光强: {ambientIntensity}, 太阳角度: {angle}");
    }
}
