using System.Collections;
using UnityEngine;

public class TrappedWhaleEncounter : MonoBehaviour
{
    [Header("References")]
    public NPCWhale npcWhale;
    public Transform playerWhale;
    public PodManager podManager;

    [Header("Net Visual")]
    public GameObject netVisual;

    [Header("Help Calls")]
    public float minTimeBetweenHelpCalls = 5f;
    public float maxTimeBetweenHelpCalls = 9f;
    public float helpCallVolumeMultiplier = 0.8f;

    [Header("Rescue")]
    public float rescueInteractionRange = 8f;
    public float requiredSurfaceY = 0f;
    public float surfaceCheckTolerance = 1f;

    [Tooltip("How much the player pushing/colliding/moving near the whale helps it rise.")]
    public float upwardRescueSpeed = 1.2f;

    [Tooltip("If true, the whale slowly sinks unless the player is helping.")]
    public bool sinkWhenNotHelped = true;

    public float sinkSpeed = 0.25f;

    [Header("State")]
    public bool isTrapped = true;
    public bool isBeingHelped;
    public bool hasBeenRescued;

    [Header("Discovery Range")]
    public float distressCallRange = 120f;
    public bool playerInDistressRange;

    [Header("Info Popup")]
    public bool showInfoPopup = true;
    public string infoEncounterID = "trapped_whale";
    public string infoDisplayName = "Trapped Whale";
    [TextArea(2, 4)]
    public string infoDescription = "A whale is trapped in netting and calling for help.";
    [TextArea(3, 8)]
    public string infoEducationalFact = "Entangled whales can carry gear for days to years, interfering with swimming, feeding, breathing, and safe migration.";
    [TextArea(2, 5)]
    public string infoDataSource = "NOAA Fisheries: Large Whale Entanglement Response";

    [Tooltip("Popup-only range. Does not change distress-call priority or rescue interaction ranges.")]
    public float infoPopupRange = 170f;

    private bool priorityEventActive;
    private bool infoPopupActive;

    private NPCWhaleWildMovement wildMovement;
    private NPCWhaleFollower follower;
    private NPCWhaleAmbientCaller ambientCaller;
    private NPCWhaleCallVisual callVisual;

    private Coroutine helpCallRoutine;

    void Awake()
    {
        if (npcWhale == null)
            npcWhale = GetComponent<NPCWhale>();

        wildMovement = GetComponent<NPCWhaleWildMovement>();
        follower = GetComponent<NPCWhaleFollower>();
        ambientCaller = GetComponent<NPCWhaleAmbientCaller>();
        callVisual = GetComponent<NPCWhaleCallVisual>();
    }

    void Start()
    {
        if (playerWhale == null)
        {
            WhaleMovement movement = FindAnyObjectByType<WhaleMovement>();
            if (movement != null)
                playerWhale = movement.transform;
        }

        if (podManager == null)
            podManager = PodManager.Instance;

        BeginTrappedState();
    }

    void Update()
    {
        if (!isTrapped || hasBeenRescued)
            return;

        UpdateDistressRange();
        UpdateRescueMovement();
        CheckRescueComplete();
    }

    void BeginTrappedState()
    {
        isTrapped = true;
        hasBeenRescued = false;

        if (wildMovement != null)
            wildMovement.enabled = false;

        if (follower != null)
            follower.enabled = false;

        if (ambientCaller != null)
            ambientCaller.enabled = false;

        if (netVisual != null)
            netVisual.SetActive(true);

        helpCallRoutine = StartCoroutine(HelpCallLoop());
    }

    IEnumerator HelpCallLoop()
    {
        while (isTrapped && !hasBeenRescued)
        {
            float wait = Random.Range(minTimeBetweenHelpCalls, maxTimeBetweenHelpCalls);
            yield return new WaitForSeconds(wait);

            SendHelpCall();
        }
    }

    void SendHelpCall()
    {
        if (!playerInDistressRange)
            return;

        if (npcWhale != null)
        {
            npcWhale.RespondToPlayerCall(helpCallVolumeMultiplier);
        }

        if (callVisual != null)
        {
            callVisual.SpawnCallRipples();
        }

        EventBus.Publish(new WhaleCallResponseEvent
        {
            origin = transform.position,
            whaleName = npcWhale != null ? npcWhale.whaleName : "Trapped Whale"
        });

        Debug.Log($"{name} is calling for help.");
    }

    void UpdateRescueMovement()
    {
        if (playerWhale == null)
            return;

        Vector3 trappedPos = transform.position;
        Vector3 playerPos = playerWhale.position;

        // Ignore height so the whale keeps rising even if the player does not rise with it
        trappedPos.y = 0f;
        playerPos.y = 0f;

        float horizontalDistanceToPlayer = Vector3.Distance(trappedPos, playerPos);

        isBeingHelped = horizontalDistanceToPlayer <= rescueInteractionRange;

        if (isBeingHelped)
        {
            transform.position += Vector3.up * upwardRescueSpeed * Time.deltaTime;
        }
        else if (sinkWhenNotHelped)
        {
            transform.position += Vector3.down * sinkSpeed * Time.deltaTime;
        }
    }

    void CheckRescueComplete()
    {
        if (transform.position.y >= requiredSurfaceY - surfaceCheckTolerance)
        {
            RescueComplete();
        }
    }

    void RescueComplete()
    {
        if (hasBeenRescued)
            return;

        hasBeenRescued = true;
        isTrapped = false;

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

        if (helpCallRoutine != null)
            StopCoroutine(helpCallRoutine);

        if (netVisual != null)
            netVisual.SetActive(false);

        if (npcWhale != null)
        {
            npcWhale.JoinPod(playerWhale, podManager);
        }

        NotificationPopupController.Instance?.Show(
            $"{npcWhale.whaleName} is free!",
            2.5f
        );

        Debug.Log($"{npcWhale.whaleName} was rescued and joined the pod.");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rescueInteractionRange);

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, distressCallRange);
    }

    void UpdateDistressRange()
    {
        if (playerWhale == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerWhale.position);
        playerInDistressRange = distanceToPlayer <= distressCallRange;

        bool playerInPopupRange = distanceToPlayer <= Mathf.Max(distressCallRange, infoPopupRange);
        if (playerInPopupRange)
            ShowInfoPopup();
        else
            HideInfoPopup();

        if (playerInDistressRange && !priorityEventActive)
        {
            priorityEventActive = true;

            EventBus.Publish(new TrappedWhalePriorityEvent
            {
                active = true,
                trappedWhale = this
            });
        }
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

    void OnDisable()
    {
        HideInfoPopup();
    }

    void OnDestroy()
    {
        HideInfoPopup();
    }

    void ShowInfoPopup()
    {
        if (!showInfoPopup || infoPopupActive)
            return;

        EncounterInfoPopupEvents.Show(infoEncounterID, infoDisplayName, infoDescription, infoEducationalFact, infoDataSource, true);
        infoPopupActive = true;
    }

    void HideInfoPopup()
    {
        if (!infoPopupActive)
            return;

        EncounterInfoPopupEvents.Hide(infoEncounterID);
        infoPopupActive = false;
    }
}
