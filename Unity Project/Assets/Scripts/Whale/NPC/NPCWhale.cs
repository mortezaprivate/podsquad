using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(Collider))]
/* Controls NPC whale behaviour, pod joining, responses, and audio interactions. */
public class NPCWhale : MonoBehaviour
{
    [Header("Identity")]

    // Display name of the whale.
    public string whaleName = "Wild Whale";

    [Header("State")]

    // Current behavioural state of the whale.
    [SerializeField] private NPCWhaleState state = NPCWhaleState.Wild;

    // Public read-only access to the whale state.
    public NPCWhaleState State => state;

    [Header("Joining")]

    // Distance required before the whale joins the pod.
    public float joinDistance = 10f;

    // Whether the whale automatically joins when close enough.
    public bool autoJoinWhenClose = true;

    // Reference to the player whale transform.
    public Transform playerWhale;

    // Reference to the pod manager system.
    public PodManager podManager;

    [Header("Visual Variation")]

    // Scale multiplier used for whale size variation.
    public float sizeMultiplier = 1f;

    // Tint colour applied to the whale material.
    public Color tintColor = Color.white;

    [Header("Audio")]

    // Audio source used for whale vocalisations.
    public AudioSource audioSource;

    // Response calls used when reacting to the player.
    public AudioClip[] responseCalls;

    // Calls used when joining the pod.
    public AudioClip[] joinCalls;

    // Whether the join sound effect is enabled.
    public bool joinSoundEffectEnabled;

    // Sound effect played when joining the pod.
    public AudioClip joinSound;

    // Mixer group used for sound effects.
    [SerializeField] private AudioMixerGroup effectsMixerGroup;

    [Header("Join Visual")]

    // Optional visual effect spawned when joining the pod.
    public GameObject joinVisualPrefab;

    // Origin point for the join visual effect.
    public Transform joinVisualOrigin;

    // Lifetime of the join visual effect.
    public float joinVisualLifetime = 2.5f;

    // Volume multiplier for response calls.
    [Range(0f, 1f)]
    public float responseVolume = 0.7f;

    // Volume multiplier for join calls.
    [Range(0f, 1f)]
    public float joinVolume = 0.8f;

    // Follower behaviour controller.
    private NPCWhaleFollower follower;

    // Ambient whale call behaviour controller.
    private NPCWhaleAmbientCaller ambientCaller;

    // Wild roaming movement controller.
    private NPCWhaleWildMovement wildMovement;

    // Whale call visual effect controller.
    private NPCWhaleCallVisual callVisual;

    /* Caches required whale behaviour components. */
    void Awake()
    {
        follower = GetComponent<NPCWhaleFollower>();
        ambientCaller = GetComponent<NPCWhaleAmbientCaller>();
        wildMovement = GetComponent<NPCWhaleWildMovement>();
        callVisual = GetComponent<NPCWhaleCallVisual>();

        // Disable pod behaviours until the whale joins.
        if (follower != null)
            follower.enabled = false;

        if (ambientCaller != null)
            ambientCaller.enabled = false;
    }

    /* Finds references to the player whale and pod manager. */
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

    /* Automatically joins the pod when the player is nearby. */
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

    /* Applies randomised scale and colour variation to the whale. */
    public void ApplyVisualVariation()
    {
        transform.localScale *= sizeMultiplier;

        Renderer renderer = GetComponentInChildren<Renderer>();

        if (renderer != null)
        {
            // Create a unique material instance before tinting.
            renderer.material = new Material(renderer.material);

            renderer.material.color = tintColor;
        }
    }

    /* Checks whether the whale can currently respond to player calls. */
    public bool CanRespondToPlayerCall()
    {
        return state == NPCWhaleState.Wild || state == NPCWhaleState.Responding || state == NPCWhaleState.Trapped;
    }

    /* Plays a whale response call and visual effect. */
    public void RespondToPlayerCall(float volumeMultiplier = 1f)
    {
        if (!CanRespondToPlayerCall())
            return;

        // Move into the responding state unless trapped.
        if (state != NPCWhaleState.Trapped)
        {
            state = NPCWhaleState.Responding;
        }

        float finalVolume = responseVolume * Mathf.Clamp01(volumeMultiplier);

        PlayRandomClip(responseCalls, finalVolume);

        if (callVisual != null)
            callVisual.SpawnCallRipples();
    }

    /* Checks whether the whale is close enough to join the pod. */
    public bool IsCloseEnoughToJoin(Transform playerWhale)
    {
        if (playerWhale == null)
            return false;

        float distance = Vector3.Distance(transform.position, playerWhale.position);

        return distance <= joinDistance;
    }

    /* Transitions the whale into the player's pod. */
    public void JoinPod(Transform playerWhale, PodManager podManager)
    {
        if (state == NPCWhaleState.InPod)
            return;

        state = NPCWhaleState.InPod;

        // Disable wild movement behaviour.
        if (wildMovement != null)
            wildMovement.enabled = false;

        // PlayRandomClip(joinCalls, joinVolume); // replace with a sound effect later

        // Enable follower behaviour.
        if (follower != null)
        {
            follower.enabled = true;
            follower.SetLeader(playerWhale);
        }

        // Enable ambient pod calls.
        if (ambientCaller != null)
            ambientCaller.enabled = true;

        // Register whale with the pod manager.
        if (podManager != null)
            podManager.RegisterPodWhale(this);

        // Broadcast pod join event.
        EventBus.Publish(new WhaleJoinedPodEvent
        {
            origin = transform.position,
            whaleName = whaleName
        });

        // Play join sound effect.
        if (joinSoundEffectEnabled && SoundFXManager.instance != null && joinSound != null)
        {
            SoundFXManager.instance.PlaySoundFXClip(joinSound, transform, 0.8f, null, effectsMixerGroup);
        }
    }

    /* Plays a random clip from a supplied audio array. */
    void PlayRandomClip(AudioClip[] clips, float volume)
    {
        if (audioSource == null || clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];

        if (clip != null)
            audioSource.PlayOneShot(clip, volume);
    }
}