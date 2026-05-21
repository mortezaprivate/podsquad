using UnityEngine;

// Moves and rotates the player whale using keyboard input, camera direction, currents, and terrain checks.
public class WhaleMovement : MonoBehaviour
{
    public bool rotationLocked = false;
    public float swimSpeed = 2f;
    public float bankAmount = 20f;
    public float bankSmoothing = 3f;
    public float turnSmoothing = 8f;
    public float pitchSmoothing = 5f;
    public float verticalSpeed = 2f;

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

    [Header("Terrain Collision")]
    [SerializeField] bool blockTerrain = true;
    [SerializeField] LayerMask terrainCollisionLayers = 1;
    [SerializeField] float terrainCollisionPadding = 0.05f;

    BoxCollider bodyCollider;
    WhaleBounds movementBounds;
    readonly Collider[] terrainHits = new Collider[16];

    void Start()
    {
        // Cache nearby components once, instead of repeatedly searching every frame.
        bodyCollider = GetComponent<BoxCollider>();
        movementBounds = GetComponent<WhaleBounds>();

        if (currentSource == null)
        {
            // WindPanelUI is where the current wind/current values come from in this scene.
            currentSource = FindAnyObjectByType<WindPanelUI>();
        }

        SyncCurrentFromSource();
    }

    void Update()
    {
        // Morteza: Modified this bit for the whale to escape the wave
        // Morteza: If this is a problem then let me know so we can find another solution
        if (movementLocked) { currentSpeed = 0f; return; }

        // Refresh ocean current values so the whale uses the latest wind panel data.
        SyncCurrentFromSource();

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
        float faceZ = 0f;
        float reverseMult = 1f;
        // moveZ controls movement. faceZ controls which way the whale should point.
        if (UnityEngine.InputSystem.Keyboard.current.wKey.isPressed) 
        {
            moveZ = 1f;
            faceZ = 1f;
        }
        if (UnityEngine.InputSystem.Keyboard.current.sKey.isPressed) 
        {
            moveZ = -1f;
            reverseMult = 0.3f; // Move backwards slowly
        }

        float moveX = 0f;
        float faceX = 0f;
        if (UnityEngine.InputSystem.Keyboard.current.dKey.isPressed) 
        {
            moveX = 1f;
            faceX = 1f;
        }
        if (UnityEngine.InputSystem.Keyboard.current.aKey.isPressed) 
        {
            moveX = -1f;
            faceX = -1f;
        }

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
        Vector3 faceInputDir = new Vector3(faceX, 0f, faceZ).normalized;
        // Rotate input by the camera yaw so W means "toward where the camera is looking".
        Quaternion camRot = Quaternion.Euler(0f, cameraYaw, 0f);
        Vector3 moveDir = camRot * inputDir;
        Vector3 faceDir = camRot * faceInputDir;

        // Calculate drift movement for whale
        Vector3 currentDir = DirectionToVector(windDirection);
        driftStrength = windSpeed / currentFactor;
        currentDriftVelocity =
            currentDir
            * driftStrength;

        // currentSpeed is used by other scripts, like stamina and wake VFX.
        currentSpeed = inputDir.magnitude * swimSpeed * speedMultiplier * sprintFactor * reverseMult;

        // Pitch-driven vertical movement when moving forward/backward
        float pitchVertical = 0f;
        if (Mathf.Abs(moveZ) > 0.01f)
        {
            // Camera pitch > 0 means looking down = dive, < 0 means looking up = surface
            pitchVertical = -Mathf.Sin(cameraPitch * Mathf.Deg2Rad) * moveZ;
        }

        // Manual vertical override (Space/Ctrl) adds on top
        float totalVertical = pitchVertical * swimSpeed * speedMultiplier * sprintFactor * reverseMult
                            + vertical * verticalSpeed * speedMultiplier;

        // Move the whale
        Vector3 movementDelta = moveDir * swimSpeed * speedMultiplier * sprintFactor * reverseMult * Time.deltaTime
                              + Vector3.up * totalVertical * Time.deltaTime
                              + currentDriftVelocity * Time.deltaTime;
        // Stop upward movement from going past the surface bounds.
        movementDelta = ClampMovementBelowSurface(movementDelta);

        // Terrain collision may reduce, slide, or cancel the requested movement.
        transform.position += ResolveTerrainBlockedMovement(movementDelta);

        // Rotate whale to face movement direction (smooth)
        if (faceDir.sqrMagnitude > 0.001f)
        {
            float targetYaw = Mathf.Atan2(faceDir.x, faceDir.z) * Mathf.Rad2Deg;
            currentYaw = Mathf.LerpAngle(currentYaw, targetYaw, turnSmoothing * Time.deltaTime);
        }

        // Pitch the whale body to match dive/surface angle
        float targetPitch = 0f;
        if (Mathf.Abs(moveZ) > 0.01f)
        {
            targetPitch = cameraPitch;
        }
        currentPitch = Mathf.LerpAngle(currentPitch, targetPitch, pitchSmoothing * Time.deltaTime);

        // Bank on strafe
        targetBank = -faceX * bankAmount;
        currentBank = Mathf.Lerp(currentBank, targetBank, bankSmoothing * Time.deltaTime);

        // Morteza added here again for the same reason as outlined at the top
        if (!rotationLocked)
        {
            transform.rotation = Quaternion.Euler(currentPitch, currentYaw, currentBank);
        }
    }

