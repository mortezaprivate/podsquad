using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// Act 1 whale watcher encounter: spawns boats, drops swimmers, disturbs the pod, then cleans everything up.
public class WhaleWatcherEncounter : BaseEncounterController
{
    [Header("Timing")]
    public float swimmerDuration = 10f;
    public float boatLeaveDelay = 4f;

    [Header("Boat")]
    public float boatSpeed = 1.2f;
    public float boatHoverHeight = 0.3f;
    public float boatSpawnDistance = 35f;
    [Tooltip("How far ahead of the player the side watcher boat starts.")]
    public float boatSpawnForwardDistance = 72f;
    public float diagonalBoatSpawnDistance = 46f;
    [Tooltip("How far ahead of the player the diagonal watcher boat starts.")]
    public float diagonalBoatSpawnForwardDistance = 96f;
    public float boatFollowDuration = 10f;
    public float boatFollowDistance = 20f;
    [Tooltip("How far ahead of the player the side watcher boat tries to hold during observation.")]
    public float sideBoatFollowForwardDistance = 24f;
    public float diagonalBoatFollowDistance = 30f;
    public float boatFollowLerp = 0.65f;
    public float boatFadeInDuration = 1.4f;
    public float oceanSpawnMargin = 18f;
    public float terrainRaycastHeight = 80f;

    [Header("Swimmers")]
    public int swimmerCount = 3;
    public float swimmerDropInterval = 1.5f;
    public float swimmerSinkDepth = 4f;
    public float swimmerSinkSpeed = 1.2f;
    public float swimmerSpreadRadius = 3f;
    public float swimmerSpeedPenalty = 0.5f;

    [Header("Whale Response")]
    [Tooltip("Watcher boat distance from the player that triggers a short disturbance dive.")]
    public float playerDiveTriggerDistance = 52f;

    [Tooltip("Temporary extra depth applied to the player whale while watcher boats are close.")]
    public float playerDiveDepth = 2.8f;

    [Tooltip("Seconds the player whale stays deeper before returning to normal control.")]
    public float playerDiveDuration = 3.25f;

    [Tooltip("Minimum seconds between player whale disturbance dives.")]
    public float playerDiveCooldown = 6f;

    [Tooltip("How quickly the player whale moves into and out of the disturbance dive.")]
    public float playerDiveBlendSpeed = 2.2f;

    [Tooltip("Watcher boat distance from the player/calf that makes the calf dive.")]
    public float calfDiveTriggerDistance = 52f;

    [Tooltip("Temporary extra depth applied to the calf while watcher boats are close.")]
    public float calfDiveDepth = 5f;

    [Tooltip("Seconds the calf stays deeper before returning to the player.")]
    public float calfDiveDuration = 4f;

    [Header("Boat Audio")]
    public AudioClip boatNoiseClip;
    public AudioMixerGroup boatMixerGroup;
    public float boatNoiseVolume = 0.45f;
    public float boatNoiseMinDistance = 8f;
    public float boatNoiseMaxDistance = 80f;
    public bool randomiseBoatAudioPitch = true;

    [Header("Environment Effects")]
    public bool affectsBoatNoise = true;
    [Range(0f, 1f)] public float watcherBoatNoiseLevel = 0.5f;

    public bool affectsPodDisturbance = true;
    [Range(0f, 1f)] public float podDisturbanceLevel = 0.4f;

    [Tooltip("Distance from watcher boats where pod disturbance is active.")]
    public float podDisturbanceRange = 80f;

    bool podDisturbanceActive;

    // Runtime state used to track the current encounter step and spawned objects.
    readonly List<BoatAgent> boats = new();
    readonly List<GameObject> swimmers = new();
    float timer;
    WatcherPhase phase;
    bool speedPenaltyApplied;
    int swimmersDropped;
    float dropTimer;
    bool calfDiveTriggered;
    float playerDiveTimer;
    float playerDiveCooldownTimer;
    float currentPlayerDiveOffset;
    float targetPlayerDiveOffset;
    BabyWhaleFollower calfWhale;
    Vector3 boatFollowForward = Vector3.forward;
    Vector3 boatFollowRight = Vector3.right;

    // Shared materials are created once, then reused by all the simple primitive shapes.
    Material hullMat;
    Material cabinMat;
    Material railMat;
    Material swimmerMat;
    Material windowMat;
    Material accentMat;
    Material wakeMat;
    Material passengerMat;
    Material finMat;

    enum WatcherPhase
    {
        BoatsFadingIn,
        BoatsFollowing,
        DroppingSwimmers,
        SwimmersInWater,
        SwimmersReturning,
        BoatLeaving,
        Done
    }

    public override void OnEncounterStart()
    {
        Debug.Log("[WhaleWatcher] Encounter started!");
        SetPhase(EncounterPhase.Active);

        // Set up all runtime pieces at the start so the update loop can just run the encounter flow.
        CreateSharedMaterials();
        ResolveCalfWhale();
        calfDiveTriggered = false;
        ResetPlayerDiveResponse();
        SpawnBoats();
        phase = WatcherPhase.BoatsFadingIn;
        timer = Mathf.Max(0f, boatFadeInDuration);

        Debug.Log($"[WhaleWatcher] Two boats spawned. Fading in for {boatFadeInDuration}s before following for {boatFollowDuration}s.");
    }

