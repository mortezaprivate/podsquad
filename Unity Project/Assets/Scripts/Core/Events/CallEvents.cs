/* event structs for whale call mechanics. sending calls, getting responses, and noise distortion */
using UnityEngine;

// fired when the player whale sends out a call ping
public struct WhaleCallSentEvent
{
    public Vector3 origin;
    public float range;
    public RegionDefinition region;
}

// fired when another whale responds to the player's call
public struct WhaleCallResponseEvent
{
    public Vector3 origin;
    public string whaleName;

    // when true, skips drawing a compass marker for this response
    public bool suppressCompassMarker;
}

// fired when environmental noise messes with the whale's call clarity
public struct CallDistortedEvent
{
    public float distortionLevel; // 0 = crystal clear, 1 = completely drowned out
    public string source;         // what's causing it — "shipping", "submarine", "seismic"
}