    Vector3 ClampMovementBelowSurface(Vector3 movementDelta)
    {
        if (movementBounds == null || movementDelta.y <= 0f)
            return movementDelta;

        // Only clamp upward movement; diving is handled normally.
        float maxUpwardDelta = movementBounds.yMax - transform.position.y;
        if (maxUpwardDelta <= 0f)
        {
            movementDelta.y = 0f;
            return movementDelta;
        }

        movementDelta.y = Mathf.Min(movementDelta.y, maxUpwardDelta);
        return movementDelta;
    }

    Vector3 ResolveTerrainBlockedMovement(Vector3 movementDelta)
    {
        if (!blockTerrain || bodyCollider == null || !bodyCollider.enabled)
            return movementDelta;

        // If the full movement is clear, allow it.
        if (CanMoveWithoutEnteringTerrain(movementDelta))
            return movementDelta;

        // Try sliding along the terrain surface normal, like glancing off a wall.
        if (TryGetTerrainSlide(movementDelta, out Vector3 slideDelta)
            && CanMoveWithoutEnteringTerrain(slideDelta))
        {
            return slideDelta;
        }

        // Slide failed, so keep as much movement as possible while staying above terrain.
        Vector3 clampedDelta = ClampMovementAboveTerrain(movementDelta);
        if (clampedDelta.sqrMagnitude > 0.000001f && CanMoveWithoutEnteringTerrain(clampedDelta))
            return clampedDelta;

        // If the full move is blocked, try just horizontal movement.
        Vector3 horizontalDelta = new Vector3(movementDelta.x, 0f, movementDelta.z);
        clampedDelta = ClampMovementAboveTerrain(horizontalDelta);
        if (clampedDelta.sqrMagnitude > 0.000001f && CanMoveWithoutEnteringTerrain(clampedDelta))
            return clampedDelta;

        // If the whale is stuck inside terrain, try to push it upward.
        clampedDelta = ClampMovementAboveTerrain(Vector3.zero);
        if (clampedDelta.sqrMagnitude > 0.000001f)
            return clampedDelta;

        return Vector3.zero;
    }

