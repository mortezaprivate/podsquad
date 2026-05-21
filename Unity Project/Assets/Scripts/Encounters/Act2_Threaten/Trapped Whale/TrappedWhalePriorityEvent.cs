using UnityEngine;

/* Stores priority event data for a trapped whale encounter. */
public struct TrappedWhalePriorityEvent
{
    // Whether the trapped whale priority event is active.
    public bool active;

    // Reference to the trapped whale encounter.
    public TrappedWhaleEncounter trappedWhale;
}