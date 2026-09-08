using UnityEngine;

public class StyleManager : MonoBehaviour
{
    public static StyleManager Instance;
    public Style[] availableStyles;
    private int currentStyleIndex = 0;
    private int nextStyleIndex = -1; 
    public bool isUsingNextStyle = false;
    public MeshRenderer groundPlane;
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
    public Style GetCurrentStyle()
    {
        return availableStyles[currentStyleIndex];
    }
    public int GetCurrentStyleIndex()
    {
        return currentStyleIndex;
    }
    public string GetCurrentStyleName()
    {
        return GetCurrentStyle().styleName;
    }
    public Style GetApplyingStyle()
    {
        return isUsingNextStyle ? availableStyles[nextStyleIndex >= 0 ? nextStyleIndex : (currentStyleIndex + 1) % availableStyles.Length] 
                                : availableStyles[currentStyleIndex];
    }
    public int GetApplyingStyleIndex()
    {
       return isUsingNextStyle ? nextStyleIndex >= 0 ? nextStyleIndex : (currentStyleIndex + 1) % availableStyles.Length
                            : currentStyleIndex;
    }
    public string GetApplyingStyleName()
    {
        return GetApplyingStyle().styleName;
    }
    public GameObject GetRandomObstaclePrefab()
{
    Style applyingStyle = GetApplyingStyle();
    var list = applyingStyle.obstaclePrefabs;

    if (list != null && list.Count > 0)
    {
        int randomIndex = Random.Range(0, list.Count);
        return list[randomIndex];
    }
    else
    {
        Debug.LogWarning("No obstaclePrefabs set in " + applyingStyle.styleName);
        return null;
    }
}
   
    public Style GetNextStyle()
    {
        return availableStyles[nextStyleIndex >= 0 ? nextStyleIndex : (currentStyleIndex + 1) % availableStyles.Length];
    }

 
    public void SetStyle(int styleIndex)
    {
        if (styleIndex >= 0 && styleIndex < availableStyles.Length)
        {
            nextStyleIndex = styleIndex;
        }
        else
        {
           SetRandomStyle();
        }
    }
    public void SetRandomStyle()
    {
        int randomIndex = Random.Range(0, availableStyles.Length);
        if (randomIndex == currentStyleIndex)
        {
            randomIndex = (randomIndex + 1) % availableStyles.Length; 
        }
        nextStyleIndex = randomIndex;
    }
    public void MarkNextStyleActive()
    {
        isUsingNextStyle = true;
    }

    public void ApplyNextStyle()
    {
        currentStyleIndex = nextStyleIndex >= 0 ? nextStyleIndex : (currentStyleIndex + 1) % availableStyles.Length;
        isUsingNextStyle = false;
        Debug.Log("isUsingNextStyle set to" + isUsingNextStyle);
        nextStyleIndex = -1; 
        GameManager.instance.SwitchBackgroundMusic(GetApplyingStyle().musicClip, 2f);
        ChangeEnvironment();
        if (GetCurrentStyleName() == "Desert")
    {
    CartGameManager.Instance.StartDesertSurvival();
    }
    else
    {
    CartGameManager.Instance.StopDesertSurvival(); 
    }

    }

   private void ChangeEnvironment(){
    if(availableStyles != null && availableStyles.Length > 0)
    {
        RenderSettings.skybox = availableStyles[currentStyleIndex].skyboxMaterial;
        Debug.Log("Skybox changed to: " + availableStyles[currentStyleIndex].styleName);
        GroundPlaneManager.Instance.UpdateGroundPlane(availableStyles[currentStyleIndex].groundPlaneObject);
        for (int i = 0; i < FindObjectsOfType<TileEnviroment>().Length; i++)
        {
            FindObjectsOfType<TileEnviroment>()[i].ShowObjects();
        }  
    }
    else
    {
        Debug.LogWarning("No style available to change the environment.");
    }
    }
    
}
