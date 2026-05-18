using System.Collections;
using UnityEngine;

public class WhaleReactionController : MonoBehaviour
{
    public float reactionAngle = 35f;
    public float reactionSpeed = 3f;
    
    private bool reacting = false;
    private Coroutine reactionRoutine;
    private WhaleMovement movement;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        movement = GetComponent<WhaleMovement>();
        
    }

    public void StartContinuousReaction()
    {
        if (reacting) return;

        reacting = true;

        // Lock movement
        if (movement != null)
            movement.rotationLocked = true;

        reactionRoutine = StartCoroutine(ReactionLoop());
    }

    public void StopContinuousReaction()
    {
        if (!reacting) return;

        reacting = false;

        if (reactionRoutine != null)
        {
            StopCoroutine(reactionRoutine);
            reactionRoutine = null;
        }

        // reset rotation to normal
        transform.rotation = Quaternion.Euler(
                transform.eulerAngles.x,
                transform.eulerAngles.y,
                0f
        );

        // Unlock movement
        if (movement != null)
            movement.rotationLocked = false;
    }

    void OnDisable()
    {
        StopContinuousReaction();
    }

    void OnDestroy()
    {
        StopContinuousReaction();
    }
    IEnumerator ReactionLoop()
    {
        while (reacting)
        {
            // Rotate right
            yield return RotateToAngle(reactionAngle);

            // Back to Center
            yield return RotateToAngle(0f);

            // Rotate left
            yield return RotateToAngle(-reactionAngle);

            // Back to center
            yield return RotateToAngle(0f);
        }
    }

    IEnumerator RotateToAngle(float targetZ)
    {
        Quaternion startRot = transform.rotation;
        Quaternion endRot = Quaternion.Euler(
            transform.eulerAngles.x,
            transform.eulerAngles.y,
            targetZ
        );

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * reactionSpeed;
            transform.rotation = Quaternion.Slerp(startRot, endRot, t);
            yield return null;
        }
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
