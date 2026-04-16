using UnityEngine;

/// <summary>
/// Simple follow AI for companion/NPC whales. Follows the player
/// in formation, responds to calls, can be killed by encounters.
/// </summary>
public class NPCWhaleAI : MonoBehaviour
{
    [Header("Identity")]
    public string whaleName = "Companion";
    public string whaleType = "adult";   // "adult", "calf", "rescued"

    [Header("Following")]
    public Transform target;              // player whale
    public Vector3 formationOffset = new Vector3(3f, 0f, -2f);
    public float followSpeed = 2f;
    public float followSmoothing = 3f;

    [Header("State")]
    public bool isAlive = true;

    void Update()
    {
        if (!isAlive || target == null) return;

        // Follow in formation behind the player
        Vector3 desiredPos = target.position +
                             target.rotation * formationOffset;

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPos,
            followSmoothing * Time.deltaTime
        );

        // Face movement direction
        Vector3 dir = (desiredPos - transform.position).normalized;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(dir),
                followSmoothing * Time.deltaTime
            );
    }

    public void Kill(string cause)
    {
        if (!isAlive) return;
        isAlive = false;

        GameManager.Instance?.KillCompanion(whaleName, cause);

        // Simple death: sink and fade (or play animation)
        Destroy(gameObject, 5f);
    }
}
