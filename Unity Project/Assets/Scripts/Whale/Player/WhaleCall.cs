using System;
using UnityEngine;

/// <summary>
/// Echolocation / sonar ping mechanic. Player presses E to ping.
/// Companions in range respond. Encounters modify distortionLevel
/// to suppress or delay responses.
///
/// The "baby whale whispering" mechanic uses a shorter range call
/// triggered by clicking/interacting near the calf.
/// </summary>
public class WhaleCall : MonoBehaviour
{
    [Header("Ping Settings")]
    public float pingRange = 80f;
    public float pingCooldown = 3f;
    public float whisperRange = 15f;      // mother-calf short-range call

    [Header("Distortion (set by encounters, 0 = clear, 1 = fully masked)")]
    public float distortionLevel = 0f;

    // C# events
    public event Action OnPingSent;
    public event Action<string> OnResponseReceived;  // companion name

    WhaleInput input;
    float cooldownTimer;

    void Start()
    {
        input = GetComponent<WhaleInput>();
    }

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (input != null && input.callPressed && cooldownTimer <= 0f)
            SendPing();
    }

    void SendPing()
    {
        cooldownTimer = pingCooldown;
        OnPingSent?.Invoke();

        EventBus.Publish(new WhaleCallSentEvent
        {
            origin = transform.position,
            range = pingRange
        });

        // Find companions in range
        var hits = Physics.OverlapSphere(transform.position, pingRange);
        foreach (var hit in hits)
        {
            var npcAI = hit.GetComponent<NPCWhaleAI>();
            if (npcAI == null) continue;

            // Distortion: random chance to suppress response
            if (UnityEngine.Random.value < distortionLevel)
                continue;

            string whaleName = npcAI.whaleName;
            OnResponseReceived?.Invoke(whaleName);

            EventBus.Publish(new WhaleCallResponseEvent
            {
                origin = hit.transform.position,
                whaleName = whaleName
            });
        }
    }

    /// <summary>
    /// Short-range "whisper" to calf. Triggered by interact input near calf.
    /// </summary>
    public void SendWhisper()
    {
        var hits = Physics.OverlapSphere(transform.position, whisperRange);
        foreach (var hit in hits)
        {
            var npcAI = hit.GetComponent<NPCWhaleAI>();
            if (npcAI != null && npcAI.whaleType == "calf")
            {
                OnResponseReceived?.Invoke(npcAI.whaleName);
                EventBus.Publish(new WhaleCallResponseEvent
                {
                    origin = hit.transform.position,
                    whaleName = npcAI.whaleName
                });
            }
        }
    }
}
