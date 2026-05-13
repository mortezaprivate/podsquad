using System.Collections;
using UnityEngine;

public class FishingNet : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public FishingBoat ownerBoat;
    
    public float slowMultiplier = 0.5f;
    public float damagePerSecond = 5f;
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

            if (whale != null)
            {
                whale.SetSpeedMultiplier(slowMultiplier);
            }

            if (health != null)
            {
                health.TakeDamage(
                    damagePerSecond * Time.deltaTime
                );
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
                whale.SetSpeedMultiplier(1f);
            }
        }
    }

    private void OnDestroy()
    {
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
