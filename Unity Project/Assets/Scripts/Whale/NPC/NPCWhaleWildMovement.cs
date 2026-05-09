using UnityEngine;

public class NPCWhaleWildMovement : MonoBehaviour
{
    [Header("Wandering")]
    public float wanderRadius = 12f;
    public float moveSpeed = 1.2f;
    public float rotationSpeed = 2.5f;
    public float minTimeAtPoint = 2f;
    public float maxTimeAtPoint = 5f;

    [Header("Natural Movement")]
    public float sideSwayAmount = 0.5f;
    public float sideSwaySpeed = 0.7f;
    public float verticalBobAmount = 0.2f;
    public float verticalBobSpeed = 0.9f;

    [Header("Optional Bounds")]
    public Transform centrePoint;

    private Vector3 startPosition;
    private Vector3 targetPosition;
    private float waitTimer;
    private float personalTimeOffset;

    void Start()
    {
        startPosition = centrePoint != null ? centrePoint.position : transform.position;
        personalTimeOffset = Random.Range(0f, 100f);

        ChooseNewTarget();
    }

    void Update()
    {
        MoveWild();
    }

    void MoveWild()
    {
        float distance = Vector3.Distance(transform.position, targetPosition);

        if (distance < 1.2f)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
                ChooseNewTarget();

            RotateNaturally();
            return;
        }

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        Vector3 sway =
            transform.right * Mathf.Sin((Time.time + personalTimeOffset) * sideSwaySpeed) * sideSwayAmount
            + Vector3.up * Mathf.Sin((Time.time + personalTimeOffset) * verticalBobSpeed) * verticalBobAmount;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition + sway,
            moveSpeed * Time.deltaTime
        );

        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }

    void RotateNaturally()
    {
        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;

        if (flatForward.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    void ChooseNewTarget()
    {
        Vector2 randomCircle = Random.insideUnitCircle * wanderRadius;

        targetPosition = startPosition + new Vector3(
            randomCircle.x,
            Random.Range(-1f, 1f),
            randomCircle.y
        );

        waitTimer = Random.Range(minTimeAtPoint, maxTimeAtPoint);
    }
}