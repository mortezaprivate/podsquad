using UnityEngine;

public class WhaleTail : MonoBehaviour
{
    [Header("Tail Motion Settings")]
    [Tooltip("Base oscillation frequency of the tail")]
    public float tailFreq = 0.8f;

    [Tooltip("Maximum rotation angle (degrees)")]
    public float tailAmount = 25f;

    [Tooltip("Axis of rotation (e.g. X = up/down flapping, Y = side, Z = twist)")]
    public Vector3 rotationAxis = Vector3.right;

    [Tooltip("Multiplier for how much speed affects tail movement")]
    public float speedInfluence = 2f;

    [Header("Pivot Adjustment")]
    [Tooltip("Offset from the original pivot point (local space)")]
    public Vector3 pivotOffset = Vector3.zero;

    // Reference to movement script (used to get speed)
    WhaleMovement whaleMovement;

    // Original rotation so animation is applied relative to it
    Quaternion initialLocalRotation;

    // Original local position (used when applying pivot offset)
    Vector3 initialLocalPosition;

    void Start()
    {
        // Get movement component from parent
        whaleMovement = GetComponentInParent<WhaleMovement>();

        // Store initial transform state
        initialLocalRotation = transform.localRotation;
        initialLocalPosition = transform.localPosition;
    }

    void Update()
    {
        // Get whale speed (fallback to 0 if missing)
        float speed = whaleMovement != null ? Mathf.Abs(whaleMovement.currentSpeed) : 0f;

        // Normalize speed to 0–1 range
        float normalised = Mathf.Clamp01(speed / speedInfluence);

        // Create oscillating angle using sine wave
        float angle = Mathf.Sin(Time.time * tailFreq * Mathf.PI * 2f)
                      * tailAmount
                      * normalised;

        // Apply pivot offset BEFORE rotation
        transform.localPosition = initialLocalPosition + pivotOffset;

        // Apply rotation around chosen axis
        Quaternion rotation = Quaternion.AngleAxis(angle, rotationAxis.normalized);

        // Combine with initial rotation so it animates relative to original pose
        transform.localRotation = initialLocalRotation * rotation;
    }
}