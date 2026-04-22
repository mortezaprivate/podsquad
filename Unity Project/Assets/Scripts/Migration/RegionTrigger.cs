using UnityEngine;

[RequireComponent(typeof(Collider))]
public class RegionTrigger : MonoBehaviour
{
    [Tooltip("0-based index of the region this trigger leads into")]
    public int targetRegionIndex;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            RegionManager.Instance?.EnterRegion(targetRegionIndex);
    }
}
