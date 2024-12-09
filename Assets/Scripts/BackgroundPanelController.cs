using System.Collections;
using UnityEngine;

public class BackgroundPanelController : MonoBehaviour
{
    public RectTransform backgroundPanel; 
    public float defaultWidth = 20f;      
    public float widthPerExtraIcon = 5f;  
    public float animationDuration = 0.5f; 

    private float targetWidth;           

    
    public void UpdatePanelWidth(int accountCount)
    {
       
        targetWidth = Mathf.Max(defaultWidth, defaultWidth + (accountCount - 3) * widthPerExtraIcon);

      
        StopAllCoroutines(); 
        StartCoroutine(AnimateWidth(backgroundPanel.sizeDelta.x, targetWidth));
    }

  
    public void ResetPanelWidth()
    {
       
        StopAllCoroutines(); 
        StartCoroutine(AnimateWidth(backgroundPanel.sizeDelta.x, defaultWidth));
    }

    
    private IEnumerator AnimateWidth(float startWidth, float endWidth)
    {
        float elapsedTime = 0f;

        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.deltaTime;
            float newWidth = Mathf.Lerp(startWidth, endWidth, elapsedTime / animationDuration);

          
            Vector2 newSize = new Vector2(newWidth, backgroundPanel.sizeDelta.y);
            backgroundPanel.sizeDelta = newSize;

            yield return null;
        }

     
        Vector2 finalSize = new Vector2(endWidth, backgroundPanel.sizeDelta.y);
        backgroundPanel.sizeDelta = finalSize;
    }
}
