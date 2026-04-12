using UnityEngine;
using UnityEngine.InputSystem;

public class WhaleCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 8f;
    public float distanceMin = 3f;
    public float distanceMax = 20f;
    public float zoomSpeed = 2f;
    public float zoomSmoothing = 8f;
    public float pitch = 50f;
    public float pitchMin = 20f;
    public float pitchMax = 80f;
    public float pitchSpeed = 30f;
    public float followSpeed = 5f;

    float targetDistance;

    void Start()
    {
        targetDistance = distance;
    }

    void Update()
    {
        // Pitch control
        if (Keyboard.current.upArrowKey.isPressed)
            pitch = Mathf.Clamp(pitch + pitchSpeed * Time.deltaTime, pitchMin, pitchMax);
        if (Keyboard.current.downArrowKey.isPressed)
            pitch = Mathf.Clamp(pitch - pitchSpeed * Time.deltaTime, pitchMin, pitchMax);

        // Zoom
        float scroll = Mouse.current.scroll.ReadValue().y;
        targetDistance = Mathf.Clamp(targetDistance - scroll * zoomSpeed, distanceMin, distanceMax);
        distance = Mathf.Lerp(distance, targetDistance, zoomSmoothing * Time.deltaTime);

        if (target == null) return;

        Quaternion rot = Quaternion.Euler(pitch, target.eulerAngles.y, 0);
        Vector3 desiredPos = target.position - rot * Vector3.forward * distance;

        transform.position = Vector3.Lerp(transform.position, desiredPos, followSpeed * Time.deltaTime);
        transform.LookAt(target.position);
    }
}