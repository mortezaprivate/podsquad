using UnityEngine;

public class WhaleShipInteraction : MonoBehaviour
{
    private WhaleReactionController reaction;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Wave"))
            return;

        reaction?.StartContinuousReaction();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Wave"))
            return;

        reaction?.StopContinuousReaction();
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        reaction = GetComponent<WhaleReactionController>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
