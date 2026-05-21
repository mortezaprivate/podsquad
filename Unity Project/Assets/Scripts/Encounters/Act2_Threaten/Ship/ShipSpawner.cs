using System.Collections;
using UnityEngine;

public class ShipSpawner : MonoBehaviour
{
    public GameObject shipPrefab;
    public Transform spawnPoint;
    bool hasSpawned = false;

    // Ship activeShip;

    /* This spawns an instance of the cargo ship we have */
    public void SpawnShip()
    {
       if (hasSpawned) return; 

       Instantiate(shipPrefab, spawnPoint.position, spawnPoint.rotation);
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