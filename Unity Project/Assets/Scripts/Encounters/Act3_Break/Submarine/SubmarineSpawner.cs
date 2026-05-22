using UnityEngine;

/* Spawns a submarine prefab once at a designated spawn point. */
public class SubmarineSpawner : MonoBehaviour
{

    // Submarine prefab to spawn.
    public GameObject submarinePrefab;

    // Location and rotation used for spawning.
    public Transform spawnPoint;

    // Tracks whether the submarine has already been spawned.
    bool hasSpawned = false;

    // Ship activeShip;

    /* Spawns the submarine if it has not already been created. */
    public void SpawnSubmarine()
    {
        if (hasSpawned) return;

        Instantiate(submarinePrefab, spawnPoint.position, spawnPoint.rotation);

        hasSpawned = true;

        Debug.Log("Ship spawned");

    }

    /* Runs once when the spawner is created. */
    void Start()
    {

    }

    /* Runs once per frame. */
    void Update()
    {

    }
}