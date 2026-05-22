using UnityEngine;

/* Controls free-roaming wandering movement for wild NPC whales. */
public class NPCWhaleWildMovement : MonoBehaviour
{
    [Header("Wandering")]

    // Radius the whale can wander around its centre point.
    public float wanderRadius = 12f;

    // Movement speed while wandering.
    public float moveSpeed = 1.2f;

    // Rotation smoothing speed.
    public float rotationSpeed = 2.5f;

    // Minimum wait time at a wander target.
    public float minTimeAtPoint = 2f;

    // Maximum wait time at a wander target.
    public float maxTimeAtPoint = 5f;

    [Header("Natural Movement")]

    // Side-to-side sway amount.
    public float sideSwayAmount = 0.5f;

    // Speed of side-to-side sway.
    public float sideSwaySpeed = 0.7f;

    // Vertical bobbing amount.
    public float verticalBobAmount = 0.2f;

    // Speed of vertical bobbing.
    public float verticalBobSpeed = 0.9f;

    [Header("Optional Bounds")]

    // Optional transform used as the wander centre.
    public Transform centrePoint;

    [Header("Terrain Safety")]

    // Whether terrain collision checks are used for wander targets.
    [SerializeField] bool avoidTerrainTargets = true;

    // Layers treated as terrain during raycasts.
    [SerializeField] LayerMask terrainCollisionLayers = 1;

    // Water surface height.
    [SerializeField] float waterLevel = 0f;

    // Minimum depth below the water surface.
    [SerializeField] float minDepthBelowWater = 2f;

    // Required clearance above terrain.
    [SerializeField] float terrainClearance = 4f;

    // Number of attempts when searching for a safe target.
    [SerializeField] int targetSearchAttempts = 20;

    // Height above the scene used for terrain raycasts.
    [SerializeField] float terrainRaycastHeight = 120f;

    // Centre position used for wandering.
    private Vector3 startPosition;

    // Current movement target.
    private Vector3 targetPosition;

    // Timer spent waiting at the current target.
    private float waitTimer;

    // Unique time offset for movement variation.
    private float personalTimeOffset;

    // Whether a runtime wander centre has been assigned.
    private bool hasRuntimeCentre;

    /* Sets the centre point used for wandering movement. */
    public void SetWanderCentre(Vector3 centre)
    {
        startPosition = ClampBelowWater(centre);

        hasRuntimeCentre = true;
    }

    /* Initializes wandering movement and chooses the first target. */
    void Start()
    {
        if (!hasRuntimeCentre)
            startPosition = centrePoint != null ? centrePoint.position : transform.position;

        startPosition = ClampBelowWater(startPosition);
        transform.position = ClampBelowWater(transform.position);

        personalTimeOffset = Random.Range(0f, 100f);

        ChooseNewTarget();
    }

    /* Updates wandering movement every frame. */
    void Update()
    {
        MoveWild();
    }

    /* Moves the whale toward its wander target with natural sway. */
    void MoveWild()
    {
        float distance = Vector3.Distance(transform.position, targetPosition);

        // Wait briefly when reaching a target position.
        if (distance < 1.2f)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
                ChooseNewTarget();

            RotateNaturally();

            return;
        }

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        // Add natural sway and bobbing movement.
        Vector3 sway =
            transform.right * Mathf.Sin((Time.time + personalTimeOffset) * sideSwaySpeed) * sideSwayAmount
            + Vector3.up * Mathf.Sin((Time.time + personalTimeOffset) * verticalBobSpeed) * verticalBobAmount;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition + sway,
            moveSpeed * Time.deltaTime
        );

        // Smoothly rotate toward the movement direction.
        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }

    /* Smoothly stabilizes the whale rotation while waiting. */
    void RotateNaturally()
    {
        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;

        if (flatForward.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    /* Chooses a new safe wander target position. */
    void ChooseNewTarget()
    {
        for (int i = 0; i < targetSearchAttempts; i++)
        {
            Vector3 candidate = GetRandomWanderPosition();

            if (!avoidTerrainTargets || IsClearOfTerrain(candidate))
            {
                targetPosition = candidate;

                waitTimer = Random.Range(minTimeAtPoint, maxTimeAtPoint);

                return;
            }
        }

        // Fallback to the wander centre if no valid target is found.
        targetPosition = startPosition;

        waitTimer = Random.Range(minTimeAtPoint, maxTimeAtPoint);
    }

    /* Returns a random wander position around the centre point. */
    Vector3 GetRandomWanderPosition()
    {
        Vector2 randomCircle = Random.insideUnitCircle * wanderRadius;

        return ClampBelowWater(startPosition + new Vector3(
            randomCircle.x,
            Random.Range(-1f, 1f),
            randomCircle.y
        ));
    }

    /* Clamps a position so it stays underwater. */
    Vector3 ClampBelowWater(Vector3 position)
    {
        float maxY = waterLevel - minDepthBelowWater;

        if (position.y > maxY)
            position.y = maxY;

        return position;
    }

    /* Checks whether a target position is safely above terrain. */
    bool IsClearOfTerrain(Vector3 position)
    {
        Vector3 rayOrigin = new Vector3(
            position.x,
            Mathf.Max(position.y, waterLevel) + terrainRaycastHeight,
            position.z);

        float rayDistance = terrainRaycastHeight * 2f + Mathf.Abs(position.y - waterLevel);

        if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayDistance,
                terrainCollisionLayers, QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        return hit.point.y <= position.y - terrainClearance;
    }
}