using UnityEngine;
using UnityEngine.InputSystem;

// Third-person camera that follows the whale, handles mouse look, and supports zoom.
public class WhaleCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Distance")]
    public float distance = 12f;
    public float distanceMin = 3f;
    public float distanceMax = 30f;
    public float zoomSpeed = 2f;
    public float zoomSmoothing = 8f;

    [Header("Screen Offset (Fortnite-style)")]
    [Tooltip("Pushes the focus point above the whale so it sits lower on screen.")]
    public float lookAboveTarget = 3f;
    [Tooltip("Horizontal offset - positive = camera shifts right (over-the-shoulder).")]
    public float shoulderOffset = 1.5f;

    [Header("Pitch")]
    public float pitch = 30f;
    public float pitchMin = -45f;
    public float pitchMax = 80f;

    [Header("Mouse Look")]
    public float mouseSensitivity = 3f;

    [Header("Follow")]
    public float followSpeed = 5f;

    [HideInInspector] public float yaw;
    [HideInInspector] public float currentPitch { get { return pitch; } }

    // The zoom target changes instantly from scroll input, then distance smoothly catches up.
    float targetDistance;

    void Start()
    {
        // Start zoom from the inspector distance value.
        targetDistance = distance;

        // Match the camera's starting yaw to the whale, so it begins facing the same direction.
        if (target != null)
            yaw = target.eulerAngles.y;

        // Lock and hide the cursor so mouse movement controls the camera instead of the pointer.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Mouse look is always active while the cursor is locked.
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        // Horizontal mouse movement spins around the whale.
        yaw   += mouseDelta.x * mouseSensitivity * 0.1f;

        // Vertical mouse movement changes pitch, then clamps so the camera cannot flip too far.
        pitch -= mouseDelta.y * mouseSensitivity * 0.1f;
        pitch  = Mathf.Clamp(pitch, pitchMin, pitchMax);

        // Mouse wheel changes the target zoom distance.
        float scroll = Mouse.current.scroll.ReadValue().y;
        targetDistance = Mathf.Clamp(targetDistance - scroll * zoomSpeed, distanceMin, distanceMax);

        // Smooth the real distance so zooming feels less jumpy.
        distance = Mathf.Lerp(distance, targetDistance, zoomSmoothing * Time.deltaTime);

        // Offset the pivot point upward so the whale sits lower on screen.
        Vector3 pivotPoint = target.position + Vector3.up * lookAboveTarget;

        // Build a camera rotation from our pitch/yaw values.
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);

        // Move backward from the pivot by the current zoom distance.
        Vector3 desiredPos = pivotPoint - rot * Vector3.forward * distance;

        // Apply shoulder offset by shifting camera right in its own local space.
        desiredPos += rot * Vector3.right * shoulderOffset;

        // Smooth follow keeps the camera from snapping directly to the desired position.
        transform.position = Vector3.Lerp(transform.position, desiredPos, followSpeed * Time.deltaTime);

        // Always look back at the pivot point above the whale.
        transform.LookAt(pivotPoint);
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            // Re-lock the cursor when the player alt-tabs away and comes back.
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
