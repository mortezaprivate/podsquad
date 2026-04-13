using UnityEngine;

public class Ship : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public float moveSpeed = 5f;
    public float turnSpeed = 60f;

    [Header("Random Turning")]
    public float changeDirectionTime = 2f;

    private float timer;
    private float turnDirection;

    void Start()
    {
       PickNewDirection(); 
    }

    // Update is called once per frame
    void Update()
    {
        // Always move forward (local Z direction)
        transform.Translate(Vector3.forward * moveSpeed * Time.deltaTime);

        // Turn ship
        transform.Rotate(Vector3.up, turnDirection * turnSpeed * Time.deltaTime);

        // Timer for changing direction
        timer += Time.deltaTime;

        if (timer >= changeDirectionTime)
        {
            PickNewDirection();
        }
    }
    void PickNewDirection()
    {
        timer = 0f;

        // Random left (-1) or right (+1) or straight (0)
        turnDirection = Random.Range(-1f, 1f);
    }
}
