using UnityEngine;

public class Submarine : MonoBehaviour
{
    public float speed = 10f;
/*
    [Header("Wave")]
    public GameObject wavePrefab;
    public float waveInterval = 3f;
    public float oceanSurfaceY = 5f;
*/
    [Header("Depth")]
    public float submarineDepth = -15f;

    private float timer = 0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        MoveSubmarine();
    /*
        timer += Time.deltaTime;

        if (timer >= waveInterval)
        {
            SpawnWave();
            timer = 0f;
        }
    */
    }

    /* This is responsible for moving the submarine from one location to another */
    void MoveSubmarine()
    {
        // Move horizontally
        transform.position +=
            Vector3.right * speed * Time.deltaTime;

        // Lock depth
        Vector3 pos = transform.position;
        pos.y = submarineDepth;
        transform.position = pos;
    }
/*
    void SpawnWave()
    {
        Vector3 spawnPos = transform.position;

        // Project wave to ocean surface
        spawnPos.y = oceanSurfaceY;

        Instantiate(
            wavePrefab,
            spawnPos,
            Quaternion.identity
        );
        Debug.Log("***SUBMARINE wave spawned");
    }
*/
}
