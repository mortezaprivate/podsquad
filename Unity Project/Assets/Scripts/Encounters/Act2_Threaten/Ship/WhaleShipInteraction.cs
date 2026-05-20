using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Playables;

public class WhaleShipInteraction : MonoBehaviour
{
    [Tooltip("Stops the reaction if no wave trigger has touched the whale for this long. Prevents stuck wiggle when a wave is destroyed before OnTriggerExit.")]
    public float waveContactGracePeriod = 0.35f;

    private WhaleReactionController reaction;
    private float lastWaveContactTime = float.NegativeInfinity;
    public float waveDamage = 0.5f;

    // public WaveWarningUI warningUI;

    void Awake()
    {
        reaction = GetComponent<WhaleReactionController>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Wave"))
            return;

        MarkWaveContact();

        // Applying damage here
        WhaleHealth health = GetComponent<WhaleHealth>();
        if (health != null)
        {
            health.TakeDamage(waveDamage);
        }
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
            // warningUI?.HideWarning(); // red flash to stop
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
        // warningUI?.ShowWarning("WARNING! Ship and its wave is damaging your health - swim away!"); // red flash to begin
        NotificationPopupController.Instance.Show(
            "The ship and its wave is hurting you - swim away!",
            1f
        );
    }
}
