using Unity.VisualScripting;
using UnityEngine;
using System.Collections;

public class EngtanglementSequence : MonoBehaviour
{
    public GameObject fishingNet;
    public GameObject helperWhalePrefab;
    public Transform helperSpawnPoint;
    public GameObject rescueBoatPrefab;
    public Transform boatSpawnPoint;
    public WhaleMovement whale; // Main whale script

    bool sequenceStarted = false;

    public void StartEntanglement()
    {
        if (sequenceStarted) return;
        sequenceStarted = true;

        // StartCoroutine(Sequence());
    }

/*
IEnumerator Sequence()
    {
        // 1. Trap the whale
        fishingNet.SetActive(true);
        whale.EnterStuckState();

        // 2. Wait for player to press distress call 5 times
        int calls = 0;
        while (calls < 5)
        {
            if (Input.GetKeyDown(KeyCode.C)) // or UI button
            {
                calls++;
                whale.PlayDistressAnimation();
            }
            yield return null;
        }

        // 3. Spawn helper whale
        GameObject helper = Instantiate(helperWhalePrefab, helperSpawnPoint.position, helperSpawnPoint.rotation);
        HelperWhale hw = helper.GetComponent<HelperWhale>();
        hw.target = whale.transform;

        // Wait for helper to reach whale
        yield return new WaitForSeconds(5f);

        // 4. Helper pushes whale upward
        whale.BeginSurfacePush();
        hw.BeginPushAssist();

        yield return new WaitForSeconds(6f);

        // 5. Spawn rescue boat
        GameObject boat = Instantiate(rescueBoatPrefab, boatSpawnPoint.position, boatSpawnPoint.rotation);

        // 6. Play rescue animation
        yield return new WaitForSeconds(3f);
        whale.PlayCuttingAnimation();
        fishingNet.SetActive(false);

        // 7. Whale is free
        whale.ExitStuckState();
    }
    */
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
