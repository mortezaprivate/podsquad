using System.Collections;
using UnityEngine;

public class FishingBoat : MonoBehaviour
{
    public GameObject fishingNetPrefab;

    public float minSpawnTime = 2f;
    public float maxSpawnTime = 5f;

    public float spawnRadius = 15f;

    public int maxNets = 5;
    private int currentNets = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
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

    void SpawnNet()
    {
        Vector3 randomOffset = new Vector3(
            Random.Range(-spawnRadius, spawnRadius),
            0,
            Random.Range(-spawnRadius, spawnRadius)
        );

        Vector3 spawnPos = transform.position + randomOffset;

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
