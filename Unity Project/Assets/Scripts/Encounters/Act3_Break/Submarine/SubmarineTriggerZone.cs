using UnityEngine;

/* Triggers submarine spawning when the player enters the zone. */
public class SubmarineTriggerZone : MonoBehaviour
{
    // Spawner used to create the submarine.
    public SubmarineSpawner spawner;

    /* Spawns the submarine when the player enters the trigger zone. */
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Something entered: " + other.name);
            spawner.SpawnSubmarine();
        }
    }

    /* Logs when the player exits the trigger zone. */
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Something Left: " + other.name);
            // spawner.WhaleLeftZone();
        }
    }

    /* Runs once when the trigger zone is created. */
    void Start()
    {

    }

    /* Runs once per frame. */
    void Update()
    {

    }
}