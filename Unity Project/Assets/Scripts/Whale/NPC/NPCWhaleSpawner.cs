using UnityEngine;

public class NPCWhaleSpawner : MonoBehaviour
{
    [Header("Prefab")]
    public NPCWhale npcWhalePrefab;

    [Header("Spawn Points")]
    public Transform[] spawnPoints;

    [Header("Spawn Amount")]
    public bool spawnAtEveryPoint = true;
    public int numberToSpawn = 3;

    [Header("Random Names")]
    public string[] possibleNames =
    {
        "Blue Whale",
        "Minke Whale",
        "Humpback Whale",
        "Fin Whale",
        "Southern Right Whale",
        "Lost Whale",
        "Wandering Whale"
    };

    [Header("Random Size")]
    public Vector2 sizeRange = new Vector2(0.8f, 1.25f);

    [Header("Random Colours")]
    public Color[] possibleColours =
    {
        new Color(0.85f, 0.95f, 1f, 1f),
        new Color(0.75f, 0.85f, 0.95f, 1f),
        new Color(0.65f, 0.75f, 0.85f, 1f),
        new Color(0.9f, 0.9f, 0.82f, 1f)
    };

    [Header("Wild Movement")]
    public bool assignSpawnPointAsWanderCentre = true;

    void Start()
    {
        Debug.Log("NPCWhaleSpawner started.");
        SpawnWhales();
    }

    public void SpawnWhales()
    {
        if (npcWhalePrefab == null)
        {
            Debug.LogWarning("NPCWhaleSpawner has no NPC whale prefab assigned.");
            return;
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("NPCWhaleSpawner has no spawn points assigned.");
            return;
        }

        Debug.Log($"Spawner has {spawnPoints.Length} spawn points.");

        if (spawnAtEveryPoint)
        {
            foreach (Transform point in spawnPoints)
            {
                if (point != null)
                    SpawnWhaleAt(point);
            }
        }
        else
        {
            SpawnAtRandomPoints();
        }
    }

    void SpawnAtRandomPoints()
    {
        int spawnCount = Mathf.Min(numberToSpawn, spawnPoints.Length);

        // Simple no-duplicate shuffle.
        Transform[] shuffledPoints = new Transform[spawnPoints.Length];
        spawnPoints.CopyTo(shuffledPoints, 0);

        for (int i = 0; i < shuffledPoints.Length; i++)
        {
            int randomIndex = Random.Range(i, shuffledPoints.Length);
            Transform temp = shuffledPoints[i];
            shuffledPoints[i] = shuffledPoints[randomIndex];
            shuffledPoints[randomIndex] = temp;
        }

        for (int i = 0; i < spawnCount; i++)
        {
            if (shuffledPoints[i] != null)
                SpawnWhaleAt(shuffledPoints[i]);
        }
    }

    void SpawnWhaleAt(Transform spawnPoint)
    {
        NPCWhale whale = Instantiate(
            npcWhalePrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        RandomiseWhale(whale);

        NPCWhaleWildMovement wildMovement = whale.GetComponent<NPCWhaleWildMovement>();

        if (wildMovement != null && assignSpawnPointAsWanderCentre)
        {
            wildMovement.centrePoint = spawnPoint;
        }

        whale.gameObject.name = $"NPCWhale_{whale.whaleName}";

        Debug.Log($"Spawned whale: {whale.whaleName} at {spawnPoint.name} position {spawnPoint.position}");
    }

    void RandomiseWhale(NPCWhale whale)
    {
        if (whale == null)
            return;

        whale.whaleName = GetRandomName();
        whale.sizeMultiplier = Random.Range(sizeRange.x, sizeRange.y);
        whale.tintColor = GetRandomColour();

        whale.ApplyVisualVariation();
    }

    string GetRandomName()
    {
        if (possibleNames == null || possibleNames.Length == 0)
            return "Wild Whale";

        return possibleNames[Random.Range(0, possibleNames.Length)];
    }

    Color GetRandomColour()
    {
        if (possibleColours == null || possibleColours.Length == 0)
            return Color.white;

        return possibleColours[Random.Range(0, possibleColours.Length)];
    }
}