using UnityEngine;

public class CoralSpawner : MonoBehaviour
{
    public GameObject[] coralPrefabs;
    public int count = 400;

    void Start()
    {
        for (int i = 0; i < count; i++)
        {
            GameObject prefab = coralPrefabs[Random.Range(0, coralPrefabs.Length)];

            Vector3 pos = new Vector3(
                Random.Range(-100f, 100f),
                -40f,
                Random.Range(-100f, 100f)
            );

            // Create a rotation that is -90 degrees on the X axis
            Quaternion rotation = Quaternion.Euler(-90f, 0f, 0f);

            // Instantiate with the new rotation instead of Quaternion.identity
            GameObject coral = Instantiate(prefab, pos, rotation);
        }
    }
}