using UnityEngine;

public class BabyWhaleFollower : MonoBehaviour
{
    public enum BabyState
    {
        FollowingMother,
        Separated
    }

    [Header("References")]
    public Transform motherWhale;
    public Transform mainCamera;

    [Header("State")]
    public BabyState currentState = BabyState.FollowingMother;
    public bool IsSeparated => currentState == BabyState.Separated;

    [Header("Following")]
    public float preferredDistance = 4.5f;
    public float followSpeed = 1.5f;
    public float rotationSpeed = 4f;

    [Header("Natural Movement")]
    public float preferredSideOffset = 1.5f;
    public float sideSwayAmount = 0.6f;
    public float sideSwaySpeed = 0.8f;
    public float verticalBobAmount = 0.5f;
    public float verticalBobSpeed = 1.5f;

    [Header("Approach / Whisper")]
    public float approachDistance = 2.5f;
    public float approachFacingThreshold = 0.65f;
    public bool motherIsFacingBaby;
    public bool babyInWhisperRange;
    public float whisperRange = 8f;

    [Header("Separated Behaviour")]
    public float rejoinDistance = 6f;
    public float separatedSwimSpeed = 2f;
    public float separatedWanderRadius = 8f;
    public float separatedTargetChangeInterval = 3f;
    public float separatedTurnSpeed = 2.5f;

    [Tooltip("When separated, keep baby roughly at this vertical offset from the separation point.")]
    public float separatedVerticalBobAmount = 1.2f;

    [Header("Distance Tracking")]
    public float currentDistanceFromMother;

    [Header("Positioning")]
    public float verticalOffset = 0f;

    [Header("Disturbance Response")]
    [Tooltip("How quickly the calf moves into and out of a temporary disturbance dive.")]
    public float disturbanceDiveBlendSpeed = 1.5f;

    [Tooltip("Small sideways shake applied while the calf is disturbed.")]
    public float disturbanceShudderAmount = 0.18f;

    [Tooltip("How quickly the calf shudders while disturbed.")]
    public float disturbanceShudderSpeed = 18f;

    [Header("Whisper")]
    [SerializeField] private AudioClip[] whisperSounds;
    public WhisperVisual whisperVisualPrefab;
    public Transform whisperOrigin;
    [SerializeField] private AudioClip[] callSounds;

    private float sideBias;

    private Vector3 separatedAnchorPosition;
    private Vector3 separatedTargetPosition;
    private float separatedTargetTimer;
    private float disturbanceDiveTimer;
    private float disturbanceShudderTimer;
    private float targetDisturbanceDiveOffset;
    private float currentDisturbanceDiveOffset;
    private float currentDisturbanceShudderStrength;

    void Start()
    {
        sideBias = Random.value < 0.5f ? -1f : 1f;

        separatedAnchorPosition = transform.position;
        PickNewSeparatedTarget();
    }

    void Update()
    {
        if (motherWhale == null) return;

        currentDistanceFromMother = Vector3.Distance(transform.position, motherWhale.position);
        UpdateDisturbanceDive();

        if (currentState == BabyState.FollowingMother)
        {
            FollowMother();
        }
        else if (currentState == BabyState.Separated)
        {
            SwimAroundSeparatedSpot();

            if (currentDistanceFromMother <= rejoinDistance)
            {
                RejoinMother();
            }
        }
    }

    void FollowMother()
    {
        float t = Time.time;

        Vector3 directionFromMother = (transform.position - motherWhale.position).normalized;

        if (directionFromMother == Vector3.zero)
        {
            directionFromMother = -motherWhale.forward;
        }

        float sideOffset =
            sideBias * preferredSideOffset +
            Mathf.Sin(t * sideSwaySpeed) * sideSwayAmount;

        float verticalBob =
            Mathf.Sin(t * verticalBobSpeed) * verticalBobAmount;

        Vector3 targetPosition =
            motherWhale.position +
            directionFromMother * GetCurrentPreferredDistance() +
            motherWhale.right * sideOffset +
            Vector3.up * (verticalOffset + verticalBob);
        targetPosition.y += currentDisturbanceDiveOffset;

        if (currentDisturbanceShudderStrength > 0.001f)
        {
            float shudder =
                Mathf.Sin(Time.time * disturbanceShudderSpeed) *
                disturbanceShudderAmount *
                currentDisturbanceShudderStrength;

            targetPosition += motherWhale.right * shudder;
        }

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            followSpeed * Time.deltaTime
        );

        Vector3 followDirection = motherWhale.forward;
        Vector3 toMother = (motherWhale.position - transform.position).normalized;

        float lookAtMotherInfluence = 0.25f;

        Vector3 blendedDirection = Vector3.Lerp(
            followDirection,
            toMother,
            lookAtMotherInfluence
        ).normalized;

