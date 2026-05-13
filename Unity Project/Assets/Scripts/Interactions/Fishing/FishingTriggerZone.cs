using UnityEngine;

public class FishingTriggerZone : MonoBehaviour
{
    public GameObject boatPrefab;

    public Transform[] boatSpawnPoints;

    private bool hasSpawned = false;

    private void OnTriggerEnter(Collider other)
    {
        if (hasSpawned) return;

        if (other.CompareTag("Player"))
        {
            hasSpawned = true;

            foreach (Transform spawnPoint in boatSpawnPoints)
            {
                Instantiate(
                    boatPrefab,
                    spawnPoint.position,
                    spawnPoint.rotation
                );
            }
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
