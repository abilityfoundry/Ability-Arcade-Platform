using System.Collections.Generic;
using UnityEngine;

public class LineChartDrawer : MonoBehaviour
{
    [System.Serializable]
    public class DataSeries
    {
        public string seriesName;            // 数据系列名称（例如："CompletionTime"）
        public Color lineColor = Color.blue; // 折线颜色
        [HideInInspector]
        public LineRenderer lineRenderer;    // 对应的 LineRenderer 组件
    }

    public RectTransform chartArea;          // 在Inspector中指定图表区域
    public List<DataSeries> dataSeriesList;  // 存储多个数据系列

    void Awake()
    {
        if (chartArea == null)
        {
            Debug.LogError("chartArea is not assigned in the Inspector for " + gameObject.name);
            return;
        }
        else
        {
            Debug.Log("chartArea assigned successfully to " + chartArea.name);
            Debug.Log($"chartArea width: {chartArea.rect.width}, height: {chartArea.rect.height}");
        }

        if (dataSeriesList == null || dataSeriesList.Count == 0)
        {
            Debug.LogError("dataSeriesList is empty. Please configure it in the Inspector.");
            return;
        }

        // 初始化每个数据系列的 LineRenderer
        foreach (var series in dataSeriesList)
        {
            if (series.lineRenderer == null)
            {
                // 为每个数据系列创建一个子 GameObject，父物体为 chartArea
                GameObject seriesGO = new GameObject(series.seriesName + "_Line");
                seriesGO.transform.SetParent(chartArea.transform, false); // 设置为 chartArea 的子物体，并保持本地缩放
                seriesGO.transform.localPosition = Vector3.zero;

                // 添加 LineRenderer 组件
                series.lineRenderer = seriesGO.AddComponent<LineRenderer>();
                series.lineRenderer.positionCount = 0;
                series.lineRenderer.useWorldSpace = false; // 使用本地空间

                // 设置 LineRenderer 的颜色
                series.lineRenderer.startColor = series.lineColor;
                series.lineRenderer.endColor = series.lineColor;

                // 设置 LineRenderer 的宽度
                series.lineRenderer.startWidth = 0.01f; // 根据需要调整宽度
                series.lineRenderer.endWidth = 0.01f;

                // 设置材质（使用 Unity 内置的 Sprite 默认材质）
                series.lineRenderer.material = new Material(Shader.Find("Sprites/Default"));

                Debug.Log($"Added LineRenderer for series '{series.seriesName}' with color {series.lineColor}");
            }
            else
            {
                Debug.Log($"LineRenderer for series '{series.seriesName}' is already assigned.");
            }
        }
    }

    /// <summary>
    /// 绘制指定数据系列的折线图
    /// </summary>
    /// <param name="seriesName">数据系列名称</param>
    /// <param name="dataList">数据点列表</param>
    /// <param name="yFieldSelector">选择用于Y轴的数据字段的委托</param>
    public void DrawChart(string seriesName, List<MonsterMashAttemptDataPoint> dataList, System.Func<MonsterMashAttemptDataPoint, float> yFieldSelector)
    {
        // 查找对应的数据系列
        var series = dataSeriesList.Find(s => s.seriesName == seriesName);
        if (series == null)
        {
            Debug.LogError($"Data series '{seriesName}' not found.");
            return;
        }

        if (series.lineRenderer == null)
        {
            Debug.LogError($"LineRenderer for series '{seriesName}' is null.");
            return;
        }

        if (chartArea == null)
        {
            Debug.LogError("chartArea is null in DrawChart.");
            return;
        }

        if (dataList == null || dataList.Count == 0)
        {
            Debug.LogWarning($"Data list for series '{seriesName}' is null or empty.");
            series.lineRenderer.positionCount = 0;
            return;
        }

        Debug.Log($"Drawing '{seriesName}' Chart with {dataList.Count} data points.");

        // 计算Y轴的最小值和最大值
        float yMin = float.MaxValue;
        float yMax = float.MinValue;

        foreach (var dp in dataList)
        {
            float yValue = yFieldSelector(dp);
            if (yValue < yMin) yMin = yValue;
            if (yValue > yMax) yMax = yValue;
        }

        if (yMin == yMax) yMax = yMin + 1f; // 防止除以零

        // 设置 LineRenderer 的点数
        series.lineRenderer.positionCount = dataList.Count;

        // 获取 chartArea 的尺寸
        float chartWidth = chartArea.rect.width;
        float chartHeight = chartArea.rect.height;

        for (int i = 0; i < dataList.Count; i++)
        {
            float xNormalized = dataList.Count > 1 ? (float)i / (dataList.Count - 1) : 0f;
            float yNormalized = (yFieldSelector(dataList[i]) - yMin) / (yMax - yMin);

            // 将 normalized 值转换为 chartArea 的本地空间坐标
            float xPos = Mathf.Lerp(0, chartWidth, xNormalized);
            float yPos = Mathf.Lerp(0, chartHeight, yNormalized);

            Vector3 localPos = new Vector3(xPos, yPos, 0f);
            series.lineRenderer.SetPosition(i, localPos);

            Debug.Log($"Series '{seriesName}' - Point {i}: (X: {xPos}, Y: {yPos})");
        }

        Debug.Log($"'{seriesName}' Chart drawn successfully.");
    }
}
