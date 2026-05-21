using UnityEngine;

// Small trigger script that shows the encounter popup without needing a full encounter controller.
[RequireComponent(typeof(Collider))]
public class EncounterPopupTrigger : MonoBehaviour
{
    [Header("Popup Content")]
    public string encounterID;
    public string displayName = "Encounter";

    [TextArea(2, 4)]
    public string description;

    [TextArea(3, 8)]
    public string educationalFact;

    [Header("Source")]
    [Tooltip("Citation or URL shown in the popup details.")]
    [TextArea(2, 5)]
    public string dataSource;
    public bool isForced;

    [Header("Player Reference")]
    [Tooltip("Optional. If empty, uses GameManager.playerWhale, Player tag, then WhaleMovement.")]
    public GameObject playerWhaleOverride;

    [Header("Behaviour")]
    [Tooltip("If true, this trigger can show the popup again after the player exits and re-enters.")]
    public bool allowRepeat = true;

    bool playerInside;
    bool hasShown;
    int playerOverlapCount;
    GameObject resolvedPlayerWhale;

    // Reset runs in the editor when the component is first added.
    void Reset()
    {
        encounterID = gameObject.name;
        displayName = ObjectNamesToTitle(gameObject.name);
        EnsureTriggerCollider();
    }

    void Awake()
    {
        EnsureTriggerCollider();
    }

    void Start()
    {
        // Cache the whale once so trigger checks are cheap during gameplay.
        resolvedPlayerWhale = ResolvePlayerWhale();

        if (string.IsNullOrWhiteSpace(encounterID))
            encounterID = gameObject.name;

        if (resolvedPlayerWhale == null)
        {
            Debug.LogWarning($"[EncounterPopupTrigger] '{gameObject.name}': Could not find player whale. " +
                             "Assign playerWhaleOverride, add GameManager.playerWhale, tag the whale as Player, or add WhaleMovement.");
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsPlayerWhale(other.gameObject))
            return;

        // A whale can have several colliders, so we count overlaps instead of using one true/false hit.
        playerOverlapCount++;
        if (playerInside || (!allowRepeat && hasShown))
        {
            playerInside = true;
            return;
        }

        playerInside = true;
        hasShown = true;

        EventBus.Publish(new EncounterEnteredEvent
        {
            encounterID = encounterID,
            displayName = displayName,
            description = description,
            educationalFact = educationalFact,
            dataSource = dataSource,
            isForced = isForced
        });
    }

    void OnTriggerExit(Collider other)
    {
        if (!IsPlayerWhale(other.gameObject))
            return;

        // Only hide once every player collider has left the trigger.
        playerOverlapCount = Mathf.Max(0, playerOverlapCount - 1);
        if (playerOverlapCount > 0)
            return;

        playerInside = false;

        EventBus.Publish(new EncounterExitedEvent
        {
            encounterID = encounterID
        });
    }

    void EnsureTriggerCollider()
    {
        var col = GetComponent<Collider>();
        if (col != null)
        {
            // Unity trigger callbacks only fire when this collider is marked as a trigger.
            col.isTrigger = true;
        }
    }

    GameObject ResolvePlayerWhale()
    {
        // Try the most specific reference first, then fall back to common scene setup options.
        if (playerWhaleOverride != null)
            return playerWhaleOverride;

        if (GameManager.Instance != null && GameManager.Instance.playerWhale != null)
            return GameManager.Instance.playerWhale;

        var tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null)
            return tagged;

        var movement = FindFirstObjectByType<WhaleMovement>();
        return movement != null ? movement.gameObject : null;
    }

    bool IsPlayerWhale(GameObject obj)
    {
        if (resolvedPlayerWhale == null)
            resolvedPlayerWhale = ResolvePlayerWhale();

        if (resolvedPlayerWhale == null)
            return false;

        // Check the object, its parent, and its root so child colliders still count as the whale.
        return obj == resolvedPlayerWhale
            || obj.transform.parent?.gameObject == resolvedPlayerWhale
            || obj.transform.root.gameObject == resolvedPlayerWhale;
    }

    static string ObjectNamesToTitle(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Encounter";

        return value.Replace("_", " ");
    }
}
