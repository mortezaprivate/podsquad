using UnityEngine;

public class ShipTriggerZone : MonoBehaviour
{
    public ShipSpawner spawner;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Something entered: " + other.name);
            spawner.SpawnShip();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Something Left: " + other.name);
            // spawner.WhaleLeftZone();
        }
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
