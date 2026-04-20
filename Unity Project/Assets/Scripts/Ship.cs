using UnityEngine;

public class Ship : MonoBehaviour
{
    public Transform whale;
    public float chaseSpeed = 5f;
    public float retreatSpeed = 8f; 
    public float interfereDistance = 5f;

    enum State {Idle, Chasing, Interfering, Retreating}
    State state = State.Idle;

    private Vector3 moveDirection;

    void Start()
    {
        state = State.Chasing;
    }

    void Update()
    {
        if (whale == null) return;

        switch(state)
        {
            case State.Chasing:
                Chase();
                break;            
            case State.Interfering:
                Interfere();
                break;
            case State.Retreating:
                RetreatMovement();
                break;
        }
        // transform.position += moveDirection * moveSpeed * Time.deltaTime;

        // float oceanSize = 30f;
        // Vector3 pos = transform.position;

        //if (pos.x < -5 || pos.x > oceanSize + 5 ||
        //    pos.z < -5 || pos.z > oceanSize + 5)
       // {
        //    Destroy(gameObject);
       // }
    }

    void Chase()
    {
        Debug.Log("Chasing ship: " + gameObject.name + " | Pos: " + transform.position + " | Whale: " + whale.position);
        // float dist = Vector3.Distance(transform.position, whale.position);
        Vector3 direction = (whale.position - transform.position).normalized;
        transform.position += direction * chaseSpeed * Time.deltaTime;


        // rotate smoothly toward whale
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 5f * Time.deltaTime);

        float dist = Vector3.Distance(transform.position, whale.position);

        if (dist < interfereDistance)
            state = State.Interfering;
        // transform.LookAt(whale);
        // if (dist < interfereDistance)
            // state = State.Interfering;
    }

    void Interfere()
    {
        // This is where we should be triggering the whale confusion
        // to code later
        // to code later
        transform.position = Vector3.MoveTowards(
            transform.position,
            whale.position,
            (chaseSpeed * 0.5f) * Time.deltaTime
        );
    }

    public void Retreat()
    {
        state = State.Retreating;
    }
    void RetreatMovement()
    {
        transform.position += -transform.forward * retreatSpeed * Time.deltaTime;
    }

    // IMPORTANT: must be public so other scripts (spawner) can set it
    //public void SetDirection(Vector3 dir)
    //{
        //moveDirection = dir.normalized;

        //// lock rotation ONCE so it faces movement direction
        //transform.forward = moveDirection;
    //}
}