    public override void OnEncounterUpdate()
    {
        // These effects run every frame while the encounter is alive.
        UpdateWatcherBoatNoise();
        UpdatePodDisturbance();
        UpdateVesselDiveResponse();
        UpdatePlayerDiveOffset();

        timer -= Time.deltaTime;

        // The phase switch is the encounter timeline from boats arriving to boats leaving.
        switch (phase)
        {
            case WatcherPhase.BoatsFadingIn:
                FadeBoatsIn();
                if (timer <= 0f)
                {
                    phase = WatcherPhase.BoatsFollowing;
                    timer = boatFollowDuration;
                    Debug.Log("[WhaleWatcher] Boats visible. Beginning observation follow.");
                }
                break;

            case WatcherPhase.BoatsFollowing:
                FollowBoats();
                if (timer <= 0f)
                {
                    phase = WatcherPhase.DroppingSwimmers;
                    swimmersDropped = 0;
                    dropTimer = 0f;
                    ApplySwimmerEffect();
                    SetPhase(EncounterPhase.Climax);
                    Debug.Log("[WhaleWatcher] Boats finished following. Speed reduced and swimmers preparing to drop.");
                }
                break;

            case WatcherPhase.DroppingSwimmers:
                FollowBoats();
                dropTimer -= Time.deltaTime;

                // Drop swimmers one at a time instead of all at once, so the moment reads better.
                if (dropTimer <= 0f && swimmersDropped < swimmerCount)
                {
                    DropSwimmer(swimmersDropped);
                    swimmersDropped++;
                    dropTimer = swimmerDropInterval;
                    Debug.Log($"[WhaleWatcher] Swimmer {swimmersDropped}/{swimmerCount} dropped!");

                    if (swimmersDropped >= swimmerCount)
                    {
                        phase = WatcherPhase.SwimmersInWater;
                        timer = swimmerDuration;
                        Debug.Log("[WhaleWatcher] All swimmers in water. Speed reduced.");
                    }
                }
                // Sink any swimmers already dropped.
                UpdateSwimmersSink();
                break;

            case WatcherPhase.SwimmersInWater:
                FollowBoats();
                UpdateSwimmersSink();
                AnimateSwimmers();
                if (timer <= 0f)
                {
                    phase = WatcherPhase.SwimmersReturning;
                    timer = 3f;
                    SetPhase(EncounterPhase.Resolving);
                    Debug.Log("[WhaleWatcher] Swimmers returning to boat.");
                }
                break;

            case WatcherPhase.SwimmersReturning:
                FollowBoats();
                RaiseSwimmers();
                if (timer <= 0f)
                {
                    RemoveSwimmerEffect();
                    DestroySwimmers();
                    phase = WatcherPhase.BoatLeaving;
                    timer = boatLeaveDelay;
                    Debug.Log("[WhaleWatcher] Swimmers returned. Boat leaving.");
                }
                break;

            case WatcherPhase.BoatLeaving:
                MoveBoatsAway();
                if (timer <= 0f)
                {
                    phase = WatcherPhase.Done;
                    SetPhase(EncounterPhase.Complete);
                    Debug.Log("[WhaleWatcher] Boat gone. Encounter complete.");
                }
                break;
        }
    }

