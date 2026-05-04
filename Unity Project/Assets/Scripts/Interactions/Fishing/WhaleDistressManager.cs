using UnityEngine;
using System.Collections;

public class WhaleDistressManager : MonoBehaviour
{
    public int callCount = 0;
    public int requiredCalls = 5;

    public GameObject helperWhalePrefab; 
    public Transform spawnPoint;

    public Transform playerWhale; 
    private bool helperSpawned = false;

    public GameObject boatPrefab;
    public Transform boatSpawnPoint;
    public void RegisterCall()
    {
        if (helperSpawned) return;

        callCount++;

        Debug.Log("Distress call: " + callCount);

        if (callCount >= requiredCalls)
        {
            SpawnHelper();
        }
    }

    void SpawnHelper()
    {
        helperSpawned = true;

        Debug.Log("HELPER WHALE Should spawn the helper whale now");
        Instantiate(helperWhalePrefab, spawnPoint.position, spawnPoint.rotation);

        StartCoroutine(SpawnBoatDelayed());

        Debug.Log("Helper whale spawned!");
    }


    IEnumerator SpawnBoatDelayed()
    {
        yield return new WaitForSeconds(10f);

        Debug.Log("Spawning rescue boat...");

        GameObject boat = Instantiate(
            boatPrefab, 
            boatSpawnPoint.position, 
            boatSpawnPoint.rotation
        );

        BoatRescue rescue = boat.GetComponent<BoatRescue>();

        if (rescue != null)
            rescue.whale = playerWhale;

        Debug.Log("Boat spawned!");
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
