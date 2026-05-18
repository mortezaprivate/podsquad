using UnityEngine;

public class WhaleShipInteraction : MonoBehaviour
{
    [Tooltip("Stops the reaction if no wave trigger has touched the whale for this long. Prevents stuck wiggle when a wave is destroyed before OnTriggerExit.")]
    public float waveContactGracePeriod = 0.35f;

    private WhaleReactionController reaction;
    private float lastWaveContactTime = float.NegativeInfinity;

    void Awake()
    {
        reaction = GetComponent<WhaleReactionController>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Wave"))
            return;

        MarkWaveContact();
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Wave"))
            return;

        MarkWaveContact();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Wave"))
            return;

        lastWaveContactTime = Time.time;
    }

    void Update()
    {
        if (Time.time - lastWaveContactTime > waveContactGracePeriod)
        {
            reaction?.StopContinuousReaction();
        }
    }

    void OnDisable()
    {
        reaction?.StopContinuousReaction();
    }

    void MarkWaveContact()
    {
        lastWaveContactTime = Time.time;
        reaction?.StartContinuousReaction();
    }
}
