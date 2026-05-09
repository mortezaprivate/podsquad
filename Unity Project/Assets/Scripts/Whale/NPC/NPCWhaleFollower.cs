using UnityEngine;

public class NPCWhaleFollower : MonoBehaviour
{
    [Header("Follow Target")]
    public Transform leader;

    [Header("Following")]
    public float preferredDistance = 7f;
    public float baseFollowSpeed = 1.5f;
    public float rotationSpeed = 4f;

    [Header("Speed Variation")]
    public float minSpeedMultiplier = 0.75f;
    public float maxSpeedMultiplier = 1.35f;
    public float speedChangeIntervalMin = 3f;
    public float speedChangeIntervalMax = 7f;
    public float speedBlendRate = 0.8f;

    [Header("Pod Positioning")]
    public float preferredSideOffset = 3f;

    [Tooltip("Static vertical offset from the whale's pod height. Usually keep this 0.")]
    public float verticalOffset = 0f;

    [Header("Vertical Movement")]
    [Tooltip("If false, the NPC keeps its own stable Y height instead of copying the leader whale's Y movement.")]
    public bool followLeaderY = true;

    [Tooltip("How slowly the whale adjusts vertically. Lower = smoother/slower.")]
    public float verticalFollowSpeed = 0.25f;

    [Header("Natural Movement")]
    public float sideSwayAmount = 0.8f;
    public float sideSwaySpeed = 0.8f;

    [Tooltip("How much the whale drifts closer/further behind the leader.")]
    public float forwardSwayAmount = 1.8f;

    [Tooltip("Lower = slower forward/back drifting.")]
    public float forwardSwaySpeed = 0.28f;

    [Tooltip("Set to 0 to fully remove vertical bob.")]
    public float verticalBobAmount = 0f;

    [Tooltip("Lower = slower vertical movement.")]
    public float verticalBobSpeed = 0.18f;

    [Header("Rotation")]
    [Range(0f, 1f)]
    public float lookAtLeaderInfluence = 0.2f;

    private float sideBias = 1f;
    private float distanceBias = 1f;
    private float timeOffset;

    private float currentSpeedMultiplier = 1f;
    private float targetSpeedMultiplier = 1f;
    private float speedChangeTimer;

    private float stableY;

    public void SetLeader(Transform newLeader)
    {
        leader = newLeader;
    }

    // Called by PodManager.
    // x = side position, y = vertical position, z = distance behind leader.
    public void SetFollowOffset(Vector3 offset)
    {
        preferredSideOffset = Mathf.Abs(offset.x);
        preferredDistance = Mathf.Abs(offset.z);

        sideBias = offset.x < 0f ? -1f : 1f;
        distanceBias = 1f;

        // Keep this, but PodManager now sends 0 by default.
        verticalOffset = offset.y;
    }

    void Start()
    {
        timeOffset = Random.Range(0f, 100f);
        stableY = transform.position.y;

        if (Mathf.Approximately(sideBias, 0f))
            sideBias = Random.value < 0.5f ? -1f : 1f;

        PickNewSpeedMultiplier();
    }

    void OnEnable()
    {
        // When the whale joins the pod, lock its current height as its stable height.
        stableY = transform.position.y;
    }

    void Update()
    {
        if (leader == null)
            return;

        UpdateSpeedVariation();
        FollowLeader();
    }

    void UpdateSpeedVariation()
    {
        speedChangeTimer -= Time.deltaTime;

        if (speedChangeTimer <= 0f)
            PickNewSpeedMultiplier();

        currentSpeedMultiplier = Mathf.Lerp(
            currentSpeedMultiplier,
            targetSpeedMultiplier,
            speedBlendRate * Time.deltaTime
        );
    }

    void PickNewSpeedMultiplier()
    {
        targetSpeedMultiplier = Random.Range(minSpeedMultiplier, maxSpeedMultiplier);
        speedChangeTimer = Random.Range(speedChangeIntervalMin, speedChangeIntervalMax);
    }

    void FollowLeader()
    {
        float t = Time.time + timeOffset;

        float sideOffset =
            sideBias * preferredSideOffset +
            Mathf.Sin(t * sideSwaySpeed) * sideSwayAmount;

        float distanceOffset =
            preferredDistance +
            Mathf.Sin(t * forwardSwaySpeed) * forwardSwayAmount;

        float verticalBob =
            Mathf.Sin(t * verticalBobSpeed) * verticalBobAmount;

        // Use the leader's X/Z, but optionally ignore their Y movement.
        Vector3 leaderBasePosition = leader.position;

        float targetY;

        if (followLeaderY)
        {
            targetY = leader.position.y + verticalOffset + verticalBob;
        }
        else
        {
            targetY = stableY + verticalOffset + verticalBob;
        }

        stableY = Mathf.Lerp(
            stableY,
            targetY,
            verticalFollowSpeed * Time.deltaTime
        );

        Vector3 targetPosition =
            leaderBasePosition
            - leader.forward * distanceOffset * distanceBias
            + leader.right * sideOffset;

        targetPosition.y = stableY;

        float currentFollowSpeed = baseFollowSpeed * currentSpeedMultiplier;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            currentFollowSpeed * Time.deltaTime
        );

        RotateNaturally();
    }

    void RotateNaturally()
    {
        Vector3 followDirection = leader.forward;
        followDirection.y = 0f;

        Vector3 toLeader = leader.position - transform.position;
        toLeader.y = 0f;

        if (toLeader.sqrMagnitude < 0.01f)
            toLeader = followDirection;

        Vector3 blendedDirection = Vector3.Lerp(
            followDirection.normalized,
            toLeader.normalized,
            lookAtLeaderInfluence
        ).normalized;

        if (blendedDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(blendedDirection, Vector3.up);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }
}