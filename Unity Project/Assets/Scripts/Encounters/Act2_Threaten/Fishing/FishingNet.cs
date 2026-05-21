using System.Collections;
using UnityEngine;

public class FishingNet : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public FishingBoat ownerBoat;
    
    public float slowMultiplier = 0.5f;
    public float fishingNetDamage = 1f;
    public float lifeTime = 12f;

    [Header("Info Popup")]
    public bool showInfoPopup = true;
    public string infoEncounterID = "fishing_event";
    public string infoDisplayName = "Fishing Grounds";
    [TextArea(2, 4)]
    public string infoDescription = "A fishing net is caught on the whale.";
    [TextArea(3, 8)]
    public string infoEducationalFact = "Fishing gear entanglement can restrict movement, cause injury, and force whales to spend more energy swimming.";
    [TextArea(2, 5)]
    public string infoDataSource = "NOAA Fisheries: Entanglement of Marine Life; West Coast Large Whale Entanglement";

    [Tooltip("Popup-only range around loose nets before direct contact.")]
    public float infoPopupRange = 28f;

    private Transform whaleTransform;
    private bool isAttached = false;
    private bool infoPopupActive = false;
    private Transform playerTransform;

    // public WhaleWarningController warningController;

    void Start()
    {
        // Debug.Log("START: FISHING NET ------- Instance ID = " + GetEntityId());
        // Debug.Log("START: FISHING NET");
        // Destroy(gameObject, lifeTime);
        
        /* warningController = GameObject.FindGameObjectWithTag("Player").GetComponent<WhaleWarningController>();
        if (warningController == null)
        {
            Debug.LogError("////////////////WARNING CONTROLLER is NULL");
        }
        else
        {
            Debug.Log("%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%WarningController is found");
        }
        */
        playerTransform = ResolvePlayerTransform();
        StartCoroutine(DestroyAfterTime());
        Debug.Log("ENDENDENDENDENDENDENDENDENDEND");
    }

    /* It makes sure that the fishing net doesn't stay indefinitely */
    IEnumerator DestroyAfterTime()
    {
        yield return new WaitForSeconds(lifeTime);

        if (ownerBoat != null)
        {
            ownerBoat.NetDestroyed();
        }

        Destroy(gameObject);
    }
    
    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            WhaleMovement whale = other.GetComponent<WhaleMovement>();
            WhaleHealth health = other.GetComponent<WhaleHealth>();

            // Slow down the whale speed
            if (whale != null)
            {
                whale.speedMultiplier = slowMultiplier;
                
                // attach the net to this
                if (!isAttached)
                {
                    whaleTransform = other.transform;
                    isAttached = true;
                    ShowInfoPopup();
                }
                /*
                if (transform.parent != other.transform)
                {
                    transform.SetParent(other.transform);
                }
                */
            }
            if (health != null)
            {
                health.TakeDamage(fishingNetDamage);
            }
            // Show the warning
            // warningController?.ShowNetWarning("WARNING! Fishing net damages your health - swim away!");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            WhaleMovement whale =
                other.GetComponent<WhaleMovement>();

            if (whale != null)
            {
                whale.speedMultiplier = 1f;
            }

            // Detach the net
            isAttached = false;
            whaleTransform = null;
            HideInfoPopup();
            // transform.SetParent(null);
            // Hide the warning
            // warningController?.HideNetWarning();
        }
    }

    /* This makes sure that once the net is destroyed, then every 
     other component around it gets destroyed as well. */
    private void OnDestroy()
    {
        isAttached = false;
        whaleTransform = null;
        HideInfoPopup();

        GameObject whaleObj =
            GameObject.FindGameObjectWithTag("Player");

        if (whaleObj != null)
        {
            WhaleMovement whale = 
                whaleObj.GetComponent<WhaleMovement>();

            if (whale != null)
            {
                whale.speedMultiplier = 1f;
            }
        }

        // Hide the warning
        // warningController?.HideNetWarning();

        if (ownerBoat != null)
        {
            ownerBoat.NetDestroyed();
        }
        // detach net from whale
        // transform.SetParent(null);
        
    }

    // Update is called once per frame
    void Update()
    {
        if (isAttached && whaleTransform != null)
        {
            // Follow the whale smoothly
            transform.position = Vector3.Lerp(
                transform.position,
                whaleTransform.position,
                5f * Time.deltaTime
            );
        }
        else
        {
            UpdateInfoPopupVicinity();
        }
        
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

    void UpdateInfoPopupVicinity()
    {
        if (!showInfoPopup)
            return;

        if (playerTransform == null)
            playerTransform = ResolvePlayerTransform();

        if (playerTransform == null)
            return;

        float range = Mathf.Max(0f, infoPopupRange);
        bool inRange = Vector3.SqrMagnitude(playerTransform.position - transform.position) <= range * range;
        if (inRange)
            ShowInfoPopup();
        else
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