    public override void OnEncounterEnd()
    {
        Debug.Log("[WhaleWatcher] Encounter ended. Cleaning up.");

        // Remove gameplay effects first so the player is never left slowed or disturbed.
        RemoveSwimmerEffect();

        if (podDisturbanceActive && PodManager.Instance != null)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);
            podDisturbanceActive = false;
        }

        if (calfWhale != null)
            calfWhale.ClearDisturbanceDive();

        // Restore the player's vertical offset if a disturbance dive was mid-blend.
        ClearPlayerDiveResponse(true);

        // Destroy temporary encounter objects and materials.
        DestroySwimmers();
        DestroyBoats();
        CleanupMaterials();
    }

    // ================================================================
    // MATERIALS (shared across all primitives)
    // ================================================================

    void CreateSharedMaterials()
    {
        // All the boats/swimmers are made from primitives, so we create their materials in code.
        var shader = Shader.Find("Universal Render Pipeline/Lit");

        hullMat = new Material(shader) { color = new Color(0.92f, 0.94f, 0.96f) };
        cabinMat = new Material(shader) { color = new Color(0.18f, 0.42f, 0.68f) };
        railMat = new Material(shader) { color = new Color(0.6f, 0.6f, 0.6f) };
        swimmerMat = new Material(shader) { color = new Color(0.1f, 0.1f, 0.1f) }; // Dark wetsuit colour.
        windowMat = new Material(shader) { color = new Color(0.08f, 0.18f, 0.28f, 0.85f) };
        accentMat = new Material(shader) { color = new Color(0.92f, 0.18f, 0.12f) };
        wakeMat = new Material(shader) { color = new Color(0.85f, 0.95f, 1f, 0.55f) };
        passengerMat = new Material(shader) { color = new Color(0.98f, 0.84f, 0.55f) };
        finMat = new Material(shader) { color = new Color(0.2f, 0.8f, 0.9f) };

        ConfigureTransparentMaterial(hullMat);
        ConfigureTransparentMaterial(cabinMat);
        ConfigureTransparentMaterial(railMat);
        ConfigureTransparentMaterial(windowMat);
        ConfigureTransparentMaterial(accentMat);
        ConfigureTransparentMaterial(wakeMat);
        ConfigureTransparentMaterial(passengerMat);
    }

    void CleanupMaterials()
    {
        // These materials were created at runtime, so this controller owns destroying them.
        if (hullMat != null) Destroy(hullMat);
        if (cabinMat != null) Destroy(cabinMat);
        if (railMat != null) Destroy(railMat);
        if (swimmerMat != null) Destroy(swimmerMat);
        if (windowMat != null) Destroy(windowMat);
        if (accentMat != null) Destroy(accentMat);
        if (wakeMat != null) Destroy(wakeMat);
        if (passengerMat != null) Destroy(passengerMat);
        if (finMat != null) Destroy(finMat);
    }

    // ================================================================
    // BOAT - proper whale watching vessel scale
    // ================================================================

    void SpawnBoats()
    {
        // Spawn positions are based on the player whale's current flat forward/right directions.
        Vector3 playerPos = playerWhale != null ? playerWhale.transform.position : transform.position;
        Vector3 forward = playerWhale != null ? playerWhale.transform.forward : transform.forward;
        Vector3 right = playerWhale != null ? playerWhale.transform.right : transform.right;
        FlattenBasis(ref forward, ref right);
        boatFollowForward = forward;
        boatFollowRight = right;

        CreateBoatAgent(
            "WatcherBoat_Side",
            playerPos,
            (-right * boatSpawnDistance) + (forward * boatSpawnForwardDistance),
            sideOffset: -boatFollowDistance,
            forwardOffset: sideBoatFollowForwardDistance);

        CreateBoatAgent(
            "WatcherBoat_DiagonalAhead",
            playerPos,
            (right * diagonalBoatSpawnDistance * 0.55f) + (forward * diagonalBoatSpawnForwardDistance),
            sideOffset: boatFollowDistance * 0.85f,
            forwardOffset: diagonalBoatFollowDistance);
    }

    void CreateBoatAgent(string name, Vector3 playerPos, Vector3 spawnOffset, float sideOffset, float forwardOffset)
    {
        // ResolveOceanSurfacePosition keeps the boat in the current ocean region and off terrain.
        Vector3 spawnPos = ResolveOceanSurfacePosition(playerPos, spawnOffset);

        // Face the boat toward the player when it appears.
        Vector3 direction = playerPos - spawnPos;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            direction = -spawnOffset;
        direction.y = 0f;
        direction.Normalize();

        GameObject boat = BuildBoat();
        boat.name = name;
        boat.transform.position = spawnPos;
        boat.transform.rotation = Quaternion.LookRotation(direction);
        SetBoatAlpha(boat, 0f);

        AddBoatAudio(boat);

        // Store all the follow/leave settings together so the phase methods can move the boat later.
        boats.Add(new BoatAgent
        {
            root = boat,
            sideOffset = sideOffset,
            forwardOffset = forwardOffset,
            moveDirection = direction,
            leaveDirection = -direction,
            fadeTimer = 0f
        });
    }

    GameObject BuildBoat()
    {
        var root = new GameObject("WatcherBoat");

        // Main hull - wide catamaran-style whale watching vessel.
        AddPrimitive(root, PrimitiveType.Cube, Vector3.zero,
            new Vector3(6f, 1.8f, 14f), hullMat);

        // Hull bottom taper gives the front a more boat-like slope.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, -0.4f, 5.5f),
            new Vector3(4.5f, 1f, 4f), hullMat, new Vector3(15f, 0f, 0f));

        // Deck sits slightly wider than the hull.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 1.1f, 0f),
            new Vector3(7f, 0.2f, 15f), hullMat);

        // Cabin / wheelhouse.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 2.4f, -2f),
            new Vector3(5f, 2.2f, 5f), cabinMat);

        // Dark windows wrap the wheelhouse so it reads as a working tour boat.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 2.7f, 0.55f),
            new Vector3(4.2f, 0.75f, 0.08f), windowMat);
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(-2.55f, 2.7f, -2f),
            new Vector3(0.08f, 0.75f, 3.2f), windowMat);
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(2.55f, 2.7f, -2f),
            new Vector3(0.08f, 0.75f, 3.2f), windowMat);

        // Red stripe and small bow marker help distinguish the vessel at distance.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 0.45f, 2f),
            new Vector3(6.2f, 0.18f, 9.5f), accentMat);
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 1.25f, 7.9f),
            new Vector3(1.2f, 0.25f, 0.35f), accentMat);

        // Upper observation deck.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 3.7f, -2f),
            new Vector3(5.5f, 0.2f, 5.5f), hullMat);

        // Roof / sun shade.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 4.8f, -1.5f),
            new Vector3(6f, 0.15f, 6f), cabinMat);

        // Roof supports: four simple poles holding the shade up.
        float px = 2.5f, pz1 = -4f, pz2 = 1.5f;
        AddPrimitive(root, PrimitiveType.Cylinder, new Vector3(-px, 4.2f, pz1),
            new Vector3(0.15f, 0.6f, 0.15f), railMat);
        AddPrimitive(root, PrimitiveType.Cylinder, new Vector3(px, 4.2f, pz1),
            new Vector3(0.15f, 0.6f, 0.15f), railMat);
        AddPrimitive(root, PrimitiveType.Cylinder, new Vector3(-px, 4.2f, pz2),
            new Vector3(0.15f, 0.6f, 0.15f), railMat);
        AddPrimitive(root, PrimitiveType.Cylinder, new Vector3(px, 4.2f, pz2),
            new Vector3(0.15f, 0.6f, 0.15f), railMat);

        // Railing - front.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 1.8f, 7f),
            new Vector3(6.5f, 0.6f, 0.1f), railMat);
        // Railing - left.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(-3.3f, 1.8f, 0f),
            new Vector3(0.1f, 0.6f, 14.5f), railMat);
        // Railing - right.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(3.3f, 1.8f, 0f),
            new Vector3(0.1f, 0.6f, 14.5f), railMat);

        // Antenna / mast.
        AddPrimitive(root, PrimitiveType.Cylinder, new Vector3(0f, 6f, -2f),
            new Vector3(0.1f, 1.2f, 0.1f), railMat);

        // A few simplified passengers on the observation deck.
        for (int i = 0; i < 5; i++)
        {
            float x = -2f + i;
            AddPrimitive(root, PrimitiveType.Sphere, new Vector3(x, 2.25f, 3.2f),
                new Vector3(0.35f, 0.35f, 0.35f), passengerMat);
            AddPrimitive(root, PrimitiveType.Capsule, new Vector3(x, 1.65f, 3.2f),
                new Vector3(0.22f, 0.45f, 0.22f), passengerMat);
        }

        // Soft wake panels behind the hull. They bob with the boat as children.
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(-1.7f, -0.35f, -8.8f),
            new Vector3(1.4f, 0.04f, 5f), wakeMat, new Vector3(0f, 10f, 0f));
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(1.7f, -0.35f, -8.8f),
            new Vector3(1.4f, 0.04f, 5f), wakeMat, new Vector3(0f, -10f, 0f));

        return root;
    }

    GameObject AddPrimitive(GameObject parent, PrimitiveType type, Vector3 localPos,
        Vector3 localScale, Material mat, Vector3 eulerAngles = default)
    {
        // Small helper so building a boat does not repeat the same primitive setup over and over.
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent.transform);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.transform.localEulerAngles = eulerAngles;
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    void FollowBoats()
    {
        if (boats.Count == 0) return;

        Vector3 playerPos = playerWhale != null ? playerWhale.transform.position : transform.position;

        foreach (var agent in boats)
        {
            if (agent.root == null) continue;

            // Each boat tries to hold a different offset from the player.
            Vector3 targetOffset = boatFollowRight * agent.sideOffset + boatFollowForward * agent.forwardOffset;
            Vector3 target = ResolveOceanSurfacePosition(playerPos, targetOffset);

            // MoveTowards gives a speed limit, then Lerp softens the motion.
            Vector3 oldPos = agent.root.transform.position;
            Vector3 newPos = Vector3.MoveTowards(oldPos, target, boatSpeed * Time.deltaTime);
            newPos = Vector3.Lerp(oldPos, newPos, Mathf.Clamp01(boatFollowLerp));
            newPos.y = boatHoverHeight;
            agent.root.transform.position = newPos;

            Vector3 movement = newPos - oldPos;
            movement.y = 0f;
            if (movement.sqrMagnitude > 0.0001f)
                agent.moveDirection = movement.normalized;

            // Keep the boat bobbing, facing its movement direction, and fading in if needed.
            ApplyBoatSurfaceMotion(agent.root);
            SetBoatHeading(agent.root, agent.moveDirection);
            UpdateBoatFade(agent);
        }
    }

    void FadeBoatsIn()
    {
        foreach (var agent in boats)
        {
            if (agent == null || agent.root == null) continue;

            ApplyBoatSurfaceMotion(agent.root);
            SetBoatHeading(agent.root, agent.moveDirection);
            UpdateBoatFade(agent);
        }
    }

    void MoveBoatsAway()
    {
        foreach (var agent in boats)
        {
            if (agent.root == null) continue;

            // Leaving is simpler than following: just drive away in the stored leave direction.
            agent.root.transform.position += agent.leaveDirection * boatSpeed * 4f * Time.deltaTime;
            ApplyBoatSurfaceMotion(agent.root);
            SetBoatHeading(agent.root, agent.leaveDirection);
            UpdateBoatFade(agent);
        }
    }

    void ResolveCalfWhale()
    {
        calfWhale = null;

        // Prefer the calf assigned to the player's WhaleCall component.
        if (playerWhale != null)
        {
            var whaleCall = playerWhale.GetComponent<WhaleCall>();
            if (whaleCall != null && whaleCall.babyWhale != null)
            {
                calfWhale = whaleCall.babyWhale;
                return;
            }
        }

        // Fallback for scenes where the calf is present but not wired into WhaleCall.
        calfWhale = FindAnyObjectByType<BabyWhaleFollower>();
    }

    void UpdateVesselDiveResponse()
    {
        if (phase == WatcherPhase.BoatLeaving || phase == WatcherPhase.Done)
            return;

        // Both the player and calf can react to nearby watcher boats.
        UpdatePlayerDiveResponse();
        UpdateCalfDiveResponse();
    }

    void UpdatePlayerDiveResponse()
    {
        if (playerWhale == null)
            return;

        if (playerDiveCooldownTimer > 0f)
            playerDiveCooldownTimer -= Time.deltaTime;

        if (playerDiveCooldownTimer > 0f)
            return;

        float triggerDistanceSqr = playerDiveTriggerDistance * playerDiveTriggerDistance;
        Vector3 playerPos = playerWhale.transform.position;

        foreach (var agent in boats)
        {
            if (agent == null || agent.root == null)
                continue;

            // Squared distance avoids the square root cost of Vector3.Distance.
            if (HorizontalSqrDistance(agent.root.transform.position, playerPos) <= triggerDistanceSqr)
            {
                TriggerPlayerDiveResponse();
                return;
            }
        }
    }

    void TriggerPlayerDiveResponse()
    {
        // Negative offset means "move downward" in world space.
        targetPlayerDiveOffset = -Mathf.Abs(playerDiveDepth);
        playerDiveTimer = Mathf.Max(0f, playerDiveDuration);
        playerDiveCooldownTimer = Mathf.Max(playerDiveCooldown, playerDiveDuration);
        Debug.Log("[WhaleWatcher] Player whale is diving deeper in response to nearby watcher boats.");
    }

    void UpdatePlayerDiveOffset()
    {
        if (playerWhale == null)
            return;

        if (playerDiveTimer > 0f)
        {
            playerDiveTimer -= Time.deltaTime;
        }
        else
        {
            targetPlayerDiveOffset = 0f;
        }

        // Smoothly blend toward the target offset so the dive is not an instant snap.
        float previousOffset = currentPlayerDiveOffset;
        currentPlayerDiveOffset = Mathf.Lerp(
            currentPlayerDiveOffset,
            targetPlayerDiveOffset,
            playerDiveBlendSpeed * Time.deltaTime
        );

        float delta = currentPlayerDiveOffset - previousOffset;
        if (Mathf.Abs(delta) > 0.0001f)
            playerWhale.transform.position += Vector3.up * delta;
    }

    void ResetPlayerDiveResponse()
    {
        playerDiveTimer = 0f;
        playerDiveCooldownTimer = 0f;
        currentPlayerDiveOffset = 0f;
        targetPlayerDiveOffset = 0f;
    }

    void ClearPlayerDiveResponse(bool restorePosition)
    {
        // If the encounter ends mid-dive, move the whale back by the amount we applied.
        if (restorePosition && playerWhale != null && Mathf.Abs(currentPlayerDiveOffset) > 0.0001f)
            playerWhale.transform.position += Vector3.up * -currentPlayerDiveOffset;

        ResetPlayerDiveResponse();
    }

    void UpdateCalfDiveResponse()
    {
        if (calfDiveTriggered || calfWhale == null || playerWhale == null)
            return;

        float triggerDistanceSqr = calfDiveTriggerDistance * calfDiveTriggerDistance;
        Vector3 playerPos = playerWhale.transform.position;
        Vector3 calfPos = calfWhale.transform.position;

        foreach (var agent in boats)
        {
            if (agent == null || agent.root == null)
                continue;

            Vector3 boatPos = agent.root.transform.position;
            float playerDistanceSqr = HorizontalSqrDistance(boatPos, playerPos);
            float calfDistanceSqr = HorizontalSqrDistance(boatPos, calfPos);

            // The calf reacts if the boat is close to either the calf or the player.
            if (playerDistanceSqr <= triggerDistanceSqr || calfDistanceSqr <= triggerDistanceSqr)
            {
                calfWhale.TriggerDisturbanceDive(calfDiveDepth, calfDiveDuration);
                calfDiveTriggered = true;
                Debug.Log("[WhaleWatcher] Calf is diving deeper in response to nearby watcher boats.");
                return;
            }
        }
    }

    float HorizontalSqrDistance(Vector3 a, Vector3 b)
    {
        // Ignore height so "close enough" is based on map distance, not depth.
        a.y = 0f;
        b.y = 0f;
        return (a - b).sqrMagnitude;
    }

    void UpdateBoatFade(BoatAgent agent)
    {
        if (agent == null || agent.root == null) return;

        if (boatFadeInDuration <= 0f)
        {
            SetBoatAlpha(agent.root, 1f);
            return;
        }

        agent.fadeTimer = Mathf.Min(boatFadeInDuration, agent.fadeTimer + Time.deltaTime);
        SetBoatAlpha(agent.root, agent.fadeTimer / boatFadeInDuration);
    }

    void ApplyBoatSurfaceMotion(GameObject boatRoot)
    {
        if (boatRoot == null) return;

        // Add a tiny bob so the boat feels like it is sitting on water.
        Vector3 pos = boatRoot.transform.position;
        pos.y = boatHoverHeight + Mathf.Sin(Time.time * 1.2f) * 0.15f;
        boatRoot.transform.position = pos;

        Vector3 euler = boatRoot.transform.eulerAngles;
        euler.z = Mathf.Sin(Time.time * 0.8f) * 2f; // Subtle roll.
        euler.x = Mathf.Sin(Time.time * 1.0f) * 1f; // Subtle pitch.
        boatRoot.transform.eulerAngles = euler;
    }

    void SetBoatHeading(GameObject boatRoot, Vector3 direction)
    {
        if (boatRoot == null || direction.sqrMagnitude < 0.0001f) return;

        // Convert a movement direction into a yaw angle.
        Vector3 euler = boatRoot.transform.eulerAngles;
        euler.y = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        boatRoot.transform.eulerAngles = euler;
    }

    Vector3 ResolveOceanSurfacePosition(Vector3 playerPos, Vector3 desiredOffset)
    {
        // Try the desired spawn spot first, then nearby backup spots if terrain is in the way.
        Vector3[] offsets =
        {
            desiredOffset,
            desiredOffset + Vector3.right * 12f,
            desiredOffset - Vector3.right * 12f,
            desiredOffset + Vector3.forward * 12f,
            desiredOffset - Vector3.forward * 12f,
            desiredOffset.normalized * Mathf.Max(boatSpawnDistance * 0.5f, desiredOffset.magnitude * 0.7f)
        };

        foreach (Vector3 offset in offsets)
        {
            Vector3 candidate = ClampToOceanRegion(playerPos + offset);
            candidate.y = boatHoverHeight;
            if (IsOceanSurfacePosition(candidate))
                return candidate;
        }

        Vector3 fallback = ClampToOceanRegion(playerPos);
        fallback.y = boatHoverHeight;
        return fallback;
    }

    Vector3 ClampToOceanRegion(Vector3 position)
    {
        var rm = RegionManager.Instance;
        if (rm != null)
        {
            // Keep boats inside the current migration region with a small edge margin.
            float xLimit = Mathf.Max(0f, rm.regionHalfWidth - oceanSpawnMargin);
            position.x = Mathf.Clamp(position.x, -xLimit, xLimit);

            int regionIndex = Mathf.Max(0, rm.CurrentIndex);
            float zMin = regionIndex * rm.regionLength + oceanSpawnMargin;
            float zMax = (regionIndex + 1) * rm.regionLength - oceanSpawnMargin;
            if (zMax > zMin)
                position.z = Mathf.Clamp(position.z, zMin, zMax);
        }

        return position;
    }

    void FlattenBasis(ref Vector3 forward, ref Vector3 right)
    {
        // Remove vertical tilt so boat placement happens on the ocean plane.
        forward.y = 0f;
        right.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
        forward.Normalize();
        right.Normalize();
    }

    void ConfigureTransparentMaterial(Material mat)
    {
        if (mat == null) return;

        // URP transparent settings, used so boat fade-in actually changes alpha.
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
    }

    void SetBoatAlpha(GameObject boatRoot, float alpha)
    {
        if (boatRoot == null) return;

        alpha = Mathf.Clamp01(alpha);
        var renderers = boatRoot.GetComponentsInChildren<Renderer>();
        var propertyBlock = new MaterialPropertyBlock();

        foreach (var renderer in renderers)
        {
            if (renderer == null || renderer.sharedMaterial == null) continue;

            // Property blocks let us fade this renderer without editing the shared material asset.
            Color color = renderer.sharedMaterial.color;
            color.a *= alpha;
            renderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_BaseColor", color);
            propertyBlock.SetColor("_Color", color);
            renderer.SetPropertyBlock(propertyBlock);
        }
    }

    bool IsOceanSurfacePosition(Vector3 position)
    {
        // Raycast down: if we hit land/terrain near the boat height, this is not a good ocean spot.
        Vector3 origin = new Vector3(position.x, boatHoverHeight + terrainRaycastHeight, position.z);
        float distance = terrainRaycastHeight * 2f;

        if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            return true;

        bool terrainHit = hit.collider is TerrainCollider || hit.collider.GetComponent<Terrain>() != null;
        if (!terrainHit)
            return true;

        return hit.point.y < boatHoverHeight - 0.5f;
    }

    // ================================================================
    // SWIMMERS - multiple, with limbs, staggered entry
    // ================================================================

    void DropSwimmer(int index)
    {
        var root = new GameObject($"Swimmer_{index}");

        // Body / torso.
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(root.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.4f, 0.6f, 0.3f);
        Destroy(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().sharedMaterial = swimmerMat;

        // Head.
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.transform.SetParent(root.transform);
        head.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        head.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
        Destroy(head.GetComponent<Collider>());
        head.GetComponent<Renderer>().sharedMaterial = swimmerMat;

        // Fins / feet.
        var leftFin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leftFin.transform.SetParent(root.transform);
        leftFin.transform.localPosition = new Vector3(-0.15f, -0.7f, 0.1f);
        leftFin.transform.localScale = new Vector3(0.12f, 0.05f, 0.4f);
        Destroy(leftFin.GetComponent<Collider>());
        leftFin.GetComponent<Renderer>().sharedMaterial = finMat;

        var rightFin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rightFin.transform.SetParent(root.transform);
        rightFin.transform.localPosition = new Vector3(0.15f, -0.7f, 0.1f);
        rightFin.transform.localScale = new Vector3(0.12f, 0.05f, 0.4f);
        Destroy(rightFin.GetComponent<Collider>());
        rightFin.GetComponent<Renderer>().sharedMaterial = finMat;

        // Arms outstretched like the swimmer is floating/diving.
        var leftArm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        leftArm.transform.SetParent(root.transform);
        leftArm.transform.localPosition = new Vector3(-0.35f, 0.15f, 0f);
        leftArm.transform.localScale = new Vector3(0.12f, 0.3f, 0.12f);
        leftArm.transform.localEulerAngles = new Vector3(0f, 0f, 30f);
        Destroy(leftArm.GetComponent<Collider>());
        leftArm.GetComponent<Renderer>().sharedMaterial = swimmerMat;

        var rightArm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        rightArm.transform.SetParent(root.transform);
        rightArm.transform.localPosition = new Vector3(0.35f, 0.15f, 0f);
        rightArm.transform.localScale = new Vector3(0.12f, 0.3f, 0.12f);
        rightArm.transform.localEulerAngles = new Vector3(0f, 0f, -30f);
        Destroy(rightArm.GetComponent<Collider>());
        rightArm.GetComponent<Renderer>().sharedMaterial = swimmerMat;

        // Snorkel.
        var snorkel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        snorkel.transform.SetParent(root.transform);
        snorkel.transform.localPosition = new Vector3(0.12f, 0.75f, 0.1f);
        snorkel.transform.localScale = new Vector3(0.04f, 0.15f, 0.04f);
        Destroy(snorkel.GetComponent<Collider>());
        snorkel.GetComponent<Renderer>().sharedMaterial = finMat;

        // Position each swimmer in a small ring around the boat.
        float angle = (360f / swimmerCount) * index * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * swimmerSpreadRadius;

        BoatAgent dropBoat = boats.Count > 0 ? boats[index % boats.Count] : null;
        if (dropBoat != null && dropBoat.root != null)
            root.transform.position = dropBoat.root.transform.position + Vector3.down * 0.5f + offset;

        // Swimmers face slightly downward for a diving posture.
        root.transform.rotation = Quaternion.Euler(25f, Random.Range(0f, 360f), 0f);

        swimmers.Add(root);
    }

    void UpdateSwimmersSink()
    {
        foreach (var s in swimmers)
        {
            if (s == null) continue;
            // Move swimmers down to their underwater depth over time.
            Vector3 pos = s.transform.position;
            float targetY = -swimmerSinkDepth + Random.Range(-0.5f, 0.5f) * 0.01f;
            pos.y = Mathf.MoveTowards(pos.y, targetY, swimmerSinkSpeed * Time.deltaTime);
            s.transform.position = pos;
        }
    }

    void AnimateSwimmers()
    {
        // Gentle swimming motion: tiny bob and slight rotation.
        for (int i = 0; i < swimmers.Count; i++)
        {
            var s = swimmers[i];
            if (s == null) continue;

            Vector3 pos = s.transform.position;
            pos.y += Mathf.Sin(Time.time * 2f + i * 1.5f) * 0.003f;
            s.transform.position = pos;

            // Kick animation using subtle rotation.
            Vector3 euler = s.transform.eulerAngles;
            euler.x = 25f + Mathf.Sin(Time.time * 3f + i) * 8f;
            s.transform.eulerAngles = euler;
        }
    }

    void RaiseSwimmers()
    {
        if (boats.Count == 0) return;
        foreach (var s in swimmers)
        {
            if (s == null) continue;
            // Swim each person back toward the closest boat.
            Vector3 target = GetNearestBoatPosition(s.transform.position) + Vector3.down * 0.5f;
            s.transform.position = Vector3.MoveTowards(
                s.transform.position, target, swimmerSinkSpeed * 2.5f * Time.deltaTime);
        }
    }

    void DestroySwimmers()
    {
        // Clean up all temporary swimmer GameObjects.
        foreach (var s in swimmers)
            if (s != null) Destroy(s);
        swimmers.Clear();
    }

    void DestroyBoats()
    {
        // Clean up all temporary boat GameObjects.
        foreach (var agent in boats)
            if (agent != null && agent.root != null)
                Destroy(agent.root);
        boats.Clear();
    }

    Vector3 GetNearestBoatPosition(Vector3 position)
    {
        Vector3 nearest = position;
        float bestSqr = float.PositiveInfinity;

        // Search through the active watcher boats and keep the closest one.
        foreach (var agent in boats)
        {
            if (agent.root == null) continue;

            float sqr = (agent.root.transform.position - position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                nearest = agent.root.transform.position;
            }
        }

        return nearest;
    }

    // ================================================================
    // EFFECTS
    // ================================================================

    void ApplySwimmerEffect()
    {
        if (speedPenaltyApplied || playerWhale == null) return;

        // Swimmers make the player slower to represent the disruption/resting penalty.
        var movement = playerWhale.GetComponent<WhaleMovement>();
        if (movement != null)
            movement.speedMultiplier *= (1f - swimmerSpeedPenalty);

        speedPenaltyApplied = true;
    }

    void RemoveSwimmerEffect()
    {
        if (!speedPenaltyApplied || playerWhale == null) return;

        // Divide by the same factor we multiplied by so the original speed comes back.
        var movement = playerWhale.GetComponent<WhaleMovement>();
        if (movement != null)
            movement.speedMultiplier /= (1f - swimmerSpeedPenalty);

        speedPenaltyApplied = false;
    }

    class BoatAgent
    {
        // Small runtime data holder for each watcher boat.
        public GameObject root;
        public float sideOffset;
        public float forwardOffset;
        public Vector3 moveDirection;
        public Vector3 leaveDirection;
        public float fadeTimer;
    }

    void AddBoatAudio(GameObject boat)
    {
        if (boat == null || boatNoiseClip == null) return;

        // Add a looping 3D motor sound directly to the spawned boat.
        AudioSource source = boat.AddComponent<AudioSource>();
        source.clip = boatNoiseClip;
        source.loop = true;
        source.playOnAwake = false;

        source.outputAudioMixerGroup = boatMixerGroup;

        // 3D audio settings make the boat louder when it is close to the player.
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = boatNoiseMinDistance;
        source.maxDistance = boatNoiseMaxDistance;

        source.volume = boatNoiseVolume;

        if (randomiseBoatAudioPitch)
            source.pitch = Random.Range(0.92f, 1.08f);

        // Low-pass filter helps the motor feel muffled under/near water.
        AudioLowPassFilter lowPass = boat.AddComponent<AudioLowPassFilter>();
        lowPass.cutoffFrequency = 900f;
        lowPass.lowpassResonanceQ = 1f;

        source.Play();
    }

    void UpdateWatcherBoatNoise()
    {
        if (!affectsBoatNoise)
            return;

        if (GameManager.Instance == null || playerWhale == null)
            return;

        if (boats.Count == 0)
            return;

        float closestDistance = float.PositiveInfinity;

        // Find the closest active watcher boat to decide if it should affect ambient boat noise.
        foreach (var agent in boats)
        {
            if (agent == null || agent.root == null)
                continue;

            float distance = Vector3.Distance(
                agent.root.transform.position,
                playerWhale.transform.position
            );

            closestDistance = Mathf.Min(closestDistance, distance);
        }

        if (closestDistance == float.PositiveInfinity)
            return;

        // Only contribute while the whale is within hearing range.
        if (closestDistance <= boatNoiseMaxDistance)
        {
            GameManager.Instance.AddBoatNoiseContribution(watcherBoatNoiseLevel);
        }
    }

    void UpdatePodDisturbance()
    {
        if (!affectsPodDisturbance)
            return;

        if (PodManager.Instance == null || playerWhale == null)
            return;

        bool playerInWatcherRange = IsPlayerNearAnyWatcherBoat();

        // Register one disturbance source while the player is close, then remove it when they leave.
        if (playerInWatcherRange && !podDisturbanceActive)
        {
            PodManager.Instance.AddDisturbanceSource(this, podDisturbanceLevel);
            podDisturbanceActive = true;
        }
        else if (!playerInWatcherRange && podDisturbanceActive)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);
            podDisturbanceActive = false;
        }
    }

    bool IsPlayerNearAnyWatcherBoat()
    {
        if (playerWhale == null)
            return false;

        Vector3 playerPos = playerWhale.transform.position;

        foreach (var agent in boats)
        {
            if (agent == null || agent.root == null)
                continue;

            // Real distance is fine here because this is just a simple range check for pod stress.
            float distance = Vector3.Distance(
                agent.root.transform.position,
                playerPos
            );

            if (distance <= podDisturbanceRange)
                return true;
        }

        return false;
    }
}
