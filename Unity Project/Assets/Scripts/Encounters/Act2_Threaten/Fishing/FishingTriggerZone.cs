using System.Collections;
using UnityEngine;

public class FishingTriggerZone : MonoBehaviour
{
    public GameObject boatPrefab;

    public Transform[] boatSpawnPoints;

    private bool hasSpawned = false;

    [Header("Info Popup")]
    public bool showInfoPopup = true;
    public string infoEncounterID = "fishing_event";
    public string infoDisplayName = "Fishing Grounds";
    [TextArea(2, 4)]
    public string infoDescription = "Fishing boats are dropping nets through the migration path.";
    [TextArea(3, 8)]
    public string infoEducationalFact = "Fishing gear entanglement can restrict movement, cause injury, and force whales to spend more energy swimming.";
    [TextArea(2, 5)]
    public string infoDataSource = "NOAA Fisheries: Entanglement of Marine Life; West Coast Large Whale Entanglement";

    [Tooltip("Popup-only padding around this trigger collider.")]
    public float infoVicinityPadding = 60f;

    private bool infoPopupActive = false;
    private Coroutine delayedShowRoutine;
    private Transform playerTransform;
    private Collider triggerCollider;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        ShowInfoPopup();

        if (!hasSpawned)
        {
            hasSpawned = true;

            foreach (Transform spawnPoint in boatSpawnPoints)
            {
                Instantiate(
                    boatPrefab,
                    spawnPoint.position,
                    spawnPoint.rotation
                );
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (!IsPlayerInInfoVicinity())
            HideInfoPopup();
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

        if (delayedShowRoutine != null)
            StopCoroutine(delayedShowRoutine);

        delayedShowRoutine = StartCoroutine(ShowInfoPopupAfterTriggerAdapters());
    }

    void HideInfoPopup()
    {
        if (!infoPopupActive)
            return;

        if (delayedShowRoutine != null)
        {
            StopCoroutine(delayedShowRoutine);
            delayedShowRoutine = null;
        }

        EncounterInfoPopupEvents.Hide(infoEncounterID);
        infoPopupActive = false;
    }

    IEnumerator ShowInfoPopupAfterTriggerAdapters()
    {
        yield return null;

        if (infoPopupActive)
            EncounterInfoPopupEvents.Refresh(infoEncounterID, infoDisplayName, infoDescription, infoEducationalFact, infoDataSource, true);

        delayedShowRoutine = null;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        triggerCollider = GetComponent<Collider>();
        playerTransform = ResolvePlayerTransform();
    }

    // Update is called once per frame
    void Update()
    {
        if (!showInfoPopup)
            return;

        if (IsPlayerInInfoVicinity())
            ShowInfoPopup();
        else
            HideInfoPopup();
    }

    Transform ResolvePlayerTransform()
    {
        if (GameManager.Instance != null && GameManager.Instance.playerWhale != null)
            return GameManager.Instance.playerWhale.transform;

        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null)
            return tagged.transform;

        WhaleMovement movement = FindAnyObjectByType<WhaleMovement>();
        return movement != null ? movement.transform : null;
    }

    bool IsPlayerInInfoVicinity()
    {
        if (playerTransform == null)
            playerTransform = ResolvePlayerTransform();

        if (playerTransform == null)
            return false;

        if (triggerCollider == null)
            triggerCollider = GetComponent<Collider>();

        if (triggerCollider == null)
            return false;

        Vector3 closest = triggerCollider.ClosestPoint(playerTransform.position);
        return Vector3.SqrMagnitude(closest - playerTransform.position) <= infoVicinityPadding * infoVicinityPadding;
    }
}
