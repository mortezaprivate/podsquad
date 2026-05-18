using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Act 1.2 — Whale Watchers (Hervey Bay)
///
/// Flow:
///   1. Boat spawns on the ocean surface, drifts slowly toward the player
///   2. Boat circles the player for a short observation pass
///   3. After circling, 3 swimmers drop into the water at staggered intervals
///   4. Swimmer presence applies speed reduction (disrupts resting)
///   5. Swimmers return to boat, boat motors away
///   6. Fact card: calf pods dive more within 300m, swimmers cut resting 50%
///
/// This is a story beat — first introduction to human interaction.
/// Not dangerous, but unsettling.
/// </summary>
public class WhaleWatcherEncounter : BaseEncounterController
{
    [Header("Timing")]
    public float swimmerDropDelay = 5f;
    public float swimmerDuration = 10f;
    public float boatLeaveDelay = 4f;

    [Header("Boat")]
    public float boatSpeed = 1.2f;
    public float boatHoverHeight = 0.3f;
    public float boatSpawnDistance = 35f;
    public float boatCircleDuration = 6f;
    public float boatCircleRadius = 18f;
    public float boatCircleAngularSpeed = 35f;

    [Header("Swimmers")]
    public int swimmerCount = 3;
    public float swimmerDropInterval = 1.5f;
    public float swimmerSinkDepth = 4f;
    public float swimmerSinkSpeed = 1.2f;
    public float swimmerSpreadRadius = 3f;
    public float swimmerSpeedPenalty = 0.25f;

    // Runtime state
    GameObject boat;
    readonly List<GameObject> swimmers = new();
    float timer;
    WatcherPhase phase;
    Vector3 boatDirection;
    Vector3 circleCenter;
    float circleAngle;
    bool speedPenaltyApplied;
    int swimmersDropped;
    float dropTimer;

    // Shared materials (created once)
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
        BoatApproaching,
        BoatCircling,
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

        CreateSharedMaterials();
        SpawnBoat();
        phase = WatcherPhase.BoatApproaching;
        timer = swimmerDropDelay;

