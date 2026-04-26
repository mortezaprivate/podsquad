using System.Buffers;
using UnityEngine;

public class WhaleShipInteraction : MonoBehaviour
{
    private WhaleReactionController reaction;
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("ACCIDENTS! Triggered with: " + other.name);
        if (other.CompareTag("Wave"))
        {
            Debug.Log("Wave ENTER - Whale is inside the wave");
            reaction?.StartContinuousReaction();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Wave"))
        {
            Debug.Log("Wave EXIT - whale left the wave");
            reaction?.StopContinuousReaction();
        }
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
