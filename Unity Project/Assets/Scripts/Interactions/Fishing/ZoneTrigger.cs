using System.Runtime.CompilerServices;
using UnityEngine;

public class ZoneTrigger : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log(other.name + ": entered the fishing net zone");
        if (other.CompareTag("Player"))
        {
            Debug.Log("Whale caught in net!");

            WhaleMovement movement = other.GetComponent<WhaleMovement>();
            HelperWhale ai = other.GetComponent<HelperWhale>();

            if (movement != null)
                movement.isStuck = true;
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
