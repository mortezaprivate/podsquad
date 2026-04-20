using System.Collections;
using UnityEngine;

public class ShipSpawner : MonoBehaviour
{
    public Transform Whale;
    public GameObject shipPrefab;
    public Transform spawnPoint;
    public float spawnInterval = 5f; // Every 4 seconds 
    bool spawning = false;

    // Ship activeShip;

    public void SpawnShip()
    {
        // if (activeShip != null && activeShip.gameObject != null) return;
        Debug.Log("Spawner object: " + gameObject.name + " | Active: " + gameObject.activeInHierarchy);
        if (!spawning)
        {
            spawning = true;
            StartCoroutine(SpawnLoop());
        }
        
    }

    IEnumerator SpawnLoop()
    {
        while (spawning)
        {
            GameObject ship = Instantiate(shipPrefab, spawnPoint.position, spawnPoint.rotation);
            Ship shipScript = ship.GetComponent<Ship>();
            shipScript.whale = Whale;   
            
            yield return new WaitForSeconds(spawnInterval);
        }
    }
    public void WhaleLeftZone()
    {
        spawning = false;
        //if (activeShip != null)
            //activeShip.Retreat();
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
