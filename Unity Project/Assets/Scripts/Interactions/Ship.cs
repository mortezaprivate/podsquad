using UnityEngine;

public class Ship : MonoBehaviour
{
    public float speed = 5f;
    public GameObject wavePrefab;
    public float waveInterval = 8f;

    [Header("Ship Sound")]
    public Transform playerWhale;
    public float maxHearingDistance = 200f;
    public float minHearingDistance = 20f;
    public float maxVolume = 1f;

    private float timer = 0f;
    private AudioSource shipAudio;

    void Start()
    {
        shipAudio = GetComponent<AudioSource>();

        if (playerWhale == null)
        {
            GameObject whale = GameObject.FindGameObjectWithTag("Player");
            if (whale != null)
            {
                playerWhale = whale.transform;
            }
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
        // Move forward
        transform.position += transform.forward * speed * Time.deltaTime;

        // Wave spawning
        timer += Time.deltaTime;
        if (timer >= waveInterval)
        {
            SpawnWave();
            timer = 0f;
        }

        UpdateShipVolume();
    }

    void SpawnWave()
    {
        Vector3 spawnPos = transform.position + transform.forward * 5f;
        spawnPos.y = 0.2f;

        Instantiate(wavePrefab, spawnPos, Quaternion.identity);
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
}