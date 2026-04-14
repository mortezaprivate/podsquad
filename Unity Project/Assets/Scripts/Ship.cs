using UnityEngine;

public class Ship : MonoBehaviour
{
public float moveSpeed = 5f;

    private Vector3 moveDirection;

    void Start()
    {
        moveDirection = transform.forward.normalized;
    }

    void Update()
    {
        transform.position += moveDirection * moveSpeed * Time.deltaTime;

        float oceanSize = 30f;
        Vector3 pos = transform.position;

        //if (pos.x < -5 || pos.x > oceanSize + 5 ||
        //    pos.z < -5 || pos.z > oceanSize + 5)
       // {
        //    Destroy(gameObject);
       // }
    }

    // IMPORTANT: must be public so other scripts (spawner) can set it
    public void SetDirection(Vector3 dir)
    {
        moveDirection = dir.normalized;

        // lock rotation ONCE so it faces movement direction
        transform.forward = moveDirection;
    }
}
