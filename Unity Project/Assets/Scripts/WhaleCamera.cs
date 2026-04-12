using UnityEngine;
using UnityEngine.InputSystem;

public class WhaleCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Distance")]
    public float distance = 8f;
    public float distanceMin = 3f;
    public float distanceMax = 20f;
    public float zoomSpeed = 2f;
    public float zoomSmoothing = 8f;

    [Header("Pitch")]
    public float pitch = 30f;
    public float pitchMin = 5f;
    public float pitchMax = 80f;

    [Header("Mouse Look (Right-Click)")]
    public float mouseSensitivity = 3f;

    [Header("Return Behind Whale")]
    public float returnSpeed = 2f;

    [Header("Follow")]
    public float followSpeed = 5f;

    float yaw;
    float targetDistance;
    bool isOrbiting;

    void Start()
    {
        targetDistance = distance;

        if (target != null)
            yaw = target.eulerAngles.y;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // --- Right-click orbit ---
        bool rightMouseDown = Mouse.current.rightButton.isPressed;

        if (rightMouseDown)
        {
            isOrbiting = true;
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            yaw   += mouseDelta.x * mouseSensitivity * 0.1f;
            pitch -= mouseDelta.y * mouseSensitivity * 0.1f;
            pitch  = Mathf.Clamp(pitch, pitchMin, pitchMax);
        }
        else
        {
            isOrbiting = false;
        }

        // --- Return behind whale when moving and not orbiting ---
        if (!isOrbiting)
        {
            WhaleMovement whale = target.GetComponent<WhaleMovement>();
            bool isMoving = whale != null && Mathf.Abs(whale.currentSpeed) > 0.01f;

            if (isMoving)
            {
                float behindYaw = target.eulerAngles.y;
                yaw = Mathf.LerpAngle(yaw, behindYaw, returnSpeed * Time.deltaTime);
            }
        }

        // --- Zoom ---
        float scroll = Mouse.current.scroll.ReadValue().y;
        targetDistance = Mathf.Clamp(targetDistance - scroll * zoomSpeed, distanceMin, distanceMax);
        distance = Mathf.Lerp(distance, targetDistance, zoomSmoothing * Time.deltaTime);

        // --- Position & Look ---
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desiredPos = target.position - rot * Vector3.forward * distance;

        transform.position = Vector3.Lerp(transform.position, desiredPos, followSpeed * Time.deltaTime);
        transform.LookAt(target.position);
    }
}