using UnityEngine;

public class Ship : MonoBehaviour
{
    public float speed = 5f;
    public GameObject wavePrefab;
    public Transform waveSpawnPoint;
    public float waveInterval = 8f;

    [Header("Ship Sound")]
    public Transform playerWhale;
    public float maxHearingDistance = 200f;
    public float minHearingDistance = 20f;
    public float maxVolume = 1f;

    [Header("Info Popup")]
    public bool showInfoPopup = true;
    public string infoEncounterID = "cargo_ship";
    public string infoDisplayName = "Cargo Ship";
    [TextArea(2, 4)]
    public string infoDescription = "A large cargo ship is passing through the migration route.";
    [TextArea(3, 8)]
    public string infoEducationalFact = "Large vessels add underwater noise that can mask whale calls, disrupt communication, and contribute to stress.";
    [TextArea(2, 5)]
    public string infoDataSource = "NOAA Fisheries: Understanding Sound in the Ocean; Marine Mammal Acoustics";

    [Tooltip("Popup-only range. Does not change ship audio, pod disturbance, or baby separation ranges.")]
    public float infoPopupRange = 260f;

    [Header("Pod Disturbance")]
    public bool affectsPodDisturbance = true;

    [Header("Baby Whale Separation")]
    public bool affectsBabySeparation = true;
    public BabyWhaleFollower babyWhale;

    [Tooltip("How long the player must stay in ship range before baby separates.")]
    public float babySeparationRequiredTime = 3.5f;

    [Tooltip("Distance baby is moved away when separated.")]
    public float babySeparationDistance = 200f;

    [Tooltip("Angle relative to positive world Z direction.")]
    public float babySeparationAngle = -30f;

    private float babySeparationTimer = 0f;
    private bool babyHasSeparated = false;

    [Tooltip("Fixed disturbance level while player whale is within ship hearing range.")]
    [Range(0f, 1f)]
    public float podDisturbanceLevel = 0.6f;

    private bool podDisturbanceActive = false;
    private bool infoPopupActive = false;

    private float timer = 0f;
    private AudioSource shipAudio;

    void Start()
    {
        shipAudio = GetComponent<AudioSource>();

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

        if (babyWhale == null)
        {
            babyWhale = FindAnyObjectByType<BabyWhaleFollower>();
        }

        if (shipAudio != null)
        {
            shipAudio.loop = true;
            shipAudio.spatialBlend = 0f;
            shipAudio.volume = 0f;

            if (!shipAudio.isPlaying)
                shipAudio.Play();
        }
    }

    void Update()
    {
        transform.position += GetTravelDirection() * speed * Time.deltaTime;

        // Wave spawning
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

    void OnDisable()
    {
        ClearPodDisturbance();
        ClearInfoPopup();
    }

    void OnDestroy()
    {
        ClearPodDisturbance();
        ClearInfoPopup();
    }

    void ClearPodDisturbance()
    {
        if (podDisturbanceActive && PodManager.Instance != null)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);
        }

        podDisturbanceActive = false;
    }

    /* This function spawns waves for the ship. */
    void SpawnWave()
    {
        //Vector3 spawnPos = transform.position + GetTravelDirection() * 1f;
        //Vector3 spawnPos = transform.position;
        Vector3 pos = waveSpawnPoint.position;
        pos.y = 0.2f;

        Instantiate(wavePrefab, pos, Quaternion.identity);
    }

    /* Making sure that the ship is travelling in the right direction */
    Vector3 GetTravelDirection()
    {
        return -transform.right;
    }

    void UpdateShipVolume()
    {
        if (shipAudio == null || playerWhale == null) return;

        float distance = Vector3.Distance(transform.position, playerWhale.position);

        float t = Mathf.InverseLerp(maxHearingDistance, minHearingDistance, distance);
        float targetVolume = Mathf.Clamp01(t) * maxVolume;

        shipAudio.volume = targetVolume;

        GameManager.Instance?.AddBoatNoiseContribution(targetVolume);
    }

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

        if (playerInShipRange && !podDisturbanceActive)
        {
            PodManager.Instance.AddDisturbanceSource(this, podDisturbanceLevel);
            podDisturbanceActive = true;
        }
        else if (!playerInShipRange && podDisturbanceActive)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);
            podDisturbanceActive = false;
        }
    }

    void UpdateInfoPopup(bool playerInShipRange)
    {
        if (!showInfoPopup)
            return;

        if (playerInShipRange && !infoPopupActive)
        {
            EncounterInfoPopupEvents.Show(infoEncounterID, infoDisplayName, infoDescription, infoEducationalFact, infoDataSource, true);
            infoPopupActive = true;
        }
        else if (!playerInShipRange && infoPopupActive)
        {
            ClearInfoPopup();
        }
    }

    void ClearInfoPopup()
    {
        if (!infoPopupActive)
            return;

        EncounterInfoPopupEvents.Hide(infoEncounterID);
        infoPopupActive = false;
    }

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

            if (babySeparationTimer >= babySeparationRequiredTime)
            {
                SeparateBabyWhale();
            }
        }
        else
        {
            // Player escaped the ship range, so restart the countdown
            babySeparationTimer = 0f;
        }
    }

    void SeparateBabyWhale()
    {
        if (babyHasSeparated)
            return;

        if (babyWhale == null)
        {
            Debug.LogWarning("No baby whale assigned for ship baby separation.");
            return;
        }

        babyWhale.SeparateBabyRelativeToWorldZ(
            babySeparationDistance,
            babySeparationAngle
        );

        babyHasSeparated = true;

        Debug.Log("Baby whale separated due to prolonged ship disturbance.");
    }
}
