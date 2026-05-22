using UnityEngine;

/* Controls ship movement, audio, disturbance effects, and whale interactions. */
public class Ship : MonoBehaviour
{
    // Movement speed of the ship.
    public float speed = 5f;

    // Prefab used for spawning ship waves.
    public GameObject wavePrefab;

    // Position waves spawn from.
    public Transform waveSpawnPoint;

    // Time between wave spawns.
    public float waveInterval = 8f;

    [Header("Ship Sound")]

    // Reference to the player whale.
    public Transform playerWhale;

    // Maximum distance the ship can be heard from.
    public float maxHearingDistance = 200f;

    // Distance where ship audio reaches full volume.
    public float minHearingDistance = 20f;

    // Maximum ship audio volume.
    public float maxVolume = 1f;

    [Header("Info Popup")]

    // Whether educational encounter popups are enabled.
    public bool showInfoPopup = true;

    // Encounter identifier for popup tracking.
    public string infoEncounterID = "cargo_ship";

    // Display title for the popup.
    public string infoDisplayName = "Cargo Ship";

    [TextArea(2, 4)]

    // Description shown in the popup.
    public string infoDescription = "A large cargo ship is passing through the migration route.";

    [TextArea(3, 8)]

    // Educational information shown in the popup.
    public string infoEducationalFact = "Large vessels add underwater noise that can mask whale calls, disrupt communication, and contribute to stress.";

    [TextArea(2, 5)]

    // Data source displayed in the popup.
    public string infoDataSource = "NOAA Fisheries: Understanding Sound in the Ocean; Marine Mammal Acoustics";

    [Tooltip("Popup-only range. Does not change ship audio, pod disturbance, or baby separation ranges.")]

    // Distance required to show encounter popup.
    public float infoPopupRange = 260f;

    [Header("Pod Disturbance")]

    // Whether the ship affects pod disturbance behaviour.
    public bool affectsPodDisturbance = true;

    [Header("Baby Whale Separation")]

    // Whether the ship can separate the baby whale.
    public bool affectsBabySeparation = true;

    // Reference to the baby whale follower system.
    public BabyWhaleFollower babyWhale;

    [Tooltip("How long the player must stay in ship range before baby separates.")]

    // Time required before separation occurs.
    public float babySeparationRequiredTime = 3.5f;

    [Tooltip("Distance baby is moved away when separated.")]

    // Distance the baby whale is moved during separation.
    public float babySeparationDistance = 200f;

    [Tooltip("Angle relative to positive world Z direction.")]

    // Direction angle used for separation positioning.
    public float babySeparationAngle = -30f;

    // Tracks how long the player has remained near the ship.
    private float babySeparationTimer = 0f;

    // Prevents repeated separation triggers.
    private bool babyHasSeparated = false;

    [Tooltip("Fixed disturbance level while player whale is within ship hearing range.")]

    // Disturbance contribution applied to the pod system.
    [Range(0f, 1f)]
    public float podDisturbanceLevel = 0.6f;

    // Tracks whether pod disturbance is currently active.
    private bool podDisturbanceActive = false;

    // Tracks whether the popup is currently active.
    private bool infoPopupActive = false;

    // Timer used for wave spawning.
    private float timer = 0f;

    // AudioSource used for ship audio playback.
    private AudioSource shipAudio;

    /* Initializes references and audio settings. */
    void Start()
    {
        shipAudio = GetComponent<AudioSource>();

        // Attempt to automatically locate the player whale.
        if (playerWhale == null)
        {
            WhaleMovement movement = FindAnyObjectByType<WhaleMovement>();

            if (movement != null)
            {
                playerWhale = movement.transform;
            }
            else
            {
                GameObject whale = GameObject.FindGameObjectWithTag("Player");

                if (whale != null)
                    playerWhale = whale.transform;
            }
        }

        // Attempt to automatically locate the baby whale.
        if (babyWhale == null)
        {
            babyWhale = FindAnyObjectByType<BabyWhaleFollower>();
        }

        // Configure looping ship audio.
        if (shipAudio != null)
        {
            shipAudio.loop = true;
            shipAudio.spatialBlend = 0f;
            shipAudio.volume = 0f;

            if (!shipAudio.isPlaying)
                shipAudio.Play();
        }
    }

    /* Updates movement, audio, disturbance, and whale interactions. */
    void Update()
    {
        // Move ship in its travel direction.
        transform.position += GetTravelDirection() * speed * Time.deltaTime;

        // Handle timed wave spawning.
        timer += Time.deltaTime;

        if (timer >= waveInterval)
        {
            SpawnWave();
            timer = 0f;
        }

        UpdateShipVolume();

        UpdatePodDisturbance();

        UpdateBabySeparation();
    }

