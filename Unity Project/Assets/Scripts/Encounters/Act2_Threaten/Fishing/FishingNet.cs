using System.Collections;
using UnityEngine;

public class FishingNet : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public FishingBoat ownerBoat;
    
    public float slowMultiplier = 0.5f;
    public float damagePerTick = 5f;
    public float lifeTime = 12f;

    void Start()
    {
        Destroy(gameObject, lifeTime);
        
        StartCoroutine(DestroyAfterTime());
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
                health.TakeDamage(damagePerTick);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Whale"))
        {
            WhaleMovement whale =
                other.GetComponent<WhaleMovement>();

            if (whale != null)
            {
                whale.speedMultiplier = 1f;
            }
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
