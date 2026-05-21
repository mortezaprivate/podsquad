using UnityEngine;

/* Spawns and randomises NPC whales at safe underwater spawn locations. */
public class NPCWhaleSpawner : MonoBehaviour
{
    [Header("Prefab")]

    // NPC whale prefab used for spawning.
    public NPCWhale npcWhalePrefab;

    [Header("Spawn Points")]

    // Possible spawn locations for NPC whales.
    public Transform[] spawnPoints;

    [Header("Spawn Amount")]

    // Whether a whale should spawn at every point.
    public bool spawnAtEveryPoint = true;

    // Number of whales to spawn when using random points.
    public int numberToSpawn = 3;

    [Header("Random Names")]

    // Pool of possible whale names.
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

    // Random scale range for spawned whales.
    public Vector2 sizeRange = new Vector2(0.8f, 1.25f);

    [Header("Random Colours")]

    // Pool of possible whale tint colours.
    public Color[] possibleColours =
    {
        new Color(0.85f, 0.95f, 1f, 1f),
        new Color(0.75f, 0.85f, 0.95f, 1f),
        new Color(0.65f, 0.75f, 0.85f, 1f),
        new Color(0.9f, 0.9f, 0.82f, 1f)
    };

    [Header("Wild Movement")]

    // Whether the spawn point becomes the whale's wander centre.
    public bool assignSpawnPointAsWanderCentre = true;

    [Header("Terrain Safety")]

    // Whether terrain collision checks are used when spawning.
    [SerializeField] bool avoidTerrainSpawns = true;

    // Layers considered terrain during raycasts.
    [SerializeField] LayerMask terrainCollisionLayers = 1;

    // Water surface height.
    [SerializeField] float waterLevel = 0f;

    // Minimum spawn depth below the water surface.
    [SerializeField] float minDepthBelowWater = 2f;

    // Minimum clearance required above terrain.
    [SerializeField] float terrainClearance = 4f;

    // Radius used when searching nearby safe spawn positions.
    [SerializeField] float spawnSearchRadius = 35f;

    // Radius used for fallback searches across all spawn points.
    [SerializeField] float fallbackSearchRadius = 120f;

    // Number of nearby spawn search attempts.
    [SerializeField] int spawnSearchAttempts = 24;

    // Number of fallback search attempts per spawn point.
    [SerializeField] int fallbackSearchAttemptsPerPoint = 12;

    // Height above the scene used for terrain raycasts.
    [SerializeField] float terrainRaycastHeight = 120f;

    /* Starts whale spawning when the scene begins. */
    void Start()
    {
        Debug.Log("NPCWhaleSpawner started.");

        SpawnWhales();
    }

    /* Spawns whales using the configured spawn settings. */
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

        // Spawn at every point or use random point selection.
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

    /* Spawns whales at randomly shuffled spawn points. */
    void SpawnAtRandomPoints()
    {
        int spawnCount = Mathf.Min(numberToSpawn, spawnPoints.Length);

        // Create a shuffled copy of the spawn points to avoid duplicates.
        Transform[] shuffledPoints = new Transform[spawnPoints.Length];
        spawnPoints.CopyTo(shuffledPoints, 0);

        for (int i = 0; i < shuffledPoints.Length; i++)
        {
            int randomIndex = Random.Range(i, shuffledPoints.Length);

            Transform temp = shuffledPoints[i];
            shuffledPoints[i] = shuffledPoints[randomIndex];
            shuffledPoints[randomIndex] = temp;
        }

        // Spawn whales at the selected random points.
        for (int i = 0; i < spawnCount; i++)
        {
            if (shuffledPoints[i] != null)
                SpawnWhaleAt(shuffledPoints[i]);
        }
    }

