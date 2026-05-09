using UnityEngine;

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

    [Header("Visual Variation")]
    public float sizeMultiplier = 1f;
    public Color tintColor = Color.white;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip[] responseCalls;
    public AudioClip[] joinCalls;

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

        ApplyVisualVariation();

        if (follower != null)
            follower.enabled = false;

        if (ambientCaller != null)
            ambientCaller.enabled = false;
    }

    void ApplyVisualVariation()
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
        return state == NPCWhaleState.Wild || state == NPCWhaleState.Responding;
    }

    public void RespondToPlayerCall()
    {
        if (!CanRespondToPlayerCall())
            return;

        state = NPCWhaleState.Responding;

        PlayRandomClip(responseCalls, responseVolume);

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

        PlayRandomClip(joinCalls, joinVolume);
        //SpawnJoinVisual();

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
    }

    void PlayRandomClip(AudioClip[] clips, float volume)
    {
        if (audioSource == null || clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];

        if (clip != null)
            audioSource.PlayOneShot(clip, volume);
    }

    void SpawnJoinVisual()
    {
        if (joinVisualPrefab == null)
            return;

        Transform origin = joinVisualOrigin != null ? joinVisualOrigin : transform;

        GameObject visual = Instantiate(
            joinVisualPrefab,
            origin.position,
            origin.rotation
        );

        visual.transform.SetParent(origin, true);

        Destroy(visual, joinVisualLifetime);
    }
}