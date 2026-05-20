using UnityEngine;

public class WhaleNetDetector : MonoBehaviour
{
    public WhaleWarningController warningController;

    public float slowMultiplier = 0.5f;
    public float netDamage = 2f;

    private WhaleMovement whaleMovement;
    private WhaleHealth whaleHealth;

    void Start()
    {
        whaleMovement = GetComponent<WhaleMovement>();
        whaleHealth = GetComponent<WhaleHealth>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("FishingNet"))
        {
            whaleMovement.speedMultiplier = slowMultiplier;
            //whaleHealth.TakeDamage(netDamage);

            warningController.ShowNetWarning(
                "WARNING! Fishing net damages your health - swim away!"
            );
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("FishingNet"))
        {
            whaleMovement.speedMultiplier = 1f;
            warningController.HideNetWarning();
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
