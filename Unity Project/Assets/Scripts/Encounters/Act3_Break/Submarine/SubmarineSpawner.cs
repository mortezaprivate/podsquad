using UnityEngine;

public class SubmarineSpawner : MonoBehaviour
{

    public GameObject submarinePrefab;
    public Transform spawnPoint;
    bool hasSpawned = false;

    // Ship activeShip;

    /* We need to make sure that we actually spawn a submarine at some point */
    public void SpawnSubmarine()
    {
       if (hasSpawned) return; 

       Instantiate(submarinePrefab, spawnPoint.position, spawnPoint.rotation);
       hasSpawned = true;

       Debug.Log("Ship spawned");
        
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