        RotateTowards(blendedDirection, rotationSpeed);
    }

    void SwimAroundSeparatedSpot()
    {
        separatedTargetTimer -= Time.deltaTime;

        if (separatedTargetTimer <= 0f ||
            Vector3.Distance(transform.position, separatedTargetPosition) < 1.5f)
        {
            PickNewSeparatedTarget();
        }

        Vector3 toTarget = separatedTargetPosition - transform.position;

        if (toTarget.sqrMagnitude > 0.05f)
        {
            Vector3 direction = toTarget.normalized;

            transform.position += direction * separatedSwimSpeed * Time.deltaTime;

            RotateTowards(direction, separatedTurnSpeed);
        }
    }

    void PickNewSeparatedTarget()
    {
        separatedTargetTimer = separatedTargetChangeInterval;

        Vector2 randomCircle = Random.insideUnitCircle * separatedWanderRadius;

        float bob = Mathf.Sin(Time.time * verticalBobSpeed) * separatedVerticalBobAmount;

        separatedTargetPosition =
            separatedAnchorPosition +
            new Vector3(randomCircle.x, bob, randomCircle.y);
    }

    void RotateTowards(Vector3 direction, float speed)
    {
        if (direction.sqrMagnitude < 0.01f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            speed * Time.deltaTime
        );
    }

    public void MoveBabyRelativeToWorldZ(float distanceFromMother, float angleDegrees)
    {
        if (motherWhale == null) return;

        Vector3 positiveZDirection = Vector3.forward;

        Vector3 rotatedDirection =
            Quaternion.Euler(0f, angleDegrees, 0f) * positiveZDirection;

        Vector3 targetPosition =
            motherWhale.position +
            rotatedDirection * distanceFromMother +
            Vector3.up * verticalOffset;

        transform.position = targetPosition;
    }

    public void SeparateBabyRelativeToWorldZ(float distanceFromMother, float angleDegrees)
    {
        MoveBabyRelativeToWorldZ(distanceFromMother, angleDegrees);
        SeparateBabyAtCurrentPosition();
    }

    public void SeparateBabyAtWorldPosition(Vector3 worldPosition)
    {
        transform.position = worldPosition;
        SeparateBabyAtCurrentPosition();
    }

    public void SeparateBabyAtCurrentPosition()
    {
        currentState = BabyState.Separated;

        separatedAnchorPosition = transform.position;
        PickNewSeparatedTarget();

        if (NotificationPopupController.Instance != null)
        {
            NotificationPopupController.Instance.Show(
                "Oh no! Baby Whale has been separated from the pod!\nPress F to call and find her!",
                3f
            );
        }
        else
        {
            Debug.LogWarning("No NotificationPopupController instance found.");
        }

        Debug.Log("Baby whale has been separated from the mother.");
    }

    public void RejoinMother()
    {
        currentState = BabyState.FollowingMother;

        if (NotificationPopupController.Instance != null)
        {
            NotificationPopupController.Instance.Show(
                "You found Baby Whale! She is now back with the pod",
                3f
            );
        }
        else
        {
            Debug.LogWarning("No NotificationPopupController instance found.");
        }

        Debug.Log("Baby whale has rejoined the mother.");
    }

    public void TriggerDisturbanceDive(float depth, float duration)
    {
        if (currentState != BabyState.FollowingMother)
            return;

        targetDisturbanceDiveOffset = -Mathf.Abs(depth);
        disturbanceDiveTimer = Mathf.Max(0f, duration);
        disturbanceShudderTimer = disturbanceDiveTimer;
    }

    public void ClearDisturbanceDive()
    {
        disturbanceDiveTimer = 0f;
        disturbanceShudderTimer = 0f;
        targetDisturbanceDiveOffset = 0f;
    }

    void UpdateDisturbanceDive()
    {
        if (disturbanceDiveTimer > 0f)
        {
            disturbanceDiveTimer -= Time.deltaTime;
        }
        else
        {
            targetDisturbanceDiveOffset = 0f;
        }

        if (disturbanceShudderTimer > 0f)
        {
            disturbanceShudderTimer -= Time.deltaTime;
        }

        currentDisturbanceDiveOffset = Mathf.Lerp(
            currentDisturbanceDiveOffset,
            targetDisturbanceDiveOffset,
            disturbanceDiveBlendSpeed * Time.deltaTime
        );

        float targetShudderStrength = disturbanceShudderTimer > 0f ? 1f : 0f;
        currentDisturbanceShudderStrength = Mathf.Lerp(
            currentDisturbanceShudderStrength,
            targetShudderStrength,
            disturbanceDiveBlendSpeed * Time.deltaTime
        );
    }

    float GetCurrentPreferredDistance()
    {
        Vector3 toBaby = (transform.position - motherWhale.position).normalized;

        float facingDot = Vector3.Dot(motherWhale.forward, toBaby);

        motherIsFacingBaby = facingDot > approachFacingThreshold;

        if (motherIsFacingBaby)
        {
            return approachDistance;
        }

        return preferredDistance;
    }

    public bool CanWhisper()
    {
        babyInWhisperRange = currentDistanceFromMother <= whisperRange;
        return babyInWhisperRange;
    }

    public void Whisper()
    {
        if (whisperSounds != null && whisperSounds.Length > 0)
        {
            SoundFXManager.instance.PlayWhaleCall(whisperSounds, transform, 0.4f, 0.3f, 1f);
        }

        SpawnWhisperVisual();
    }

    public void Call(float volume = 0.5f)
    {
        if (callSounds != null && callSounds.Length > 0)
        {
            SoundFXManager.instance.PlayWhaleCall(callSounds, transform, volume, 0.3f, 1f);
        }

        SpawnWhisperVisual();
    }

    void SpawnWhisperVisual()
    {
        if (whisperVisualPrefab == null || whisperOrigin == null) return;

        WhisperVisual visual = Instantiate(
            whisperVisualPrefab,
            whisperOrigin.position,
            whisperOrigin.rotation
        );

        visual.transform.SetParent(whisperOrigin);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
    }
}
