using System.Collections;
using UnityEngine;

public class FishingBoat : MonoBehaviour
{
    /* This class is the brain of all the operations in the fishing net game */
    [Header("Fishing Nets")]
    public GameObject fishingNetPrefab;

    public float minSpawnTime = 0.0f;
    public float maxSpawnTime = 0.5f;

    public float spawnRadius = 250f;

    public int maxNets = 7;
    private int currentNets = 0;

    public float minDepth = -50f;
    public float maxDepth = 0f;

    [Header("Fishing Boat Sound")]
    [Tooltip("Drag the actual visible boat child object here, not the prefab/root if they are offset.")]
    public Transform soundOrigin;

    public Transform playerWhale;
    public AudioClip boatNoiseClip;

    [Tooltip("Close distance where the boat is full volume.")]
    public float minHearingDistance = 20f;

    [Tooltip("Far distance where the boat becomes silent.")]
    public float maxHearingDistance = 200f;

    public float maxVolume = 0.7f;

    [Header("Pitch Variation")]
    public bool randomisePitch = true;
    public float minPitch = 0.92f;
    public float maxPitch = 1.08f;

    [Header("Debug")]
    public bool showAudioDebug = false;

    private AudioSource boatAudio;

    private void Start()
    {
        SetupBoatAudio();

        Debug.Log("Boat started spawning nets");
        StartCoroutine(SpawnNets());
    }

    private void Update()
    {
        UpdateBoatVolume();
    }

    void SetupBoatAudio()
    {
        // If you forget to drag a sound origin, it will use this object.
        // But ideally drag the actual visible boat child object into Sound Origin.
        if (soundOrigin == null)
        {
            soundOrigin = transform;
        }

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
                {
                    playerWhale = whale.transform;
                }
            }
        }

        boatAudio = soundOrigin.GetComponent<AudioSource>();

        if (boatAudio == null)
        {
            boatAudio = soundOrigin.gameObject.AddComponent<AudioSource>();
        }

        if (boatNoiseClip != null)
        {
            boatAudio.clip = boatNoiseClip;
        }

        boatAudio.loop = true;
        boatAudio.playOnAwake = false;

        // Same style as the big ship script:
        // 2D audio, with volume manually controlled by whale distance.
        boatAudio.spatialBlend = 0f;
        boatAudio.volume = 0f;

        if (randomisePitch)
        {
            boatAudio.pitch = Random.Range(minPitch, maxPitch);
        }

        if (boatAudio.clip != null && !boatAudio.isPlaying)
        {
            boatAudio.Play();
        }
    }

    void UpdateBoatVolume()
    {
        if (boatAudio == null || playerWhale == null || soundOrigin == null)
            return;

        float distance = Vector3.Distance(soundOrigin.position, playerWhale.position);

        float targetVolume;

        if (distance <= minHearingDistance)
        {
            // Very close = loudest
            targetVolume = maxVolume;
        }
        else if (distance >= maxHearingDistance)
        {
            // Too far = silent
            targetVolume = 0f;
        }
        else
        {
            // Between min and max = fade from loud to quiet
            float distancePercent =
                (distance - minHearingDistance) /
                (maxHearingDistance - minHearingDistance);

            targetVolume = Mathf.Lerp(maxVolume, 0f, distancePercent);
        }

        boatAudio.volume = targetVolume;

        GameManager.Instance?.AddBoatNoiseContribution(targetVolume);

        if (showAudioDebug)
        {
            Debug.Log(
                $"Fishing boat audio | origin: {soundOrigin.name} | distance: {distance:F1} | volume: {targetVolume:F2}"
            );
        }
    }

    IEnumerator SpawnNets()
    {
        while (true)
        {
            if (currentNets < maxNets)
            {
                SpawnNet();
            }

            float waitTime = Random.Range(
                minSpawnTime,
                maxSpawnTime
            );

            yield return new WaitForSeconds(waitTime);
        }
    }

    void SpawnNet()
    {
        Vector3 randomOffset = new Vector3(
            Random.Range(-spawnRadius, spawnRadius),
            0,
            Random.Range(-spawnRadius, spawnRadius)
        );

        float depth = Random.Range(minDepth, maxDepth);

        Vector3 spawnPos = new Vector3(
            transform.position.x + randomOffset.x,
            depth,
            transform.position.z + randomOffset.z
        );

        GameObject net = Instantiate(
            fishingNetPrefab,
            spawnPos,
            Quaternion.identity
        );

        currentNets++;

        FishingNet fishingNet = net.GetComponent<FishingNet>();

        if (fishingNet != null)
        {
            fishingNet.ownerBoat = this;
        }
    }

    /* Counter to keep count of the current nets */
    public void NetDestroyed()
    {
        currentNets--;

        if (currentNets < 0)
        {
            currentNets = 0;
        }
    }
}