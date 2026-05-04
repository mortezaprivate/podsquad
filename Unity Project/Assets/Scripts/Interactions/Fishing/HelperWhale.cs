using UnityEngine;

public class HelperWhale : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Transform target;
    public float speed = 5f;

    public float orbitDistance = 20f;
    public float orbitSpeed = 50f;

    private bool pushing = false;
    private bool reachedTarget = false;
    private bool orbitInitialized = false;



    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (target == null) return;

        if (!reachedTarget)
        {
            // Move toward the player whale
            transform.position = Vector3.MoveTowards(
                transform.position,
                target.position,
                speed * Time.deltaTime
            );
        
            float distance = Vector3.Distance(transform.position, target.position);

            if (distance < orbitDistance)
            {
                reachedTarget = true;
            }
        }
        else if (!pushing)
        {
            // Ensure we are at correct orbit radius ONLY ONCE
            if (!orbitInitialized)
            {
                Vector3 offset = (transform.position - target.position).normalized * orbitDistance;
                transform.position = target.position + offset;
                orbitInitialized = true;
            }
           

            // Orbit around the whale
            transform.RotateAround(
                target.position,
                Vector3.up,
                orbitSpeed * Time.deltaTime
            );

            // Face movement direction (better than LookAt)
            transform.forward = Vector3.Cross(Vector3.up, 
                (transform.position - target.position)
                ).normalized;
        }

    }

    public void BeginPushAssist()
    {
        pushing = true;
        // Play push upward or trigger animation
    }
}
