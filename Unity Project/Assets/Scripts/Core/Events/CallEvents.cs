using UnityEngine;

/// <summary>
/// Published by WhaleCall when the player pings or receives a response.
/// Subscribers: CallIndicatorUI, AudioManager, NPCWhaleAI.
/// </summary>

public struct WhaleCallSentEvent
{
    public Vector3 origin;
    public float range;
    public RegionDefinition region;
}

public struct WhaleCallResponseEvent
{
    public Vector3 origin;
    public string whaleName;

    // Default is false, so existing NPC whale responses still show on compass.
    public bool suppressCompassMarker;
}

public struct CallDistortedEvent
{
    public float distortionLevel; // 0 = clear, 1 = fully masked
    public string source;         // "shipping", "submarine", "seismic"
}
