using System.Collections.Generic;
using UnityEngine;

public class LineChartDrawer : MonoBehaviour
{
    [System.Serializable]
    public class DataSeries
    {
        public string seriesName;            // Data series name (for example, "CompletionTime")
        public Color lineColor = Color.blue; // Line color
        [HideInInspector]
        public LineRenderer lineRenderer;    // Associated LineRenderer component
    }

    public RectTransform chartArea;          // Assign the chart area in the Inspector
    public List<DataSeries> dataSeriesList;  // Stores multiple data series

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

        // Initialize the LineRenderer for each data series
        foreach (var series in dataSeriesList)
        {
            if (series.lineRenderer == null)
            {
                // Create a child GameObject under chartArea for each data series
                GameObject seriesGO = new GameObject(series.seriesName + "_Line");
                seriesGO.transform.SetParent(chartArea.transform, false); // Parent to chartArea while preserving local scale
                seriesGO.transform.localPosition = Vector3.zero;

                // Add a LineRenderer component
                series.lineRenderer = seriesGO.AddComponent<LineRenderer>();
                series.lineRenderer.positionCount = 0;
                series.lineRenderer.useWorldSpace = false; // Use local space

                // Set the LineRenderer colors
                series.lineRenderer.startColor = series.lineColor;
                series.lineRenderer.endColor = series.lineColor;

                // Set the LineRenderer width
                series.lineRenderer.startWidth = 0.01f; // Adjust the width as needed
                series.lineRenderer.endWidth = 0.01f;

                // Set the material using Unity's built-in default sprite material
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
    /// Draw the line chart for the specified data series
    /// </summary>
    /// <param name="seriesName">Data series name</param>
    /// <param name="dataList">List of data points</param>
    /// <param name="yFieldSelector">Delegate selecting the data field for the Y axis</param>
    public void DrawChart(string seriesName, List<MonsterMashAttemptDataPoint> dataList, System.Func<MonsterMashAttemptDataPoint, float> yFieldSelector)
    {
        // Find the matching data series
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

        // Calculate the minimum and maximum Y values
        float yMin = float.MaxValue;
        float yMax = float.MinValue;

        foreach (var dp in dataList)
        {
            float yValue = yFieldSelector(dp);
            if (yValue < yMin) yMin = yValue;
            if (yValue > yMax) yMax = yValue;
        }

        if (yMin == yMax) yMax = yMin + 1f; // Prevent division by zero

        // Set the LineRenderer point count
        series.lineRenderer.positionCount = dataList.Count;

        // Get the chartArea dimensions
        float chartWidth = chartArea.rect.width;
        float chartHeight = chartArea.rect.height;

        for (int i = 0; i < dataList.Count; i++)
        {
            float xNormalized = dataList.Count > 1 ? (float)i / (dataList.Count - 1) : 0f;
            float yNormalized = (yFieldSelector(dataList[i]) - yMin) / (yMax - yMin);

            // Convert normalized values to chartArea local coordinates
            float xPos = Mathf.Lerp(0, chartWidth, xNormalized);
            float yPos = Mathf.Lerp(0, chartHeight, yNormalized);

            Vector3 localPos = new Vector3(xPos, yPos, 0f);
            series.lineRenderer.SetPosition(i, localPos);

            Debug.Log($"Series '{seriesName}' - Point {i}: (X: {xPos}, Y: {yPos})");
        }

        Debug.Log($"'{seriesName}' Chart drawn successfully.");
    }
}
