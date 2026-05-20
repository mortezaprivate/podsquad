using System.Collections;
using UnityEngine;

public class FishingNet : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public FishingBoat ownerBoat;
    
    public float slowMultiplier = 0.5f;
    public float fishingNetDamage = 0.5f;
    public float lifeTime = 12f;

    public WhaleWarningController warningController;

    void Start()
    {
        Debug.Log("START: FISHING NET ------- Instance ID = " + GetEntityId());
        Debug.Log("START: FISHING NET");
        // Destroy(gameObject, lifeTime);
        
        warningController = GameObject.FindGameObjectWithTag("Player").GetComponent<WhaleWarningController>();
        if (warningController == null)
        {
            Debug.LogError("////////////////WARNING CONTROLLER is NULL");
        }
        else
        {
            Debug.Log("%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%WarningController is found");
        }
        StartCoroutine(DestroyAfterTime());
        Debug.Log("ENDENDENDENDENDENDENDENDENDEND");
    }

    IEnumerator DestroyAfterTime()
    {
        yield return new WaitForSeconds(lifeTime);

        if (ownerBoat != null)
        {
            ownerBoat.NetDestroyed();
        }

        Destroy(gameObject);
    }
    
    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            WhaleMovement whale = other.GetComponent<WhaleMovement>();

            WhaleHealth health = other.GetComponent<WhaleHealth>();

            // Slow down the whale speed
            if (whale != null)
            {
                whale.speedMultiplier = slowMultiplier;
            }

            if (health != null)
            {
                health.TakeDamage(fishingNetDamage);
            }
            // Show the warning
            warningController?.ShowNetWarning("WARNING! Fishing net damages your health - swim away!");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            WhaleMovement whale =
                other.GetComponent<WhaleMovement>();

            if (whale != null)
            {
                whale.speedMultiplier = 1f;
            }

            // Hide the warning
            warningController?.HideNetWarning();
        }
    }

    private void OnDestroy()
    {
        GameObject whaleObj =
            GameObject.FindGameObjectWithTag("Player");

        if (whaleObj != null)
        {
            WhaleMovement whale = 
                whaleObj.GetComponent<WhaleMovement>();

            if (whale != null)
            {
                whale.speedMultiplier = 1f;
            }
        }

        // Hide the warning
        warningController?.HideNetWarning();

        if (ownerBoat != null)
        {
            ownerBoat.NetDestroyed();
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
