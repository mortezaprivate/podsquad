using UnityEngine;

/* Controls NPC whale pod-following movement with natural sway and speed variation. */
public class NPCWhaleFollower : MonoBehaviour
{
    [Header("Follow Target")]

    // Transform the whale follows within the pod.
    public Transform leader;

    [Header("Following")]

    // Preferred distance behind the leader.
    public float preferredDistance = 7f;

    // Base movement speed while following.
    public float baseFollowSpeed = 1.5f;

    // Rotation smoothing speed.
    public float rotationSpeed = 4f;

    [Header("Speed Variation")]

    // Minimum random speed multiplier.
    public float minSpeedMultiplier = 0.75f;

    // Maximum random speed multiplier.
    public float maxSpeedMultiplier = 1.35f;

    // Minimum time before changing speed multiplier.
    public float speedChangeIntervalMin = 3f;

    // Maximum time before changing speed multiplier.
    public float speedChangeIntervalMax = 7f;

    // Speed used to blend toward the target multiplier.
    public float speedBlendRate = 0.8f;

    [Header("Pod Positioning")]

    // Preferred horizontal offset from the leader.
    public float preferredSideOffset = 3f;

    [Tooltip("Static vertical offset from the whale's pod height. Usually keep this 0.")]

    // Vertical offset relative to pod height.
    public float verticalOffset = 0f;

    [Header("Vertical Movement")]
    [Tooltip("If false, the NPC keeps its own stable Y height instead of copying the leader whale's Y movement.")]

    // Whether the whale follows the leader's vertical movement.
    public bool followLeaderY = true;

    [Tooltip("How slowly the whale adjusts vertically. Lower = smoother/slower.")]

    // Smoothing speed for vertical movement.
    public float verticalFollowSpeed = 0.25f;

    [Header("Natural Movement")]

    // Side-to-side sway amount.
    public float sideSwayAmount = 0.8f;

    // Side-to-side sway speed.
    public float sideSwaySpeed = 0.8f;

    [Tooltip("How much the whale drifts closer/further behind the leader.")]

    // Forward and backward drifting amount.
    public float forwardSwayAmount = 1.8f;

    [Tooltip("Lower = slower forward/back drifting.")]

    // Forward and backward drifting speed.
    public float forwardSwaySpeed = 0.28f;

    [Tooltip("Set to 0 to fully remove vertical bob.")]

    // Vertical bobbing amount.
    public float verticalBobAmount = 0f;

    [Tooltip("Lower = slower vertical movement.")]

    // Vertical bobbing speed.
    public float verticalBobSpeed = 0.18f;

    [Header("Rotation")]

    // Blend between following direction and looking toward the leader.
    [Range(0f, 1f)]
    public float lookAtLeaderInfluence = 0.2f;

    // Direction bias for left/right side positioning.
    private float sideBias = 1f;

    // Bias applied to following distance.
    private float distanceBias = 1f;

    // Unique time offset for movement variation.
    private float timeOffset;

    // Current speed multiplier.
    private float currentSpeedMultiplier = 1f;

    // Target speed multiplier.
    private float targetSpeedMultiplier = 1f;

    // Timer until the next speed variation.
    private float speedChangeTimer;

    // Stable Y position when not following leader height.
    private float stableY;

    /* Assigns the whale leader transform. */
    public void SetLeader(Transform newLeader)
    {
        leader = newLeader;
    }

    /* Sets pod positioning offsets assigned by the PodManager. */
    public void SetFollowOffset(Vector3 offset)
    {
        // x = side position, y = vertical position, z = distance behind leader.
        preferredSideOffset = Mathf.Abs(offset.x);
        preferredDistance = Mathf.Abs(offset.z);

        sideBias = offset.x < 0f ? -1f : 1f;

        distanceBias = 1f;

        // PodManager usually sends 0 vertical offset by default.
        verticalOffset = offset.y;
    }

    /* Initializes movement variation values. */
    void Start()
    {
        timeOffset = Random.Range(0f, 100f);

        stableY = transform.position.y;

        // Randomly choose a side if no bias has been assigned.
        if (Mathf.Approximately(sideBias, 0f))
            sideBias = Random.value < 0.5f ? -1f : 1f;

        PickNewSpeedMultiplier();
    }

    /* Stores the whale's current height when enabled. */
    void OnEnable()
    {
        // Lock the whale's current height when joining the pod.
        stableY = transform.position.y;
    }

    /* Updates speed variation and following movement. */
    void Update()
    {
        if (leader == null)
            return;

        UpdateSpeedVariation();

        FollowLeader();
    }

    /* Smoothly blends between randomised speed multipliers. */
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

    /* Picks a new random movement speed multiplier. */
    void PickNewSpeedMultiplier()
    {
        targetSpeedMultiplier = Random.Range(minSpeedMultiplier, maxSpeedMultiplier);

        speedChangeTimer = Random.Range(speedChangeIntervalMin, speedChangeIntervalMax);
    }

    /* Moves the whale relative to the leader with natural movement offsets. */
    void FollowLeader()
    {
        float t = Time.time + timeOffset;

        // Calculate side sway movement.
        float sideOffset =
            sideBias * preferredSideOffset +
            Mathf.Sin(t * sideSwaySpeed) * sideSwayAmount;

        // Calculate forward/back drifting movement.
        float distanceOffset =
            preferredDistance +
            Mathf.Sin(t * forwardSwaySpeed) * forwardSwayAmount;

        // Calculate vertical bobbing movement.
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

        // Smoothly blend stable vertical position.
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

        // Smoothly move toward the target position.
        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            currentFollowSpeed * Time.deltaTime
        );

        RotateNaturally();
    }

    /* Smoothly rotates the whale toward the blended follow direction. */
    void RotateNaturally()
    {
        Vector3 followDirection = leader.forward;
        followDirection.y = 0f;

        Vector3 toLeader = leader.position - transform.position;
        toLeader.y = 0f;

        // Fallback to the leader's direction if overlapping.
        if (toLeader.sqrMagnitude < 0.01f)
            toLeader = followDirection;

        // Blend between facing forward and looking toward the leader.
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