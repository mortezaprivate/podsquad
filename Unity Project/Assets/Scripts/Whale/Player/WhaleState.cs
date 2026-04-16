using System;
using UnityEngine;

public enum WhaleStateType
{
    Swimming,
    Diving,
    Surfacing,
    Resting,
    Entangled,
    Stunned,
    Dead
}

/// <summary>
/// Simple state machine for the player whale. Encounters set states
/// (Entangled, Stunned), which modify movement and animation.
/// </summary>
public class WhaleState : MonoBehaviour
{
    public WhaleStateType currentState = WhaleStateType.Swimming;

    [Header("Entanglement")]
    public float entangleEscapeTime = 3f;   // seconds of mashing to escape
    float entangleProgress;

    [Header("Stun")]
    public float stunDuration = 1.5f;
    float stunTimer;

    // C# events
    public event Action<WhaleStateType> OnStateChanged;

    WhaleInput input;

    void Start()
    {
        input = GetComponent<WhaleInput>();
    }

    void Update()
    {
        switch (currentState)
        {
            case WhaleStateType.Entangled:
                UpdateEntangled();
                break;
            case WhaleStateType.Stunned:
                UpdateStunned();
                break;
        }
    }

    public void SetState(WhaleStateType newState)
    {
        if (currentState == newState) return;
        currentState = newState;
        OnStateChanged?.Invoke(newState);

        if (newState == WhaleStateType.Entangled)
            entangleProgress = 0f;

        if (newState == WhaleStateType.Stunned)
            stunTimer = stunDuration;

        // Lock/unlock movement
        var movement = GetComponent<WhaleMovement>();
        if (movement != null)
            movement.movementLocked = (newState == WhaleStateType.Entangled ||
                                        newState == WhaleStateType.Stunned ||
                                        newState == WhaleStateType.Dead);
    }

    void UpdateEntangled()
    {
        // Mash move keys to escape
        if (input != null && (Mathf.Abs(input.moveInput) > 0.1f || Mathf.Abs(input.turnInput) > 0.1f))
            entangleProgress += Time.deltaTime;

        if (entangleProgress >= entangleEscapeTime)
            SetState(WhaleStateType.Swimming);
    }

    void UpdateStunned()
    {
        stunTimer -= Time.deltaTime;
        if (stunTimer <= 0f)
            SetState(WhaleStateType.Swimming);
    }

    public bool CanMove()
    {
        return currentState == WhaleStateType.Swimming ||
               currentState == WhaleStateType.Diving ||
               currentState == WhaleStateType.Surfacing ||
               currentState == WhaleStateType.Resting;
    }
}
