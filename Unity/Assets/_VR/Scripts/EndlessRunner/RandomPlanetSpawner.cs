using UnityEngine;

public class RandomPlanetSpawner : MonoBehaviour
{
    public GameObject[] planetPrefabs;  
    public float rotationSpeed = 5f;    

    private GameObject spawnedPlanet;

    void Start()
    {
        SpawnRandomPlanet();
    }

    void Update()
    {
        if (spawnedPlanet != null)
        {
            spawnedPlanet.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.Self);
        }
    }

    void SpawnRandomPlanet()
    {
        if (planetPrefabs.Length == 0)
        {
            Debug.LogWarning("Planet prefab list is empty!");
            return;
        }

        int index = Random.Range(0, planetPrefabs.Length);
        GameObject planet = Instantiate(planetPrefabs[index], transform);
        planet.transform.localPosition = Vector3.zero;
        spawnedPlanet = planet;
    }
}
