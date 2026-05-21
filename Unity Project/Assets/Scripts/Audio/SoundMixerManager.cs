using UnityEngine;
using UnityEngine.Audio;

/* Controls audio mixer volume levels from UI slider values. */
public class NewMonoBehaviourScript : MonoBehaviour
{
    // Reference to the main audio mixer.
    [SerializeField] private AudioMixer audioMixer;

    /* Sets the overall master volume. */
    public void SetMasterVolume(float level)
    {
        audioMixer.SetFloat("masterVolume", Mathf.Log10(level) * 20f);
    }

    /* Sets the sound effects volume. */
    public void SetSoundFXVolume(float level)
    {
        audioMixer.SetFloat("soundFXVolume", Mathf.Log10(level) * 20f);
    }

    /* Sets the whale call volume. */
    public void SetWhaleCallVolume(float level)
    {
        audioMixer.SetFloat("whaleCallVolume", Mathf.Log10(level) * 20f);
    }

    /* Sets the ambience volume. */
    public void SetAmbienceVolume(float level)
    {
        audioMixer.SetFloat("ambienceVolume", Mathf.Log10(level) * 20f);
    }

}