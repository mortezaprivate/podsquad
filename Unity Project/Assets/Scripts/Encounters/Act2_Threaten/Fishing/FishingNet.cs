using System.Collections;
using UnityEngine;

public class FishingNet : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public FishingBoat ownerBoat;
    
    public float slowMultiplier = 0.5f;
    public float fishingNetDamage = 1f;
    public float lifeTime = 12f;

    private Transform whaleTransform;
    private bool isAttached = false;

    // public WhaleWarningController warningController;

    void Start()
    {
        Debug.Log("START: FISHING NET ------- Instance ID = " + GetEntityId());
        Debug.Log("START: FISHING NET");
        // Destroy(gameObject, lifeTime);
        
        /* warningController = GameObject.FindGameObjectWithTag("Player").GetComponent<WhaleWarningController>();
        if (warningController == null)
        {
            Debug.LogError("////////////////WARNING CONTROLLER is NULL");
        }
        else
        {
            Debug.Log("%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%WarningController is found");
        }
        */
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
                
                // attach the net to this
                if (!isAttached)
                {
                    whaleTransform = other.transform;
                    isAttached = true;
                }
                /*
                if (transform.parent != other.transform)
                {
                    transform.SetParent(other.transform);
                }
                */
            }
            if (health != null)
            {
                health.TakeDamage(fishingNetDamage);
            }
            // Show the warning
            // warningController?.ShowNetWarning("WARNING! Fishing net damages your health - swim away!");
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

            // Detach the net
            isAttached = false;
            whaleTransform = null;
            // transform.SetParent(null);
            // Hide the warning
            // warningController?.HideNetWarning();
        }
    }

    /* This makes sure that once the net is destroyed, then every 
     other component around it gets destroyed as well. */
    private void OnDestroy()
    {
        isAttached = false;
        whaleTransform = null;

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
        // warningController?.HideNetWarning();

        if (ownerBoat != null)
        {
            ownerBoat.NetDestroyed();
        }
        // detach net from whale
        // transform.SetParent(null);
        
    }

    // Update is called once per frame
    void Update()
    {
        if (isAttached && whaleTransform != null)
        {
            // Follow the whale smoothly
            transform.position = Vector3.Lerp(
                transform.position,
                whaleTransform.position,
                5f * Time.deltaTime
            );
        }
        
    }
}
