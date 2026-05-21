using UnityEngine;

/* Moves the submarine horizontally while keeping it locked at a fixed depth. */
public class Submarine : MonoBehaviour
{
    // Horizontal movement speed of the submarine.
    public float speed = 10f;

    [Header("Depth")]

    // Fixed Y position used as the submarine depth.
    public float submarineDepth = -15f;

    // Timer reserved for future submarine behaviours.
    private float timer = 0f;

    /* Runs once when the submarine is created. */
    void Start()
    {

    }

    /* Updates submarine movement every frame. */
    void Update()
    {
        MoveSubmarine();
    }

    /* Moves the submarine forward and locks its depth. */
    void MoveSubmarine()
    {
        // Move horizontally.
        transform.position +=
            Vector3.right * speed * Time.deltaTime;

        // Lock submarine to the assigned depth.
        Vector3 pos = transform.position;
        pos.y = submarineDepth;
        transform.position = pos;
    }
}