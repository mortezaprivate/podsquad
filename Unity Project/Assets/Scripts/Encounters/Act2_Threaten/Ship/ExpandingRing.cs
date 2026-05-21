using UnityEngine;

public class ExpandingRing : MonoBehaviour
{
    /* This helps expand the RingMesh and act like a wave */    
    public float speed = 5f;
    public float maxScale = 200f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        transform.localScale += Vector3.one * speed * Time.deltaTime;

        if (transform.localScale.x > maxScale)
            Destroy(gameObject);
        
    }
}
