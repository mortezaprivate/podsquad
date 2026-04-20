using UnityEngine;

public class shipTriggerZone : MonoBehaviour
{
    public ShipSpawner spawner;

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("Something entered trigger: " + other.name);
        if (other.CompareTag("Whale"))
            spawner.SpawnShip();
    }

    void OnTriggerExit(Collider other)
    {
        Debug.Log("Something exited trigger: " + other.name);
        if (other.CompareTag("Whale"))
            spawner.WhaleLeftZone();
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