    /* Clears active disturbance and popup effects when disabled. */
    void OnDisable()
    {
        ClearPodDisturbance();
        ClearInfoPopup();
    }

    /* Clears active disturbance and popup effects when destroyed. */
    void OnDestroy()
    {
        ClearPodDisturbance();
        ClearInfoPopup();
    }

    /* Removes this ship as a disturbance source. */
    void ClearPodDisturbance()
    {
        if (podDisturbanceActive && PodManager.Instance != null)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);
        }

        podDisturbanceActive = false;
    }

    /* Spawns a wave object behind the ship. */
    void SpawnWave()
    {
        Vector3 pos = waveSpawnPoint.position;

        // Keep spawned waves near the water surface.
        pos.y = 0.2f;

        Instantiate(wavePrefab, pos, Quaternion.identity);
    }

    /* Returns the ship travel direction. */
    Vector3 GetTravelDirection()
    {
        return -transform.right;
    }

    /* Updates ship audio volume based on player distance. */
    void UpdateShipVolume()
    {
        if (shipAudio == null || playerWhale == null) return;

        float distance = Vector3.Distance(transform.position, playerWhale.position);

        // Calculate distance-based audio scaling.
        float t = Mathf.InverseLerp(maxHearingDistance, minHearingDistance, distance);

        float targetVolume = Mathf.Clamp01(t) * maxVolume;

        shipAudio.volume = targetVolume;

        // Contribute to global boat noise level.
        GameManager.Instance?.AddBoatNoiseContribution(targetVolume);
    }

    /* Updates pod disturbance and popup behaviour. */
    void UpdatePodDisturbance()
    {
        if (playerWhale == null)
            return;

        float distance = Vector3.Distance(transform.position, playerWhale.position);

        bool playerInShipRange = distance <= maxHearingDistance;

        bool playerInPopupRange = distance <= Mathf.Max(maxHearingDistance, infoPopupRange);

        UpdateInfoPopup(playerInPopupRange);

        if (!affectsPodDisturbance)
            return;

        if (PodManager.Instance == null)
            return;

        // Add disturbance while player is within range.
        if (playerInShipRange && !podDisturbanceActive)
        {
            PodManager.Instance.AddDisturbanceSource(this, podDisturbanceLevel);

            podDisturbanceActive = true;
        }
        // Remove disturbance once player leaves range.
        else if (!playerInShipRange && podDisturbanceActive)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);

            podDisturbanceActive = false;
        }
    }

    /* Updates the educational popup visibility state. */
    void UpdateInfoPopup(bool playerInShipRange)
    {
        if (!showInfoPopup)
            return;

        // Show popup when entering range.
        if (playerInShipRange && !infoPopupActive)
        {
            EncounterInfoPopupEvents.Show(infoEncounterID, infoDisplayName, infoDescription, infoEducationalFact, infoDataSource, true);

            infoPopupActive = true;
        }
        // Hide popup when leaving range.
        else if (!playerInShipRange && infoPopupActive)
        {
            ClearInfoPopup();
        }
    }

    /* Hides the encounter popup. */
    void ClearInfoPopup()
    {
        if (!infoPopupActive)
            return;

        EncounterInfoPopupEvents.Hide(infoEncounterID);

        infoPopupActive = false;
    }

    /* Tracks prolonged ship exposure for baby whale separation. */
    void UpdateBabySeparation()
    {
        if (!affectsBabySeparation)
            return;

        if (babyHasSeparated)
            return;

        if (playerWhale == null)
            return;

        float distance = Vector3.Distance(transform.position, playerWhale.position);

        bool playerInShipRange = distance <= maxHearingDistance;

        if (playerInShipRange)
        {
            babySeparationTimer += Time.deltaTime;

            // Separate the baby whale after prolonged exposure.
            if (babySeparationTimer >= babySeparationRequiredTime)
            {
                SeparateBabyWhale();
            }
        }
        else
        {
            // Reset separation timer when player escapes the ship range.
            babySeparationTimer = 0f;
        }
    }

    /* Separates the baby whale from the player whale. */
    void SeparateBabyWhale()
    {
        if (babyHasSeparated)
            return;

        if (babyWhale == null)
        {
            Debug.LogWarning("No baby whale assigned for ship baby separation.");
            return;
        }

        // Move the baby whale away relative to world Z direction.
        babyWhale.SeparateBabyRelativeToWorldZ(
            babySeparationDistance,
            babySeparationAngle
        );

        babyHasSeparated = true;

        Debug.Log("Baby whale separated due to prolonged ship disturbance.");
    }
}