using UnityEngine;

public class Submarine : MonoBehaviour
{
    public float speed = 10f;
/*
    [Header("Wave")]
    public GameObject wavePrefab;
    public float waveInterval = 3f;
    public float oceanSurfaceY = 5f;
*/
    [Header("Depth")]
    public float submarineDepth = -15f;

    [Header("Submarine Sound")]
    public Transform playerWhale;
    public float maxHearingDistance = 250f;
    public float minHearingDistance = 30f;
    public float maxVolume = 0.7f;

    private float timer = 0f;
    private AudioSource submarineAudio;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        submarineAudio = GetComponent<AudioSource>();

        if (playerWhale == null)
        {
            GameObject whale =
                GameObject.FindGameObjectWithTag("Player");

            if (whale != null)
            {
                playerWhale = whale.transform;
            }
        }

        if (submarineAudio != null)
        {
            submarineAudio.loop = true;
            submarineAudio.spatialBlend = 0f;
            submarineAudio.volume = 0f;

            if (!submarineAudio.isPlaying)
                submarineAudio.Play();
        }
    }

    // Update is called once per frame
    void Update()
    {
        MoveSubmarine();
    /*
        timer += Time.deltaTime;

        if (timer >= waveInterval)
        {
            SpawnWave();
            timer = 0f;
        }
    */
        UpdateSubmarineVolume(); 
    }

    void MoveSubmarine()
    {
        // Move horizontally
        transform.position +=
            Vector3.right * speed * Time.deltaTime;

        // Lock depth
        Vector3 pos = transform.position;
        pos.y = submarineDepth;
        transform.position = pos;
    }
/*
    void SpawnWave()
    {
        Vector3 spawnPos = transform.position;

        // Project wave to ocean surface
        spawnPos.y = oceanSurfaceY;

        Instantiate(
            wavePrefab,
            spawnPos,
            Quaternion.identity
        );
        Debug.Log("***SUBMARINE wave spawned");
    }
*/
    void UpdateSubmarineVolume()
    {
        if (submarineAudio == null || playerWhale == null)
            return;

        float distance =
            Vector3.Distance(
                transform.position,
                playerWhale.position
            );

        float t = Mathf.InverseLerp(
            maxHearingDistance,
            minHearingDistance,
            distance
        );

        float targetVolume =
            Mathf.Clamp01(t) * maxVolume;

        submarineAudio.volume = targetVolume;

        GameManager.Instance?.
            AddBoatNoiseContribution(targetVolume);
    }

}
