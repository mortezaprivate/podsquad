using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

/* Manages playback of sound effects and whale audio clips. */
public class SoundFXManager : MonoBehaviour
{
    // Singleton instance for global access.
    public static SoundFXManager instance;

    // Base AudioSource prefab used for spawned sounds.
    [SerializeField] private AudioSource soundFXObject;

    // Default mixer group for general sound effects.
    [SerializeField] private AudioMixerGroup defaultMixerGroup;

    // Dedicated mixer group for whale-related sounds.
    [SerializeField] private AudioMixerGroup whaleMixerGroup;

    /* Sets up the singleton instance. */
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /* Plays a sound effect clip at a position in the world. */
    public AudioClip PlaySoundFXClip(AudioClip audioClip, Transform spawnTransform, float volume,
        float? duration = null, AudioMixerGroup mixerGroup = null)
    {
        // Spawn AudioSource at the target position.
        AudioSource audioSource = Instantiate(soundFXObject, spawnTransform.position, Quaternion.identity);

        // Assign the audio clip.
        audioSource.clip = audioClip;

        // Set playback volume.
        audioSource.volume = volume;

        // Assign mixer group or fall back to default.
        audioSource.outputAudioMixerGroup = mixerGroup != null ? mixerGroup : defaultMixerGroup;

        // Handle looping sounds with a specified duration.
        if (duration.HasValue)
        {
            audioSource.loop = true;
            audioSource.Play();

            // Stop and destroy the AudioSource after the duration.
            StartCoroutine(StopAfterTime(audioSource, duration.Value));
        }
        else
        {
            // Play one-shot sound until clip finishes.
            audioSource.Play();
            Destroy(audioSource.gameObject, audioClip.length);
        }

        return audioSource.clip;
    }

    /* Plays a random sound effect clip from an array. */
    public AudioClip PlayRandomSoundFXClip(AudioClip[] audioClips, Transform spawnTransform,
        float volume, AudioMixerGroup mixerGroup = null)
    {
        // Ensure clips have been provided.
        if (audioClips == null || audioClips.Length == 0)
        {
            Debug.LogWarning("No audio clips provided to PlayRandomSoundFXClip.");
            return null;
        }

        // Select a random clip index.
        int rand = Random.Range(0, audioClips.Length);

        return PlaySoundFXClip(audioClips[rand], spawnTransform, volume, null, mixerGroup);
    }

    /* Plays a sound effect clip with optional fade in and fade out. */
    public AudioClip PlaySoundFXClipWithFade(AudioClip audioClip, Transform spawnTransform, float targetVolume,
        float fadeInTime = 0f, float fadeOutTime = 0f, float? duration = null, AudioMixerGroup mixerGroup = null)
    {
        // Ensure a valid clip was provided.
        if (audioClip == null)
        {
            Debug.LogWarning("PlaySoundFXClipWithFade called with null AudioClip.");
            return null;
        }

        // Spawn AudioSource at the target position.
        AudioSource audioSource = Instantiate(soundFXObject, spawnTransform.position, Quaternion.identity);

        // Assign clip and mixer group.
        audioSource.clip = audioClip;
        audioSource.outputAudioMixerGroup = mixerGroup != null ? mixerGroup : defaultMixerGroup;

        // Determine whether playback should loop.
        bool useTimedPlayback = duration.HasValue;

        // Loop if playback duration exceeds clip length.
        audioSource.loop = useTimedPlayback && duration.Value > audioClip.length;

        // Start silent if fading in.
        audioSource.volume = fadeInTime > 0f ? 0f : targetVolume;

        audioSource.Play();

        // Handle playback timing and fades.
        StartCoroutine(HandlePlayback(audioSource, targetVolume, fadeInTime, fadeOutTime, duration));

        return audioSource.clip;
    }

    /* Plays a random sound effect clip with fade support. */
    public AudioClip PlayRandomSoundFXClipWithFade(AudioClip[] audioClips, Transform spawnTransform, float targetVolume,
        float fadeInTime = 0f, float fadeOutTime = 0f, float? duration = null, AudioMixerGroup mixerGroup = null)
    {
        // Ensure clips have been provided.
        if (audioClips == null || audioClips.Length == 0)
        {
            Debug.LogWarning("No audio clips provided to PlayRandomSoundFXClip.");
            return null;
        }

        // Select a random clip index.
        int rand = Random.Range(0, audioClips.Length);

        return PlaySoundFXClipWithFade(audioClips[rand], spawnTransform, targetVolume, fadeInTime, fadeOutTime, duration, mixerGroup);
    }

    /* Plays a whale call sound using the whale mixer group. */
    public AudioClip PlayWhaleCall(AudioClip[] audioClips, Transform spawnTransform, float targetVolume,
        float fadeInTime = 0f, float fadeOutTime = 0f, float? duration = null)
    {
        return PlayRandomSoundFXClipWithFade(audioClips, spawnTransform, targetVolume, fadeInTime, fadeOutTime, duration, whaleMixerGroup);
    }

    /* Stops and destroys an AudioSource after a delay. */
    private IEnumerator StopAfterTime(AudioSource source, float time)
    {
        yield return new WaitForSeconds(time);

        source.Stop();
        Destroy(source.gameObject);
    }

    /* Handles playback timing, fades, and cleanup. */
    private IEnumerator HandlePlayback(AudioSource audioSource, float targetVolume,
        float fadeInTime, float fadeOutTime, float? duration)
    {
        // Ensure the AudioSource and clip are valid.
        if (audioSource == null || audioSource.clip == null)
        {
            yield break;
        }

        // Fade in audio if required.
        if (fadeInTime > 0f)
        {
            yield return StartCoroutine(FadeVolume(audioSource, 0f, targetVolume, fadeInTime));
        }
        else
        {
            audioSource.volume = targetVolume;
        }

        // Determine total playback duration.
        float totalPlaybackTime = duration ?? audioSource.clip.length;

        // Calculate how long audio should remain at full volume.
        float holdTime = totalPlaybackTime - fadeInTime - fadeOutTime;

        if (holdTime > 0f)
        {
            yield return new WaitForSeconds(holdTime);
        }

        // Fade out audio if required.
        if (fadeOutTime > 0f)
        {
            yield return StartCoroutine(FadeVolume(audioSource, audioSource.volume, 0f, fadeOutTime));
        }

        // Stop and clean up AudioSource.
        audioSource.Stop();
        Destroy(audioSource.gameObject);
    }

    /* Smoothly interpolates audio volume over time. */
    private IEnumerator FadeVolume(AudioSource audioSource, float startVolume, float endVolume, float fadeTime)
    {
        // Instantly apply target volume if fade time is invalid.
        if (fadeTime <= 0f)
        {
            audioSource.volume = endVolume;
            yield break;
        }

        float elapsedTime = 0f;

        audioSource.volume = startVolume;

        // Gradually interpolate volume over time.
        while (elapsedTime < fadeTime)
        {
            // Exit if AudioSource is destroyed during fade.
            if (audioSource == null)
            {
                yield break;
            }

            elapsedTime += Time.deltaTime;

            audioSource.volume = Mathf.Lerp(startVolume, endVolume, elapsedTime / fadeTime);

            yield return null;
        }

        // Ensure final volume is set correctly.
        if (audioSource != null)
        {
            audioSource.volume = endVolume;
        }
    }

    /* Returns the whale-specific mixer group. */
    public AudioMixerGroup GetWhaleMixerGroup()
    {
        return whaleMixerGroup;
    }

    /* Returns the default sound effects mixer group. */
    public AudioMixerGroup GetDefaultMixerGroup()
    {
        return defaultMixerGroup;
    }
}