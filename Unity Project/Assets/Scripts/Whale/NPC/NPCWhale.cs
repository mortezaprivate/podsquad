using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(Collider))]
public class NPCWhale : MonoBehaviour
{
    [Header("Identity")]
    public string whaleName = "Wild Whale";

    [Header("State")]
    [SerializeField] private NPCWhaleState state = NPCWhaleState.Wild;
    public NPCWhaleState State => state;

    [Header("Joining")]
    public float joinDistance = 10f;

    public bool autoJoinWhenClose = true;
    public Transform playerWhale;
    public PodManager podManager;

    [Header("Visual Variation")]
    public float sizeMultiplier = 1f;
    public Color tintColor = Color.white;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip[] responseCalls;
    public AudioClip[] joinCalls;
    public bool joinSoundEffectEnabled;
    public AudioClip joinSound;
    [SerializeField] private AudioMixerGroup effectsMixerGroup;

    [Header("Join Visual")]
    public GameObject joinVisualPrefab;
    public Transform joinVisualOrigin;
    public float joinVisualLifetime = 2.5f;

    [Range(0f, 1f)]
    public float responseVolume = 0.7f;

    [Range(0f, 1f)]
    public float joinVolume = 0.8f;

    private NPCWhaleFollower follower;
    private NPCWhaleAmbientCaller ambientCaller;
    private NPCWhaleWildMovement wildMovement;
    private NPCWhaleCallVisual callVisual;

    void Awake()
    {
        follower = GetComponent<NPCWhaleFollower>();
        ambientCaller = GetComponent<NPCWhaleAmbientCaller>();
        wildMovement = GetComponent<NPCWhaleWildMovement>();
        callVisual = GetComponent<NPCWhaleCallVisual>();

        if (follower != null)
            follower.enabled = false;

        if (ambientCaller != null)
            ambientCaller.enabled = false;
    }

    void Start()
    {
        if (playerWhale == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                playerWhale = player.transform;
        }

        if (podManager == null)
            podManager = PodManager.Instance;
    }

    void Update()
    {
        if (!autoJoinWhenClose)
            return;

        if (state == NPCWhaleState.InPod || state == NPCWhaleState.Trapped)
            return;

        if (playerWhale == null)
            return;

        if (IsCloseEnoughToJoin(playerWhale))
        {
            JoinPod(playerWhale, podManager);
        }
    }

    public void ApplyVisualVariation()
    {
        transform.localScale *= sizeMultiplier;

        Renderer renderer = GetComponentInChildren<Renderer>();

        if (renderer != null)
        {
            renderer.material = new Material(renderer.material);
            renderer.material.color = tintColor;
        }
    }

    public bool CanRespondToPlayerCall()
    {
        return state == NPCWhaleState.Wild || state == NPCWhaleState.Responding || state == NPCWhaleState.Trapped;
    }

    public void RespondToPlayerCall(float volumeMultiplier = 1f)
    {
        if (!CanRespondToPlayerCall())
            return;

        if (state != NPCWhaleState.Trapped)
        {
            state = NPCWhaleState.Responding;
        }

        float finalVolume = responseVolume * Mathf.Clamp01(volumeMultiplier);
        PlayRandomClip(responseCalls, finalVolume);

        if (callVisual != null)
            callVisual.SpawnCallRipples();
    }

    public bool IsCloseEnoughToJoin(Transform playerWhale)
    {
        if (playerWhale == null)
            return false;

        float distance = Vector3.Distance(transform.position, playerWhale.position);
        return distance <= joinDistance;
    }

    public void JoinPod(Transform playerWhale, PodManager podManager)
    {
        if (state == NPCWhaleState.InPod)
            return;

        state = NPCWhaleState.InPod;

        if (wildMovement != null)
            wildMovement.enabled = false;

        // PlayRandomClip(joinCalls, joinVolume); // replace with a sound effect later

        if (follower != null)
        {
            follower.enabled = true;
            follower.SetLeader(playerWhale);
        }

        if (ambientCaller != null)
            ambientCaller.enabled = true;

        if (podManager != null)
            podManager.RegisterPodWhale(this);

        EventBus.Publish(new WhaleJoinedPodEvent
        {
            origin = transform.position,
            whaleName = whaleName
        });

        // Sound effect
        if (joinSoundEffectEnabled && SoundFXManager.instance != null && joinSound != null)
        {
            SoundFXManager.instance.PlaySoundFXClip(joinSound, transform, 0.8f, null, effectsMixerGroup);
        }
    }

    void PlayRandomClip(AudioClip[] clips, float volume)
    {
        if (audioSource == null || clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];

        if (clip != null)
            audioSource.PlayOneShot(clip, volume);
    }
}