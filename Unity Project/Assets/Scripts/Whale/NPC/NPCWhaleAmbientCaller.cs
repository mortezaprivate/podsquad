using UnityEngine;

public class NPCWhaleAmbientCaller : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip[] ambientCalls;

    [Header("Timing")]
    public float minTimeBetweenCalls = 20f;
    public float maxTimeBetweenCalls = 45f;

    [Header("Volume")]
    [Range(0f, 1f)]
    public float callVolume = 0.35f;

    private float timer;
    private NPCWhaleCallVisual callVisual;

    void Awake()
    {
        callVisual = GetComponent<NPCWhaleCallVisual>();
    }

    void OnEnable()
    {
        ResetTimer();
    }

    void Update()
    {
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            PlayRandomCall();
            ResetTimer();
        }
    }

    void ResetTimer()
    {
        timer = Random.Range(minTimeBetweenCalls, maxTimeBetweenCalls);
    }

    void PlayRandomCall()
    {
        if (audioSource == null || ambientCalls == null || ambientCalls.Length == 0)
            return;

        AudioClip clip = ambientCalls[Random.Range(0, ambientCalls.Length)];

        if (clip != null)
        {
            audioSource.PlayOneShot(clip, callVolume);

            if (callVisual != null)
                callVisual.SpawnCallRipples();
        }
    }
}