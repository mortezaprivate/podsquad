using UnityEngine;

public class WhaleShipInteraction : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("ACCIDENTS! Triggered with: " + other.name);
        if (other.CompareTag("Wave"))
        {
            Debug.Log("ACCIDENTS! Wave hit the Whale!");
        }
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
