using UnityEngine;
using UnityEngine.InputSystem;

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
    [Tooltip("Horizontal offset — positive = camera shifts right (over-the-shoulder).")]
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
    float targetDistance;

    void Start()
    {
        targetDistance = distance;

        if (target != null)
            yaw = target.eulerAngles.y;

        // Lock and hide the cursor (Fortnite-style)
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // --- Mouse look (always active, cursor locked) ---
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        yaw   += mouseDelta.x * mouseSensitivity * 0.1f;
        pitch -= mouseDelta.y * mouseSensitivity * 0.1f;
        pitch  = Mathf.Clamp(pitch, pitchMin, pitchMax);

        // --- Zoom ---
        float scroll = Mouse.current.scroll.ReadValue().y;
        targetDistance = Mathf.Clamp(targetDistance - scroll * zoomSpeed, distanceMin, distanceMax);
        distance = Mathf.Lerp(distance, targetDistance, zoomSmoothing * Time.deltaTime);

        // --- Position & Look ---
        // Offset the pivot point so the whale sits lower on screen
        Vector3 pivotPoint = target.position + Vector3.up * lookAboveTarget;

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desiredPos = pivotPoint - rot * Vector3.forward * distance;

        // Apply shoulder offset (shift camera right in its local space)
        desiredPos += rot * Vector3.right * shoulderOffset;

        transform.position = Vector3.Lerp(transform.position, desiredPos, followSpeed * Time.deltaTime);
        transform.LookAt(pivotPoint);
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}