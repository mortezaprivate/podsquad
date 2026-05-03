using UnityEngine;

public class HelperWhale : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Transform target;
    public float speed = 5f;

    bool pushing = false;


    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (!pushing)
        {
            transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.deltaTime);
        }
        
    }

    public void BeginPushAssist()
    {
        pushing = true;
        // Play push animation
    }
}