    Vector3 ClampMovementAboveTerrain(Vector3 movementDelta)
    {
        Vector3 targetPos = transform.position + movementDelta;

        // World-space bottom of the collider at the target position
        float halfHeightWorld = bodyCollider.size.y * 0.5f * Mathf.Abs(transform.lossyScale.y);
        float colliderBottomY = targetPos.y + bodyCollider.center.y - halfHeightWorld;

        // Raycast from well above straight down to find terrain height at target XZ
        float rayStartY = Mathf.Max(targetPos.y, transform.position.y) + 100f;
        Vector3 rayOrigin = new Vector3(targetPos.x, rayStartY, targetPos.z);
        float rayLength = rayStartY - targetPos.y + 200f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayLength,
                terrainCollisionLayers, QueryTriggerInteraction.Ignore)
            && IsBlockingCollider(hit.collider))
        {
            float minBottomY = hit.point.y + terrainCollisionPadding;
            if (colliderBottomY < minBottomY)
            {
                targetPos.y += minBottomY - colliderBottomY;
            }
        }

        return targetPos - transform.position;
    }

    bool TryGetTerrainSlide(Vector3 movementDelta, out Vector3 slideDelta)
    {
        slideDelta = Vector3.zero;

        if (!blockTerrain || bodyCollider == null || !bodyCollider.enabled)
            return false;

        float distance = movementDelta.magnitude;
        if (distance <= 0.0001f)
            return false;

        Vector3 center = bodyCollider.transform.TransformPoint(bodyCollider.center);
        Vector3 halfExtents = Vector3.Scale(bodyCollider.size * 0.5f, Abs(bodyCollider.transform.lossyScale));
        halfExtents += Vector3.one * terrainCollisionPadding;

        // BoxCast moves the whale's collider shape forward and checks what it would hit.
        bool hitTerrain = Physics.BoxCast(
            center,
            halfExtents,
            movementDelta / distance,
            out RaycastHit hit,
            bodyCollider.transform.rotation,
            distance + terrainCollisionPadding,
            terrainCollisionLayers,
            QueryTriggerInteraction.Ignore)
            && IsBlockingCollider(hit.collider);

        if (!hitTerrain)
            return false;

        // ProjectOnPlane removes the part of movement going into the terrain normal.
        slideDelta = Vector3.ProjectOnPlane(movementDelta, hit.normal);
        return slideDelta.sqrMagnitude > 0.000001f;
    }

    bool CanMoveWithoutEnteringTerrain(Vector3 movementDelta)
    {
        if (!blockTerrain || bodyCollider == null || !bodyCollider.enabled)
            return true;

        if (movementDelta.sqrMagnitude <= 0.000001f)
            return true;

        Vector3 nextCenter = bodyCollider.transform.TransformPoint(bodyCollider.center) + movementDelta;
        Vector3 halfExtents = Vector3.Scale(bodyCollider.size * 0.5f, Abs(bodyCollider.transform.lossyScale));
        halfExtents += Vector3.one * terrainCollisionPadding;

        // NonAlloc avoids creating garbage every frame while checking collisions.
        int hitCount = Physics.OverlapBoxNonAlloc(
            nextCenter,
            halfExtents,
            terrainHits,
            bodyCollider.transform.rotation,
            terrainCollisionLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = terrainHits[i];
            terrainHits[i] = null;

            if (IsBlockingCollider(hit))
                return false;
        }

        return true;
    }

    bool IsBlockingCollider(Collider col)
    {
        // Only terrain-like colliders block movement here; triggers and the whale's own collider do not.
        if (col == null || col == bodyCollider) return false;
        return col is TerrainCollider
            || col.GetComponent<OceanSeabed>() != null;
    }

    static Vector3 Abs(Vector3 value)
    {
        return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
    }

    // Copies ocean current data from the UI/source object into this movement script.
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

    // Converts compass text like "NE" into a world-space direction.
    Vector3 DirectionToVector(string dir)
    {
        switch (dir)
        {
            case "N": return CompassAngleToVector(0f);
            case "NNE": return CompassAngleToVector(22.5f);
            case "NE": return CompassAngleToVector(45f);
            case "ENE": return CompassAngleToVector(67.5f);
            case "E": return CompassAngleToVector(90f);
            case "ESE": return CompassAngleToVector(112.5f);
            case "SE": return CompassAngleToVector(135f);
            case "SSE": return CompassAngleToVector(157.5f);
            case "S": return CompassAngleToVector(180f);
            case "SSW": return CompassAngleToVector(202.5f);
            case "SW": return CompassAngleToVector(225f);
            case "WSW": return CompassAngleToVector(247.5f);
            case "W": return CompassAngleToVector(270f);
            case "WNW": return CompassAngleToVector(292.5f);
            case "NW": return CompassAngleToVector(315f);
            case "NNW": return CompassAngleToVector(337.5f);
        }
        return Vector3.zero;
    }

    // Converts a compass angle into the movement direction used by the current.
    Vector3 CompassAngleToVector(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;

        // Normalized means every direction has the same strength.
        return new Vector3(-Mathf.Sin(radians), 0f, -Mathf.Cos(radians)).normalized;
    }
}
