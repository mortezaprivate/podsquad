using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class SoundFXManager : MonoBehaviour
{
    public static SoundFXManager instance;

    [SerializeField] private AudioSource soundFXObject;
    [SerializeField] private AudioMixerGroup defaultMixerGroup;
    [SerializeField] private AudioMixerGroup whaleMixerGroup;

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

    public AudioSource PlaySoundFXClip(AudioClip audioClip, Transform spawnTransform, float volume, 
        float? duration = null, AudioMixerGroup mixerGroup = null)
    {
        // Spawn in gameObject
        AudioSource audioSource = Instantiate(soundFXObject, spawnTransform.position, Quaternion.identity);

        // Assign the audioClip
        audioSource.clip = audioClip;

        // Assign volume
        audioSource.volume = volume;

        // Set output mixer group
        audioSource.outputAudioMixerGroup = mixerGroup != null ? mixerGroup : defaultMixerGroup;

        // Play sound effect clip
        if (duration.HasValue)
        {
            // Duration provided
            audioSource.loop = true;
            audioSource.Play();
            StartCoroutine(StopAfterTime(audioSource, duration.Value));
        }
        else
        {
            // No duration, play to end
            audioSource.Play();
            Destroy(audioSource.gameObject, audioClip.length);
        }

        return audioSource;
    }

    public AudioSource PlayRandomSoundFXClip(AudioClip[] audioClips, Transform spawnTransform, 
        float volume, AudioMixerGroup mixerGroup = null)
    {
        // Check audio clips have been provided
        if (audioClips == null || audioClips.Length == 0)
        {
            Debug.LogWarning("No audio clips provided to PlayRandomSoundFXClip.");
            return null;
        }
        // Assign a random index
        int rand = Random.Range(0, audioClips.Length);

        return PlaySoundFXClip(audioClips[rand], spawnTransform, volume, null, mixerGroup);
    }

    public AudioSource PlaySoundFXClipWithFade(AudioClip audioClip, Transform spawnTransform, float targetVolume,
        float fadeInTime = 0f, float fadeOutTime = 0f, float? duration = null, AudioMixerGroup mixerGroup = null)
    {
        if (audioClip == null)
        {
            Debug.LogWarning("PlaySoundFXClipWithFade called with null AudioClip.");
            return null;
        }

        AudioSource audioSource = Instantiate(soundFXObject, spawnTransform.position, Quaternion.identity);
        audioSource.clip = audioClip;
        audioSource.outputAudioMixerGroup = mixerGroup != null ? mixerGroup : defaultMixerGroup;

        bool useTimedPlayback = duration.HasValue;

        // If duration is specified, allow looping to fill the time
        audioSource.loop = useTimedPlayback && duration.Value > audioClip.length;

        // Start silent if fading in
        audioSource.volume = fadeInTime > 0f ? 0f : targetVolume;
        audioSource.Play();

        StartCoroutine(HandlePlayback(audioSource, targetVolume, fadeInTime, fadeOutTime, duration));

        return audioSource;
    }

    public AudioSource PlayRandomSoundFXClipWithFade(AudioClip[] audioClips, Transform spawnTransform, float targetVolume,
        float fadeInTime = 0f, float fadeOutTime = 0f, float? duration = null, AudioMixerGroup mixerGroup = null)
    {
        // Check audio clips have been provided
        if (audioClips == null || audioClips.Length == 0)
        {
            Debug.LogWarning("No audio clips provided to PlayRandomSoundFXClip.");
            return null;
        }
        // Assign a random index
        int rand = Random.Range(0, audioClips.Length);

        return PlaySoundFXClipWithFade(audioClips[rand], spawnTransform, targetVolume, fadeInTime, fadeOutTime, duration, mixerGroup);
    }

    public AudioSource PlayWhaleCall(AudioClip[] audioClips, Transform spawnTransform, float targetVolume,
        float fadeInTime = 0f, float fadeOutTime = 0f, float? duration = null)
    {
        return PlayRandomSoundFXClipWithFade(audioClips, spawnTransform, targetVolume, fadeInTime, fadeOutTime, duration, whaleMixerGroup);
    }


    private IEnumerator StopAfterTime(AudioSource source, float time)
    {
        yield return new WaitForSeconds(time);

        source.Stop();
        Destroy(source.gameObject);
    }

    private IEnumerator HandlePlayback(AudioSource audioSource, float targetVolume,
        float fadeInTime, float fadeOutTime, float? duration)
    {
        if (audioSource == null || audioSource.clip == null)
        {
            yield break;
        }

        // Fade in
        if (fadeInTime > 0f)
        {
            yield return StartCoroutine(FadeVolume(audioSource, 0f, targetVolume, fadeInTime));
        }
        else
        {
            audioSource.volume = targetVolume;
        }
        float totalPlaybackTime = duration ?? audioSource.clip.length;

        // Work out how long to stay at full volume before fade out starts
        float holdTime = totalPlaybackTime - fadeInTime - fadeOutTime;
        if (holdTime > 0f)
        {
            yield return new WaitForSeconds(holdTime);
        }

        // Fade out
        if (fadeOutTime > 0f)
        {
            yield return StartCoroutine(FadeVolume(audioSource, audioSource.volume, 0f, fadeOutTime));
        }

        audioSource.Stop();
        Destroy(audioSource.gameObject);
    }

    private IEnumerator FadeVolume(AudioSource audioSource, float startVolume, float endVolume, float fadeTime)
    {
        if (fadeTime <= 0f)
        {
            audioSource.volume = endVolume;
            yield break;
        }

        float elapsedTime = 0f;
        audioSource.volume = startVolume;

        while (elapsedTime < fadeTime)
        {
            if (audioSource == null)
            {
                yield break;
            }
            elapsedTime += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, endVolume, elapsedTime / fadeTime);
            yield return null;
        }

        if (audioSource != null)
        {
            audioSource.volume = endVolume;
        }
    }

    public AudioMixerGroup GetWhaleMixerGroup()
    {
        return whaleMixerGroup;
    }


    public AudioMixerGroup GetDefaultMixerGroup()
    {
        return defaultMixerGroup;
    }


}