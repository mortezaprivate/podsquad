using UnityEngine;

public class NPCWhaleWildMovement : MonoBehaviour
{
    [Header("Wandering")]
    public float wanderRadius = 12f;
    public float moveSpeed = 1.2f;
    public float rotationSpeed = 2.5f;
    public float minTimeAtPoint = 2f;
    public float maxTimeAtPoint = 5f;

    [Header("Natural Movement")]
    public float sideSwayAmount = 0.5f;
    public float sideSwaySpeed = 0.7f;
    public float verticalBobAmount = 0.2f;
    public float verticalBobSpeed = 0.9f;

    [Header("Optional Bounds")]
    public Transform centrePoint;

    [Header("Terrain Safety")]
    [SerializeField] bool avoidTerrainTargets = true;
    [SerializeField] LayerMask terrainCollisionLayers = 1;
    [SerializeField] float waterLevel = 0f;
    [SerializeField] float minDepthBelowWater = 2f;
    [SerializeField] float terrainClearance = 4f;
    [SerializeField] int targetSearchAttempts = 20;
    [SerializeField] float terrainRaycastHeight = 120f;

    private Vector3 startPosition;
    private Vector3 targetPosition;
    private float waitTimer;
    private float personalTimeOffset;
    private bool hasRuntimeCentre;

    public void SetWanderCentre(Vector3 centre)
    {
        startPosition = ClampBelowWater(centre);
        hasRuntimeCentre = true;
    }

    void Start()
    {
        if (!hasRuntimeCentre)
            startPosition = centrePoint != null ? centrePoint.position : transform.position;

        startPosition = ClampBelowWater(startPosition);
        transform.position = ClampBelowWater(transform.position);
        personalTimeOffset = Random.Range(0f, 100f);

        ChooseNewTarget();
    }

    void Update()
    {
        MoveWild();
    }

    void MoveWild()
    {
        float distance = Vector3.Distance(transform.position, targetPosition);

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

        Vector3 sway =
            transform.right * Mathf.Sin((Time.time + personalTimeOffset) * sideSwaySpeed) * sideSwayAmount
            + Vector3.up * Mathf.Sin((Time.time + personalTimeOffset) * verticalBobSpeed) * verticalBobAmount;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition + sway,
            moveSpeed * Time.deltaTime
        );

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

        targetPosition = startPosition;
        waitTimer = Random.Range(minTimeAtPoint, maxTimeAtPoint);
    }

    Vector3 GetRandomWanderPosition()
    {
        Vector2 randomCircle = Random.insideUnitCircle * wanderRadius;

        return ClampBelowWater(startPosition + new Vector3(
            randomCircle.x,
            Random.Range(-1f, 1f),
            randomCircle.y
        ));
    }

    Vector3 ClampBelowWater(Vector3 position)
    {
        float maxY = waterLevel - minDepthBelowWater;
        if (position.y > maxY)
            position.y = maxY;

        return position;
    }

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
