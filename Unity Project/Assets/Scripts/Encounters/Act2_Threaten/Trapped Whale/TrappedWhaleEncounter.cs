using System.Collections;
using UnityEngine;

/* Handles trapped whale rescue gameplay, distress calls, and pod joining. */
public class TrappedWhaleEncounter : MonoBehaviour
{
    [Header("References")]

    // Reference to the trapped NPC whale.
    public NPCWhale npcWhale;

    // Reference to the player whale transform.
    public Transform playerWhale;

    // Reference to the pod manager system.
    public PodManager podManager;

    [Header("Net Visual")]

    // Visual net object attached to the whale.
    public GameObject netVisual;

    [Header("Help Calls")]

    // Minimum delay between distress calls.
    public float minTimeBetweenHelpCalls = 5f;

    // Maximum delay between distress calls.
    public float maxTimeBetweenHelpCalls = 9f;

    // Volume multiplier applied to distress calls.
    public float helpCallVolumeMultiplier = 0.8f;

    [Header("Rescue")]

    // Horizontal distance required to help the whale.
    public float rescueInteractionRange = 8f;

    // Surface height required for rescue completion.
    public float requiredSurfaceY = 0f;

    // Allowed tolerance for surface rescue checks.
    public float surfaceCheckTolerance = 1f;

    [Tooltip("How much the player pushing/colliding/moving near the whale helps it rise.")]

    // Upward movement speed while being rescued.
    public float upwardRescueSpeed = 1.2f;

    [Tooltip("If true, the whale slowly sinks unless the player is helping.")]

    // Whether the whale sinks when not being helped.
    public bool sinkWhenNotHelped = true;

    // Downward sinking speed when not rescued.
    public float sinkSpeed = 0.25f;

    [Header("State")]

    // Whether the whale is currently trapped.
    public bool isTrapped = true;

    // Whether the player is currently helping the whale.
    public bool isBeingHelped;

    // Whether the whale has already been rescued.
    public bool hasBeenRescued;

    [Header("Discovery Range")]

    // Distance at which the distress event becomes active.
    public float distressCallRange = 120f;

    // Whether the player is currently within distress range.
    public bool playerInDistressRange;

    [Header("Info Popup")]

    // Whether informational encounter popups are enabled.
    public bool showInfoPopup = true;

    // Encounter identifier used for popup tracking.
    public string infoEncounterID = "trapped_whale";

    // Display name shown in the popup.
    public string infoDisplayName = "Trapped Whale";

    [TextArea(2, 4)]

    // Description shown in the popup.
    public string infoDescription = "A whale is trapped in netting and calling for help.";

    [TextArea(3, 8)]

    // Educational fact shown in the popup.
    public string infoEducationalFact = "Entangled whales can carry gear for days to years, interfering with swimming, feeding, breathing, and safe migration.";

    [TextArea(2, 5)]

    // Educational source shown in the popup.
    public string infoDataSource = "NOAA Fisheries: Large Whale Entanglement Response";

    [Tooltip("Popup-only range. Does not change distress-call priority or rescue interaction ranges.")]

    // Distance used for informational popup visibility.
    public float infoPopupRange = 170f;

    // Tracks whether the distress priority event is active.
    private bool priorityEventActive;

    // Tracks whether the info popup is currently active.
    private bool infoPopupActive;

    // Reference to the whale wild movement controller.
    private NPCWhaleWildMovement wildMovement;

    // Reference to the whale follower controller.
    private NPCWhaleFollower follower;

    // Reference to ambient whale call behaviour.
    private NPCWhaleAmbientCaller ambientCaller;

    // Reference to whale call visual effects.
    private NPCWhaleCallVisual callVisual;

    // Coroutine controlling distress call timing.
    private Coroutine helpCallRoutine;

    /* Caches required component references. */
    void Awake()
    {
        if (npcWhale == null)
            npcWhale = GetComponent<NPCWhale>();

        wildMovement = GetComponent<NPCWhaleWildMovement>();
        follower = GetComponent<NPCWhaleFollower>();
        ambientCaller = GetComponent<NPCWhaleAmbientCaller>();
        callVisual = GetComponent<NPCWhaleCallVisual>();
    }

    /* Initializes references and starts trapped whale behaviour. */
    void Start()
    {
        // Attempt to automatically locate the player whale.
        if (playerWhale == null)
        {
            WhaleMovement movement = FindAnyObjectByType<WhaleMovement>();

            if (movement != null)
                playerWhale = movement.transform;
        }

        // Use the global pod manager if none is assigned.
        if (podManager == null)
            podManager = PodManager.Instance;

        BeginTrappedState();
    }

    /* Updates rescue and distress behaviour while trapped. */
    void Update()
    {
        if (!isTrapped || hasBeenRescued)
            return;

        UpdateDistressRange();
        UpdateRescueMovement();
        CheckRescueComplete();
    }

    /* Configures the whale into its trapped state. */
    void BeginTrappedState()
    {
        isTrapped = true;
        hasBeenRescued = false;

        // Disable normal whale movement behaviours.
        if (wildMovement != null)
            wildMovement.enabled = false;

        if (follower != null)
            follower.enabled = false;

        if (ambientCaller != null)
            ambientCaller.enabled = false;

        // Enable net visuals.
        if (netVisual != null)
            netVisual.SetActive(true);

        // Start periodic distress calls.
        helpCallRoutine = StartCoroutine(HelpCallLoop());
    }

