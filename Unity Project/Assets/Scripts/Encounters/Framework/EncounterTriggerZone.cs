using UnityEngine;

/// <summary>
/// Place in the scene with a Collider (isTrigger = true).
/// Forced encounters: collider spans the full corridor width.
/// Optional encounters: collider is off the main path, with an approach cue.
///
/// REQUIREMENTS:
/// - This object: Collider with isTrigger = true
/// - Player whale: must have a Rigidbody (set to isKinematic = true)
/// - Player whale: must have a Collider
/// </summary>
[RequireComponent(typeof(Collider))]
public class EncounterTriggerZone : MonoBehaviour
{
    [Header("Data")]
    public EncounterDefinition definition;

    [Header("Player Reference (if no GameManager)")]
    [Tooltip("Drag the player whale here. If left empty, searches by tag or WhaleMovement component.")]
    public GameObject playerWhaleOverride;

    [Header("Approach Warning")]
    [Tooltip("Distance at which the approach audio cue starts playing.")]
    public float approachRadius = 60f;

    bool playerInside;
    bool hasStarted;
    bool approachCuePlayed;
    int playerOverlapCount;
    Transform playerTransform;
    GameObject resolvedPlayerWhale;
    BaseEncounterController activeController;

    void Start()
    {
        // Resolve the player whale reference
        resolvedPlayerWhale = ResolvePlayerWhale();

        if (resolvedPlayerWhale != null)
            playerTransform = resolvedPlayerWhale.transform;
        else
            Debug.LogWarning($"[EncounterTriggerZone] '{gameObject.name}': Could not find player whale. " +
                             "Assign playerWhaleOverride, or add a GameManager, or tag the whale as 'Player'.");

        if (definition == null)
            Debug.LogError($"[EncounterTriggerZone] '{gameObject.name}': No EncounterDefinition assigned!");

        // Validate collider
        var col = GetComponent<Collider>();
        if (!col.isTrigger)
        {
            Debug.LogWarning($"[EncounterTriggerZone] '{gameObject.name}': Collider is not set to isTrigger. Fixing.");
            col.isTrigger = true;
        }

        // Check player has a Rigidbody (required for OnTriggerEnter)
        if (resolvedPlayerWhale != null)
        {
            var rb = resolvedPlayerWhale.GetComponent<Rigidbody>();
            if (rb == null)
            {
                Debug.Log($"[EncounterTriggerZone] Player whale has no Rigidbody. Adding kinematic Rigidbody.");
                rb = resolvedPlayerWhale.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }

        Debug.Log($"[EncounterTriggerZone] '{gameObject.name}' ready. " +
                  $"Definition: {(definition != null ? definition.encounterID : "NONE")} | " +
                  $"Player: {(resolvedPlayerWhale != null ? resolvedPlayerWhale.name : "NOT FOUND")}");
    }

    GameObject ResolvePlayerWhale()
    {
        // 1. Explicit override
        if (playerWhaleOverride != null)
            return playerWhaleOverride;

        // 2. GameManager
        if (GameManager.Instance != null && GameManager.Instance.playerWhale != null)
            return GameManager.Instance.playerWhale;

        // 3. Tag
        var tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null)
            return tagged;

        // 4. Find by component
        var movement = FindFirstObjectByType<WhaleMovement>();
        if (movement != null)
            return movement.gameObject;

        return null;
    }

    void Update()
    {
        if (playerTransform == null || definition == null) return;

        // Approach cue
        if (!approachCuePlayed && definition.approachCue != null)
        {
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist < approachRadius)
            {
                AudioSource.PlayClipAtPoint(definition.approachCue, transform.position);
                approachCuePlayed = true;
            }
        }

        // Update active encounter
        if (playerInside && activeController != null)
            activeController.OnEncounterUpdate();
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[EncounterTriggerZone] OnTriggerEnter from: '{other.gameObject.name}'");

        // Accept if it's our resolved player whale (check the root/parent too)
        if (!IsPlayerWhale(other.gameObject))
        {
            Debug.Log($"[EncounterTriggerZone] '{other.gameObject.name}' is not the player whale, ignoring.");
            return;
        }

        Debug.Log($"[EncounterTriggerZone] PLAYER ENTERED '{definition.encounterID}'");
        playerOverlapCount++;
        if (playerInside || hasStarted)
        {
            playerInside = true;
            return;
        }

        playerInside = true;
        hasStarted = true;

        EventBus.Publish(new EncounterEnteredEvent
        {
            encounterID = definition.encounterID,
            displayName = definition.displayName,
            description = definition.description,
            educationalFact = definition.educationalFact,
            dataSource = definition.dataSource,
            isForced = definition.isForced
        });

        // Instantiate encounter prefab
        if (definition.encounterPrefab != null)
        {
            var go = Instantiate(definition.encounterPrefab, transform.position, Quaternion.identity);
            activeController = go.GetComponent<BaseEncounterController>();
            if (activeController != null)
            {
                activeController.definition = definition;
                activeController.playerWhale = resolvedPlayerWhale;
                activeController.OnEncounterStart();
                Debug.Log($"[EncounterTriggerZone] Encounter '{definition.encounterID}' started.");
            }
            else
            {
                Debug.LogError($"[EncounterTriggerZone] Encounter prefab '{definition.encounterPrefab.name}' " +
                               "has no BaseEncounterController component!");
            }
        }
        else
        {
            Debug.LogWarning($"[EncounterTriggerZone] No encounter prefab assigned for '{definition.encounterID}'.");
        }

        if (definition.blocksNavLine)
            EventBus.Publish(new NavLineVisibilityEvent { visibility = 0f });
    }

    void OnTriggerExit(Collider other)
    {
        if (!IsPlayerWhale(other.gameObject)) return;

        playerOverlapCount = Mathf.Max(0, playerOverlapCount - 1);
        if (playerOverlapCount > 0) return;

        Debug.Log($"[EncounterTriggerZone] PLAYER EXITED '{definition.encounterID}'");
        playerInside = false;

        if (activeController != null)
        {
            activeController.OnEncounterEnd();
            Destroy(activeController.gameObject);
            activeController = null;
        }

        EventBus.Publish(new EncounterExitedEvent
        {
            encounterID = definition.encounterID
        });

        if (definition.blocksNavLine)
            EventBus.Publish(new NavLineVisibilityEvent { visibility = 1f });
    }

    bool IsPlayerWhale(GameObject obj)
    {
        if (resolvedPlayerWhale == null) return false;

        // Check the object itself, its parent, or its root
        return obj == resolvedPlayerWhale
            || obj.transform.parent?.gameObject == resolvedPlayerWhale
            || obj.transform.root.gameObject == resolvedPlayerWhale;
    }
}
