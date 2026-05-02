using UnityEngine;

public class NSWCoastTriggerZone : MonoBehaviour
{
    public EngtanglementSequence sequence;


    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            sequence.StartEntanglement();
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
