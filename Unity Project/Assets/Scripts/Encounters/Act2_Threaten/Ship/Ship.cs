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
    }

    void OnDestroy()
    {
        ClearPodDisturbance();
    }

    void ClearPodDisturbance()
    {
        if (podDisturbanceActive && PodManager.Instance != null)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);
        }

        podDisturbanceActive = false;
    }

    void SpawnWave()
    {
        //Vector3 spawnPos = transform.position + GetTravelDirection() * 1f;
        //Vector3 spawnPos = transform.position;
        Vector3 pos = waveSpawnPoint.position;
        pos.y = 0.2f;

        Instantiate(wavePrefab, pos, Quaternion.identity);
    }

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

        Debug.Log($"Ship audio distance={distance:F1}, volume={targetVolume:F2}, playerWhale={playerWhale.name}");
    }

    void UpdatePodDisturbance()
    {
        if (!affectsPodDisturbance)
            return;

        if (PodManager.Instance == null || playerWhale == null)
            return;

        float distance = Vector3.Distance(transform.position, playerWhale.position);

        bool playerInShipRange = distance <= maxHearingDistance;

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
