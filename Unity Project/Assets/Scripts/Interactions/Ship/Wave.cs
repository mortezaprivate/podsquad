using UnityEngine;

public class Wave : MonoBehaviour
{
    public float expandSpeed = 8f;
    public float maxSize = 100f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        // Expand the wave
        transform.localScale += new Vector3(1, 0, 1) * expandSpeed * Time.deltaTime;

        // Destroy after reaching max size
        if (transform.localScale.x > maxSize)
        {
            Destroy(gameObject);
        }
    
    }
}
