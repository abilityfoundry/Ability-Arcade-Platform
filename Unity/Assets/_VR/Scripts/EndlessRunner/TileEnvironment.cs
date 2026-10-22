using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileEnviroment : MonoBehaviour
{
    public List<Transform> GeneratedObjectTransform;
    public List<GameObject> GeneratedObjects;
    public GameObject ObjectsParent;
    public int generationCount=2;
    public float ObjectScale=0.5f;
    void Awake()
    {
        RandomGenerate();
        if(StyleManager.Instance.isUsingNextStyle){
             ObjectsParent.SetActive(false);
        }
       
    }
    public void RandomGenerate()
    {
       List<GameObject> availableObjects = new List<GameObject>(GeneratedObjects);
List<Transform> availableTransforms = new List<Transform>(GeneratedObjectTransform);


int spawnCount = Mathf.Min(generationCount, availableObjects.Count, availableTransforms.Count);

for (int i = 0; i < spawnCount; i++)
{
    if (availableObjects.Count == 0 || availableTransforms.Count == 0)
    {
        Debug.LogError("Not enough objects or transform points to continue generation.");
        break;
    }

 
    int randomObjectIndex = Random.Range(0, availableObjects.Count);
    GameObject selectedObject = availableObjects[randomObjectIndex];

  
    int randomTransformIndex = Random.Range(0, availableTransforms.Count);
    Transform spawnPoint = availableTransforms[randomTransformIndex];

   
    if (selectedObject == null || spawnPoint == null)
    {
        Debug.LogError("Selected object or spawn point is null!");
        continue;
    }

    
    GameObject obj = Instantiate(selectedObject, spawnPoint.position, Quaternion.identity);
    obj.transform.parent = spawnPoint;
    obj.transform.localScale = Vector3.one * ObjectScale;

  
    availableObjects.RemoveAt(randomObjectIndex);
    availableTransforms.RemoveAt(randomTransformIndex);
}

    }

    public void ShowObjects()
    {
        ObjectsParent.SetActive(true);
    }
}
