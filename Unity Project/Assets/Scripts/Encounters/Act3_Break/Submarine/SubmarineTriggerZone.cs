using UnityEngine;

public class SubmarineTriggerZone : MonoBehaviour
{
    public SubmarineSpawner spawner;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Something entered: " + other.name);
            spawner.SpawnSubmarine();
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