    /* Continuously triggers distress calls at random intervals. */
    IEnumerator HelpCallLoop()
    {
        while (isTrapped && !hasBeenRescued)
        {
            float wait = Random.Range(minTimeBetweenHelpCalls, maxTimeBetweenHelpCalls);

            yield return new WaitForSeconds(wait);

            SendHelpCall();
        }
    }

    /* Sends a distress call when the player is nearby. */
    void SendHelpCall()
    {
        if (!playerInDistressRange)
            return;

        // Trigger whale audio response.
        if (npcWhale != null)
        {
            npcWhale.RespondToPlayerCall(helpCallVolumeMultiplier);
        }

        // Spawn distress call visual effects.
        if (callVisual != null)
        {
            callVisual.SpawnCallRipples();
        }

        // Broadcast distress call event.
        EventBus.Publish(new WhaleCallResponseEvent
        {
            origin = transform.position,
            whaleName = npcWhale != null ? npcWhale.whaleName : "Trapped Whale"
        });

        Debug.Log($"{name} is calling for help.");
    }

    /* Updates whale movement while being rescued. */
    void UpdateRescueMovement()
    {
        if (playerWhale == null)
            return;

        Vector3 trappedPos = transform.position;
        Vector3 playerPos = playerWhale.position;

        // Ignore vertical difference so rescue works horizontally.
        trappedPos.y = 0f;
        playerPos.y = 0f;

        float horizontalDistanceToPlayer = Vector3.Distance(trappedPos, playerPos);

        isBeingHelped = horizontalDistanceToPlayer <= rescueInteractionRange;

        // Raise the whale while the player is helping.
        if (isBeingHelped)
        {
            transform.position += Vector3.up * upwardRescueSpeed * Time.deltaTime;
        }
        // Slowly sink if the player stops helping.
        else if (sinkWhenNotHelped)
        {
            transform.position += Vector3.down * sinkSpeed * Time.deltaTime;
        }
    }

    /* Checks whether the whale has reached the surface. */
    void CheckRescueComplete()
    {
        if (transform.position.y >= requiredSurfaceY - surfaceCheckTolerance)
        {
            RescueComplete();
        }
    }

    /* Completes the rescue encounter and joins the whale to the pod. */
    void RescueComplete()
    {
        if (hasBeenRescued)
            return;

        hasBeenRescued = true;
        isTrapped = false;

        // Disable trapped whale priority event.
        if (priorityEventActive)
        {
            priorityEventActive = false;

            EventBus.Publish(new TrappedWhalePriorityEvent
            {
                active = false,
                trappedWhale = this
            });
        }

        HideInfoPopup();

        // Stop distress call loop.
        if (helpCallRoutine != null)
            StopCoroutine(helpCallRoutine);

        // Remove net visuals.
        if (netVisual != null)
            netVisual.SetActive(false);

        // Add rescued whale to the pod.
        if (npcWhale != null)
        {
            npcWhale.JoinPod(playerWhale, podManager);
        }

        // Show rescue success notification.
        NotificationPopupController.Instance?.Show(
            $"{npcWhale.whaleName} is free!",
            2.5f
        );

        Debug.Log($"{npcWhale.whaleName} was rescued and joined the pod.");
    }

    /* Draws rescue and distress ranges in the editor. */
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rescueInteractionRange);

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, distressCallRange);
    }

    /* Updates distress range and popup visibility logic. */
    void UpdateDistressRange()
    {
        if (playerWhale == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerWhale.position);

        playerInDistressRange = distanceToPlayer <= distressCallRange;

        // Handle popup visibility range separately.
        bool playerInPopupRange = distanceToPlayer <= Mathf.Max(distressCallRange, infoPopupRange);

        if (playerInPopupRange)
            ShowInfoPopup();
        else
            HideInfoPopup();

        // Activate priority distress event when player enters range.
        if (playerInDistressRange && !priorityEventActive)
        {
            priorityEventActive = true;

            EventBus.Publish(new TrappedWhalePriorityEvent
            {
                active = true,
                trappedWhale = this
            });
        }
        // Disable priority distress event when player leaves range.
        else if (!playerInDistressRange && priorityEventActive)
        {
            priorityEventActive = false;

            EventBus.Publish(new TrappedWhalePriorityEvent
            {
                active = false,
                trappedWhale = this
            });
        }
    }

    /* Hides popups when the encounter is disabled. */
    void OnDisable()
    {
        HideInfoPopup();
    }

    /* Hides popups when the encounter is destroyed. */
    void OnDestroy()
    {
        HideInfoPopup();
    }

    /* Shows the informational encounter popup. */
    void ShowInfoPopup()
    {
        if (!showInfoPopup || infoPopupActive)
            return;

        EncounterInfoPopupEvents.Show(infoEncounterID, infoDisplayName, infoDescription, infoEducationalFact, infoDataSource, true);

        infoPopupActive = true;
    }

    /* Hides the informational encounter popup. */
    void HideInfoPopup()
    {
        if (!infoPopupActive)
            return;

        EncounterInfoPopupEvents.Hide(infoEncounterID);

        infoPopupActive = false;
    }
}