using UnityEngine;

/* Plays occasional ambient whale calls and matching ripple visuals. */
public class NPCWhaleAmbientCaller : MonoBehaviour
{
    [Header("Audio")]

    // Audio source used for ambient whale calls.
    public AudioSource audioSource;

    // Ambient whale call clips to choose from.
    public AudioClip[] ambientCalls;

    [Header("Timing")]

    // Minimum delay between ambient calls.
    public float minTimeBetweenCalls = 20f;

    // Maximum delay between ambient calls.
    public float maxTimeBetweenCalls = 45f;

    [Header("Volume")]

    // Volume used when playing ambient calls.
    [Range(0f, 1f)]
    public float callVolume = 0.35f;

    // Countdown timer until the next call.
    private float timer;

    // Visual ripple effect controller.
    private NPCWhaleCallVisual callVisual;

    /* Caches the whale call visual component. */
    void Awake()
    {
        callVisual = GetComponent<NPCWhaleCallVisual>();
    }

    /* Resets the ambient call timer when enabled. */
    void OnEnable()
    {
        ResetTimer();
    }

    /* Counts down and plays ambient calls when ready. */
    void Update()
    {
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            PlayRandomCall();

            ResetTimer();
        }
    }

    /* Sets a new random delay before the next call. */
    void ResetTimer()
    {
        timer = Random.Range(minTimeBetweenCalls, maxTimeBetweenCalls);
    }

    /* Plays a random ambient whale call. */
    void PlayRandomCall()
    {
        if (audioSource == null || ambientCalls == null || ambientCalls.Length == 0)
            return;

        AudioClip clip = ambientCalls[Random.Range(0, ambientCalls.Length)];

        if (clip != null)
        {
            audioSource.PlayOneShot(clip, callVolume);

            // Spawn ripple visuals with the audio call.
            if (callVisual != null)
                callVisual.SpawnCallRipples();
        }
    }
}