using System.Collections.Generic;
using UnityEngine;

public class ObjectPooler : MonoBehaviour
{
    public static ObjectPooler Instance;

    [System.Serializable]
    public class Pool
    {
        public string tag;          
        public GameObject prefab;    
        public int size;             
    }

    public List<Pool> pools;
    private Dictionary<string, Queue<GameObject>> poolDictionary;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        poolDictionary = new Dictionary<string, Queue<GameObject>>();
        foreach (Pool pool in pools)
        {
            Queue<GameObject> objectPool = new Queue<GameObject>();
         
            for (int i = 0; i < pool.size; i++)
            {
                GameObject obj = Instantiate(pool.prefab);
                obj.SetActive(false);
                objectPool.Enqueue(obj);
            }
            poolDictionary.Add(pool.tag, objectPool);
        }
    }

    public GameObject SpawnFromPool(string tag, Vector3 position, Quaternion rotation)
    {
        if (!poolDictionary.ContainsKey(tag))
        {
            Debug.LogWarning("Pool with tag " + tag + " doesn't exist.");
            return null;
        }

        GameObject objectToSpawn = null;

        Queue<GameObject> objectPool = poolDictionary[tag];
        if (objectPool.Count > 0)
        {
            objectToSpawn = objectPool.Dequeue();
            if (objectToSpawn.activeInHierarchy)
            {

                objectToSpawn = Instantiate(GetPrefabByTag(tag), position, rotation);
            }
        }
        else
        {
            objectToSpawn = Instantiate(GetPrefabByTag(tag), position, rotation);
        }

        objectToSpawn.SetActive(true);
        objectToSpawn.transform.position = position;
        objectToSpawn.transform.rotation = rotation;

        objectPool.Enqueue(objectToSpawn);

        return objectToSpawn;
    }


    GameObject GetPrefabByTag(string tag)
    {
        foreach (Pool pool in pools)
        {
            if (pool.tag == tag)
                return pool.prefab;
        }
        return null;
    }

    public void ReturnToPool(GameObject obj)
    {
        obj.SetActive(false);
    }
}
