using UnityEngine;

public class BabyWhaleFollower : MonoBehaviour
{
    [Header("References")]
    public Transform motherWhale;
    public Transform mainCamera;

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

    [Header("Distance Tracking")]
    public float currentDistanceFromMother;

    [Header("Positioning")]
    public float verticalOffset = 0f;

    private float sideBias;

    [Header("Whisper")]
    [SerializeField] private AudioClip[] whisperSounds;
    //public WhisperVisual whisperVisualPrefab;
    //public Transform whisperOrigin;


    void Start()
    {
        // Baby chooses left or right side when the scene starts
        sideBias = Random.value < 0.5f ? -1f : 1f;
    }

    void Update()
    {
        if (motherWhale == null) return;

        currentDistanceFromMother = Vector3.Distance(transform.position, motherWhale.position);

        FollowMother();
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

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            followSpeed * Time.deltaTime
        );

        // Desired directions
        Vector3 followDirection = motherWhale.forward; // swim with mum
        Vector3 toMother = (motherWhale.position - transform.position).normalized; // slight awareness

        // Blend them (0 = fully forward, 1 = fully look at mum)
        float lookAtMotherInfluence = 0.25f;

        Vector3 blendedDirection = Vector3.Lerp(
            followDirection,
            toMother,
            lookAtMotherInfluence
        ).normalized;

        if (blendedDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(blendedDirection);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }

    public void MoveBabyRelativeToCamera(float distanceFromMother, float angleDegrees)
    {
        if (motherWhale == null || mainCamera == null) return;

        Vector3 cameraForward = mainCamera.forward;
        cameraForward.y = 0f;
        cameraForward.Normalize();

        Vector3 rotatedDirection =
            Quaternion.Euler(0f, angleDegrees, 0f) * cameraForward;

        Vector3 targetPosition =
            motherWhale.position +
            rotatedDirection * distanceFromMother +
            Vector3.up * verticalOffset;

        transform.position = targetPosition;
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
        if (CanWhisper())
        {
            if (whisperSounds != null && whisperSounds.Length > 0)
            {

                // Play whisper response
                SoundFXManager.instance.PlayWhaleCall(whisperSounds, transform, 0.6f, 0.3f, 1f);

                /*
                if (whisperVisualPrefab != null && whisperOrigin != null)
                {
                    WhisperVisual visual = Instantiate(
                        whisperVisualPrefab,
                        whisperOrigin.position,
                        whisperOrigin.rotation
                    );

                    visual.transform.SetParent(whisperOrigin);
                    visual.transform.localPosition = Vector3.zero;
                    visual.transform.localRotation = Quaternion.identity;
                }
                */
            }
        }
    }
}