        Debug.Log($"[WhaleWatcher] Boat spawned. Circling begins in {swimmerDropDelay}s.");
    }

    public override void OnEncounterUpdate()
    {
        timer -= Time.deltaTime;

        switch (phase)
        {
            case WatcherPhase.BoatApproaching:
                DriftBoat();
                if (timer <= 0f)
                {
                    BeginCircling();
                }
                break;

            case WatcherPhase.BoatCircling:
                CircleBoat();
                if (timer <= 0f)
                {
                    phase = WatcherPhase.DroppingSwimmers;
                    swimmersDropped = 0;
                    dropTimer = 0f;
                    Debug.Log("[WhaleWatcher] Boat finished circling. Swimmers preparing to drop.");
                }
                break;

            case WatcherPhase.DroppingSwimmers:
                CircleBoat();
                dropTimer -= Time.deltaTime;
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
                        SetPhase(EncounterPhase.Climax);
                        ApplySwimmerEffect();
                        Debug.Log("[WhaleWatcher] All swimmers in water. Speed reduced.");
                    }
                }
                // Sink any swimmers already dropped
                UpdateSwimmersSink();
                break;

            case WatcherPhase.SwimmersInWater:
                CircleBoat();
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
                CircleBoat();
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
                if (boat != null)
                {
                    boat.transform.position += boatDirection * boatSpeed * 4f * Time.deltaTime;
                    ApplyBoatSurfaceMotion();
                    SetBoatHeading(boatDirection);
                }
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
        RemoveSwimmerEffect();
        DestroySwimmers();
        if (boat != null) Destroy(boat);
        CleanupMaterials();
    }

    // ================================================================
    // MATERIALS (shared across all primitives)
    // ================================================================

    void CreateSharedMaterials()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");

        hullMat = new Material(shader) { color = new Color(0.92f, 0.94f, 0.96f) };
        cabinMat = new Material(shader) { color = new Color(0.18f, 0.42f, 0.68f) };
        railMat = new Material(shader) { color = new Color(0.6f, 0.6f, 0.6f) };
        swimmerMat = new Material(shader) { color = new Color(0.1f, 0.1f, 0.1f) }; // dark wetsuit
        windowMat = new Material(shader) { color = new Color(0.08f, 0.18f, 0.28f, 0.85f) };
        accentMat = new Material(shader) { color = new Color(0.92f, 0.18f, 0.12f) };
        wakeMat = new Material(shader) { color = new Color(0.85f, 0.95f, 1f, 0.55f) };
        passengerMat = new Material(shader) { color = new Color(0.98f, 0.84f, 0.55f) };
        finMat = new Material(shader) { color = new Color(0.2f, 0.8f, 0.9f) };
    }

    void CleanupMaterials()
    {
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
    // BOAT — proper whale watching vessel scale
    // ================================================================

    void SpawnBoat()
    {
        Vector3 playerPos = playerWhale != null ? playerWhale.transform.position : transform.position;

        // Spawn to the side and ahead of the player
        Vector3 spawnPos = playerPos + new Vector3(boatSpawnDistance, 0f, boatSpawnDistance * 0.5f);
        spawnPos.y = boatHoverHeight;

        boatDirection = (playerPos - spawnPos).normalized;
        boatDirection.y = 0f;
        circleCenter = playerPos;
        circleCenter.y = boatHoverHeight;
        Vector3 fromCenter = spawnPos - circleCenter;
        fromCenter.y = 0f;
        circleAngle = Mathf.Atan2(fromCenter.z, fromCenter.x) * Mathf.Rad2Deg;

        boat = BuildBoat();
        boat.transform.position = spawnPos;
        boat.transform.rotation = Quaternion.LookRotation(boatDirection);
    }

    GameObject BuildBoat()
    {
        var root = new GameObject("WatcherBoat");

        // Main hull — wide catamaran-style whale watching vessel
        AddPrimitive(root, PrimitiveType.Cube, Vector3.zero,
            new Vector3(6f, 1.8f, 14f), hullMat);

        // Hull bottom taper (angled front)
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, -0.4f, 5.5f),
            new Vector3(4.5f, 1f, 4f), hullMat, new Vector3(15f, 0f, 0f));

        // Deck (slightly wider than hull)
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 1.1f, 0f),
            new Vector3(7f, 0.2f, 15f), hullMat);

        // Cabin / wheelhouse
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

        // Upper observation deck
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 3.7f, -2f),
            new Vector3(5.5f, 0.2f, 5.5f), hullMat);

        // Roof / sun shade
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 4.8f, -1.5f),
            new Vector3(6f, 0.15f, 6f), cabinMat);

        // Roof supports (4 poles)
        float px = 2.5f, pz1 = -4f, pz2 = 1.5f;
        AddPrimitive(root, PrimitiveType.Cylinder, new Vector3(-px, 4.2f, pz1),
            new Vector3(0.15f, 0.6f, 0.15f), railMat);
        AddPrimitive(root, PrimitiveType.Cylinder, new Vector3(px, 4.2f, pz1),
            new Vector3(0.15f, 0.6f, 0.15f), railMat);
        AddPrimitive(root, PrimitiveType.Cylinder, new Vector3(-px, 4.2f, pz2),
            new Vector3(0.15f, 0.6f, 0.15f), railMat);
        AddPrimitive(root, PrimitiveType.Cylinder, new Vector3(px, 4.2f, pz2),
            new Vector3(0.15f, 0.6f, 0.15f), railMat);

        // Railing — front
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(0f, 1.8f, 7f),
            new Vector3(6.5f, 0.6f, 0.1f), railMat);
        // Railing — left
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(-3.3f, 1.8f, 0f),
            new Vector3(0.1f, 0.6f, 14.5f), railMat);
        // Railing — right
        AddPrimitive(root, PrimitiveType.Cube, new Vector3(3.3f, 1.8f, 0f),
            new Vector3(0.1f, 0.6f, 14.5f), railMat);

        // Antenna / mast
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
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent.transform);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.transform.localEulerAngles = eulerAngles;
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    void DriftBoat()
    {
        if (boat == null) return;

        boat.transform.position += boatDirection * boatSpeed * Time.deltaTime;

        ApplyBoatSurfaceMotion();
        SetBoatHeading(boatDirection);
    }

    void BeginCircling()
    {
        Vector3 playerPos = playerWhale != null ? playerWhale.transform.position : circleCenter;
        circleCenter = playerPos;
        circleCenter.y = boatHoverHeight;

        if (boat != null)
        {
            Vector3 offset = boat.transform.position - circleCenter;
            offset.y = 0f;
            if (offset.sqrMagnitude < 0.01f)
                offset = Vector3.right * boatCircleRadius;

            circleAngle = Mathf.Atan2(offset.z, offset.x) * Mathf.Rad2Deg;
        }

        phase = WatcherPhase.BoatCircling;
        timer = boatCircleDuration;
        Debug.Log($"[WhaleWatcher] Boat circling for {boatCircleDuration}s.");
    }

    void CircleBoat()
    {
        if (boat == null) return;

        Vector3 playerPos = playerWhale != null ? playerWhale.transform.position : circleCenter;
        circleCenter = Vector3.Lerp(circleCenter, new Vector3(playerPos.x, boatHoverHeight, playerPos.z), Time.deltaTime * 0.6f);

        circleAngle += boatCircleAngularSpeed * Time.deltaTime;
        float rad = circleAngle * Mathf.Deg2Rad;
        float radius = Mathf.Max(2f, boatCircleRadius);
        Vector3 target = circleCenter + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * radius;

        Vector3 oldPos = boat.transform.position;
        Vector3 newPos = Vector3.MoveTowards(oldPos, target, boatSpeed * 2.2f * Time.deltaTime);
        newPos.y = boatHoverHeight;
        boat.transform.position = newPos;

        Vector3 tangent = newPos - oldPos;
        tangent.y = 0f;
        if (tangent.sqrMagnitude > 0.0001f)
            boatDirection = tangent.normalized;

        ApplyBoatSurfaceMotion();
        SetBoatHeading(boatDirection);
    }

    void ApplyBoatSurfaceMotion()
    {
        if (boat == null) return;

        Vector3 pos = boat.transform.position;
        pos.y = boatHoverHeight + Mathf.Sin(Time.time * 1.2f) * 0.15f;
        boat.transform.position = pos;

        Vector3 euler = boat.transform.eulerAngles;
        euler.z = Mathf.Sin(Time.time * 0.8f) * 2f; // subtle roll
        euler.x = Mathf.Sin(Time.time * 1.0f) * 1f; // subtle pitch
        boat.transform.eulerAngles = euler;
    }

    void SetBoatHeading(Vector3 direction)
    {
        if (boat == null || direction.sqrMagnitude < 0.0001f) return;

        Vector3 euler = boat.transform.eulerAngles;
        euler.y = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        boat.transform.eulerAngles = euler;
    }

    // ================================================================
    // SWIMMERS — multiple, with limbs, staggered entry
    // ================================================================

    void DropSwimmer(int index)
    {
        var root = new GameObject($"Swimmer_{index}");

        // Body (torso)
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(root.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.4f, 0.6f, 0.3f);
        Destroy(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().sharedMaterial = swimmerMat;

        // Head
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.transform.SetParent(root.transform);
        head.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        head.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
        Destroy(head.GetComponent<Collider>());
        head.GetComponent<Renderer>().sharedMaterial = swimmerMat;

        // Fins (feet)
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

        // Arms (outstretched)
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

        // Snorkel
        var snorkel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        snorkel.transform.SetParent(root.transform);
        snorkel.transform.localPosition = new Vector3(0.12f, 0.75f, 0.1f);
        snorkel.transform.localScale = new Vector3(0.04f, 0.15f, 0.04f);
        Destroy(snorkel.GetComponent<Collider>());
        snorkel.GetComponent<Renderer>().sharedMaterial = finMat;

        // Position near the boat with spread
        float angle = (360f / swimmerCount) * index * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * swimmerSpreadRadius;

        if (boat != null)
            root.transform.position = boat.transform.position + Vector3.down * 0.5f + offset;

        // Swimmers face slightly downward (diving posture)
        root.transform.rotation = Quaternion.Euler(25f, Random.Range(0f, 360f), 0f);

        swimmers.Add(root);
    }

    void UpdateSwimmersSink()
    {
        foreach (var s in swimmers)
        {
            if (s == null) continue;
            Vector3 pos = s.transform.position;
            float targetY = -swimmerSinkDepth + Random.Range(-0.5f, 0.5f) * 0.01f;
            pos.y = Mathf.MoveTowards(pos.y, targetY, swimmerSinkSpeed * Time.deltaTime);
            s.transform.position = pos;
        }
    }

    void AnimateSwimmers()
    {
        // Gentle swimming motion — bob and slight rotation
        for (int i = 0; i < swimmers.Count; i++)
        {
            var s = swimmers[i];
            if (s == null) continue;

            Vector3 pos = s.transform.position;
            pos.y += Mathf.Sin(Time.time * 2f + i * 1.5f) * 0.003f;
            s.transform.position = pos;

            // Kick animation via subtle rotation
            Vector3 euler = s.transform.eulerAngles;
            euler.x = 25f + Mathf.Sin(Time.time * 3f + i) * 8f;
            s.transform.eulerAngles = euler;
        }
    }

    void RaiseSwimmers()
    {
        if (boat == null) return;
        foreach (var s in swimmers)
        {
            if (s == null) continue;
            Vector3 target = boat.transform.position + Vector3.down * 0.5f;
            s.transform.position = Vector3.MoveTowards(
                s.transform.position, target, swimmerSinkSpeed * 2.5f * Time.deltaTime);
        }
    }

    void DestroySwimmers()
    {
        foreach (var s in swimmers)
            if (s != null) Destroy(s);
        swimmers.Clear();
    }

    // ================================================================
    // EFFECTS
    // ================================================================

    void ApplySwimmerEffect()
    {
        if (speedPenaltyApplied || playerWhale == null) return;

        var movement = playerWhale.GetComponent<WhaleMovement>();
        if (movement != null)
            movement.speedMultiplier *= (1f - swimmerSpeedPenalty);

        speedPenaltyApplied = true;
    }

    void RemoveSwimmerEffect()
    {
        if (!speedPenaltyApplied || playerWhale == null) return;

        var movement = playerWhale.GetComponent<WhaleMovement>();
        if (movement != null)
            movement.speedMultiplier /= (1f - swimmerSpeedPenalty);

        speedPenaltyApplied = false;
    }
}