    /* Spawns and configures a whale at a specific spawn point. */
    void SpawnWhaleAt(Transform spawnPoint)
    {
        Vector3 spawnPosition = spawnPoint.position;

        // Find a safe underwater spawn position.
        if (!TryFindSafeSpawnPosition(spawnPoint.position, out spawnPosition))
        {
            Debug.LogWarning(
                $"NPCWhaleSpawner skipped {spawnPoint.name}: no clear underwater spawn position found.");

            return;
        }

        NPCWhale whale = Instantiate(
            npcWhalePrefab,
            spawnPosition,
            spawnPoint.rotation
        );

        RandomiseWhale(whale);

        NPCWhaleWildMovement wildMovement = whale.GetComponent<NPCWhaleWildMovement>();

        // Assign the spawn point as the whale's wander centre.
        if (wildMovement != null && assignSpawnPointAsWanderCentre)
        {
            wildMovement.SetWanderCentre(spawnPosition);
        }

        whale.gameObject.name = $"NPCWhale_{whale.whaleName}";

        Debug.Log($"Spawned whale: {whale.whaleName} at {spawnPoint.name} position {spawnPosition}");
    }

    /* Attempts to find a terrain-safe underwater spawn position. */
    bool TryFindSafeSpawnPosition(Vector3 desiredPosition, out Vector3 safePosition)
    {
        safePosition = ClampBelowWater(desiredPosition);

        // Use the original position if terrain checks pass.
        if (!avoidTerrainSpawns || IsClearOfTerrain(safePosition))
            return true;

        // Search nearby positions around the requested point.
        for (int i = 0; i < spawnSearchAttempts; i++)
        {
            Vector2 offset2D = Random.insideUnitCircle * spawnSearchRadius;

            Vector3 candidate = ClampBelowWater(
                desiredPosition + new Vector3(offset2D.x, 0f, offset2D.y)
            );

            if (IsClearOfTerrain(candidate))
            {
                safePosition = candidate;
                return true;
            }
        }

        // Fallback search across all spawn points.
        if (spawnPoints != null)
        {
            int attempts = spawnPoints.Length * fallbackSearchAttemptsPerPoint;

            for (int i = 0; i < attempts; i++)
            {
                Transform fallbackPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];

                if (fallbackPoint == null)
                    continue;

                Vector2 offset2D = Random.insideUnitCircle * fallbackSearchRadius;

                Vector3 candidate = ClampBelowWater(
                    fallbackPoint.position + new Vector3(offset2D.x, 0f, offset2D.y)
                );

                if (IsClearOfTerrain(candidate))
                {
                    safePosition = candidate;
                    return true;
                }
            }
        }

        return false;
    }

    /* Forces a position to remain below the water surface. */
    Vector3 ClampBelowWater(Vector3 position)
    {
        float maxY = waterLevel - minDepthBelowWater;

        if (position.y > maxY)
            position.y = maxY;

        return position;
    }

    /* Checks whether a spawn position has enough terrain clearance. */
    bool IsClearOfTerrain(Vector3 position)
    {
        Vector3 rayOrigin = new Vector3(
            position.x,
            Mathf.Max(position.y, waterLevel) + terrainRaycastHeight,
            position.z
        );

        float rayDistance =
            terrainRaycastHeight * 2f +
            Mathf.Abs(position.y - waterLevel);

        if (!Physics.Raycast(
                rayOrigin,
                Vector3.down,
                out RaycastHit hit,
                rayDistance,
                terrainCollisionLayers,
                QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        return hit.point.y <= position.y - terrainClearance;
    }

    /* Randomises whale name, scale, and tint colour. */
    void RandomiseWhale(NPCWhale whale)
    {
        if (whale == null)
            return;

        whale.whaleName = GetRandomName();

        whale.sizeMultiplier = Random.Range(sizeRange.x, sizeRange.y);

        whale.tintColor = GetRandomColour();

        whale.ApplyVisualVariation();
    }

    /* Returns a random whale name from the configured list. */
    string GetRandomName()
    {
        if (possibleNames == null || possibleNames.Length == 0)
            return "Wild Whale";

        return possibleNames[Random.Range(0, possibleNames.Length)];
    }

    /* Returns a random whale tint colour from the configured list. */
    Color GetRandomColour()
    {
        if (possibleColours == null || possibleColours.Length == 0)
            return Color.white;

        return possibleColours[Random.Range(0, possibleColours.Length)];
    }
}