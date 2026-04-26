using JetBrains.Annotations;
using UnityEngine;

public class Ship : MonoBehaviour
{

    public float speed = 5f;
    public GameObject wavePrefab;
    public float waveInterval = 8f;
    private float timer = 0f;
    void Start()
    {

    }

    void Update()
    {
        // Move forward
        transform.position += transform.forward * speed * Time.deltaTime;

        // Wave spawning
        timer += Time.deltaTime;
        if (timer >= waveInterval)
        {
            SpawnWave();
            timer = 0f;
        }
    }

    void SpawnWave()
    {
        Vector3 spawnPos = transform.position + transform.forward * 5f;
        spawnPos.y = 0f; // Keep waves on water level
        // Debug.Log("Wave SpawnPos = " + spawnPos);

        Instantiate(wavePrefab, spawnPos, Quaternion.identity); // transform.rotation);
    }



}