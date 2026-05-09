using Unity.VisualScripting;
using UnityEngine;

public class WhaleMovement : MonoBehaviour
{
    public bool rotationLocked = false;
    public float swimSpeed = 2f;
    public float bankAmount = 20f;
    public float bankSmoothing = 3f;
    public float turnSmoothing = 8f;
    public float pitchSmoothing = 5f;
    public float verticalSpeed = 2f;

    // Below is related to the fish net entanglement
    public bool isStuck = false;
    public bool isBeingPushed = false;
    public bool isBeingCut = false;
    [HideInInspector] public float currentSpeed = 0f;
    [HideInInspector] public float speedMultiplier = 1f;
    [HideInInspector] public bool movementLocked = false;

    float currentYaw = 0f;
    float currentPitch = 0f;
    float currentBank = 0f;
    float targetBank = 0f;

    [Header("Ocean Current")]
    [ReadOnly] public string windDirection = "";
    [ReadOnly] public float windSpeed = 0;
    public WindPanelUI currentSource;

    [Range (0, 200)] public float currentFactor = 30;

    [ReadOnly] public float driftStrength = 0f;
    [ReadOnly] public Vector3 currentDriftVelocity;

    void Start()
    {
        if (currentSource == null)
        {
            currentSource = FindAnyObjectByType<WindPanelUI>();
        }

        SyncCurrentFromSource();
    }

    void Update()
    {
        // Morteza: Modified this bit for the whale to escape the wave
        // Morteza: If this is a problem then let me know so we can find another solution
        if (movementLocked) { currentSpeed = 0f; return; }

        // Morteza: the below block of code relates to the whale being stuck in the fishing net
        // If Whale is stuck, ignore all movement input
        if (isStuck)
        {
            Debug.Log("isStuck has been activated");
            currentSpeed = 0f;
            return;
        }

        // If helper whale is pushing us upward
        if (isBeingPushed)
        {
            Debug.Log("isBeingPushed has been activated");
            transform.position += Vector3.up * 0.5f * Time.deltaTime;
            return;
        }

        // If humans are cutting the net
        if (isBeingCut)
        {
            Debug.Log("isBeingCut has been activated");
            // Small wiggle animation
            transform.rotation = Quaternion.Euler(
                Mathf.Sin(Time.time * 5f) * 5f,
                currentYaw,
                currentBank
            );
            return;
        }
        // Morteza: codes relating to fish net entanglement ends here

        // --- Get camera direction from its actual forward (accounts for shoulder offset) ---
        Camera mainCam = Camera.main;
        WhaleCamera whaleCam = mainCam != null ? mainCam.GetComponent<WhaleCamera>() : null;
        float cameraPitch = whaleCam != null ? whaleCam.currentPitch : 0f;

        // Use the camera's real forward projected onto XZ so movement matches what the player sees
        Vector3 camForwardFlat = mainCam != null
            ? Vector3.ProjectOnPlane(mainCam.transform.forward, Vector3.up).normalized
            : transform.forward;
        float cameraYaw = Mathf.Atan2(camForwardFlat.x, camForwardFlat.z) * Mathf.Rad2Deg;

        float moveZ = 0f;
        if (UnityEngine.InputSystem.Keyboard.current.wKey.isPressed) moveZ =  1f;
        if (UnityEngine.InputSystem.Keyboard.current.sKey.isPressed) moveZ = -1f;

        float moveX = 0f;
        if (UnityEngine.InputSystem.Keyboard.current.dKey.isPressed) moveX =  1f;
        if (UnityEngine.InputSystem.Keyboard.current.aKey.isPressed) moveX = -1f;

        float vertical = 0f;
        if (UnityEngine.InputSystem.Keyboard.current.spaceKey.isPressed) vertical =  1f;
        if (UnityEngine.InputSystem.Keyboard.current.leftCtrlKey.isPressed) vertical = -1f;

        // Check if the whale is sprinting via WhaleStamina
        float sprintFactor = 1f;
        WhaleStamina stamina = GetComponent<WhaleStamina>();
        if (stamina != null && stamina.isSprinting)
        {
            sprintFactor = stamina.sprintMultiplier;
        }

        // Build camera-relative movement direction (horizontal)
        Vector3 inputDir = new Vector3(moveX, 0f, moveZ).normalized;
        Quaternion camRot = Quaternion.Euler(0f, cameraYaw, 0f);
        Vector3 moveDir = camRot * inputDir;

        // Calculate drift movement for whale
        Vector3 currentDir = DirectionToVector(windDirection);
        driftStrength = windSpeed / currentFactor;
        currentDriftVelocity =
            currentDir
            * driftStrength;

        currentSpeed = inputDir.magnitude * swimSpeed * speedMultiplier * sprintFactor;

        // Pitch-driven vertical movement when moving forward/backward
        float pitchVertical = 0f;
        if (Mathf.Abs(moveZ) > 0.01f)
        {
            // Camera pitch > 0 means looking down = dive, < 0 means looking up = surface
            pitchVertical = -Mathf.Sin(cameraPitch * Mathf.Deg2Rad) * Mathf.Abs(moveZ);
        }

        // Manual vertical override (Space/Ctrl) adds on top
        float totalVertical = pitchVertical * swimSpeed * speedMultiplier * sprintFactor
                            + vertical * verticalSpeed * speedMultiplier;

        // Move the whale
        transform.position += moveDir * swimSpeed * speedMultiplier * sprintFactor * Time.deltaTime
                            + Vector3.up * totalVertical * Time.deltaTime + currentDriftVelocity * Time.deltaTime;

        // Rotate whale to face movement direction (smooth)
        if (moveDir.sqrMagnitude > 0.001f)
        {
            float targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
            currentYaw = Mathf.LerpAngle(currentYaw, targetYaw, turnSmoothing * Time.deltaTime);
        }

        // Pitch the whale body to match dive/surface angle
        float targetPitch = 0f;
        if (Mathf.Abs(moveZ) > 0.01f)
        {
            targetPitch = cameraPitch * Mathf.Sign(moveZ);
        }
        currentPitch = Mathf.LerpAngle(currentPitch, targetPitch, pitchSmoothing * Time.deltaTime);

        // Bank on strafe
        targetBank = -moveX * bankAmount;
        currentBank = Mathf.Lerp(currentBank, targetBank, bankSmoothing * Time.deltaTime);

        // Morteza added here again for the same reason as outlined at the top
        if (!rotationLocked)
        {
            transform.rotation = Quaternion.Euler(currentPitch, currentYaw, currentBank);
        }
    }

    // Data depending on source
    void SyncCurrentFromSource()
    {
        if (currentSource == null)
        {
            windDirection = "None";
            windSpeed = 0f;
            return;
        }

        windDirection = currentSource.windDirection;
        windSpeed = currentSource.windSpeed;
    }

    // Angle depending on direction
    Vector3 DirectionToVector(string dir)
    {
        switch (dir)
        {
            case "N": return CompassAngleToVector(0f);
            case "NE": return CompassAngleToVector(45f);
            case "E": return CompassAngleToVector(90f);
            case "SE": return CompassAngleToVector(135f);
            case "S": return CompassAngleToVector(180f);
            case "SW": return CompassAngleToVector(225f);
            case "W": return CompassAngleToVector(270f);
            case "NW": return CompassAngleToVector(315f);
        }
        return Vector3.zero;
    }

    // Movement depending on angle
    Vector3 CompassAngleToVector(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;

        // Normalized to ensure all movement is equal
        return new Vector3(-Mathf.Sin(radians), 0f, -Mathf.Cos(radians)).normalized;
    }
}
