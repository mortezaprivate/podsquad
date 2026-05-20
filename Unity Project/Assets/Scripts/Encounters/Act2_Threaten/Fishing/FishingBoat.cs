using System.Collections;
using UnityEngine;

public class FishingBoat : MonoBehaviour
{
    public GameObject fishingNetPrefab;

    public float minSpawnTime = 0.0f;
    public float maxSpawnTime = 0.5f;

    public float spawnRadius = 250f;

    public int maxNets = 500;
    private int currentNets = 0;

    public float minDepth = -50f;
    public float maxDepth = 0f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        Debug.Log("Boat started spawning nets");
        StartCoroutine(SpawnNets());
    }

    IEnumerator SpawnNets()
    {
        while(true)
        {
            if (currentNets < maxNets)
            {
                SpawnNet();
            }

            float waitTime = Random.Range(
                minSpawnTime,
                maxSpawnTime
            );

            yield return new WaitForSeconds(waitTime);
        }
    }

/*    void SpawnNet()
    {
        Debug.Log("Spawning Net");

        Vector3 spawnPos =
            transform.position + transform.forward * 5f;

        spawnPos.y = 0f;

        GameObject net = Instantiate(
            fishingNetPrefab,
            spawnPos,
            Quaternion.identity
        );

        Debug.Log("Net spawned at: " + spawnPos);

        currentNets++;

        FishingNet fishingNet =
            net.GetComponent<FishingNet>();

        if (fishingNet != null)
        {
            fishingNet.ownerBoat = this;
        }
    }
    */
    void SpawnNet()
    {
        // Debug.Log("Spawning Net");
        Vector3 randomOffset = new Vector3(
            Random.Range(-spawnRadius, spawnRadius),
            0,
            Random.Range(-spawnRadius, spawnRadius)
        );
        float depth = Random.Range(minDepth, maxDepth);

        Vector3 spawnPos = new Vector3(
            transform.position.x + randomOffset.x,
            depth,
            transform.position.z + randomOffset.z
        );

        GameObject net = Instantiate(
            fishingNetPrefab,
            spawnPos,
            Quaternion.identity
        );

        currentNets++;

        FishingNet fishingNet = net.GetComponent<FishingNet>();

        fishingNet.ownerBoat = this;
    }

    public void NetDestroyed()
    {
        currentNets--;
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
