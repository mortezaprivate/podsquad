using UnityEngine;

/// <summary>
/// Published by WhaleCall when the player pings or receives a response.
/// Subscribers: CallIndicatorUI, AudioManager, NPCWhaleAI.
/// </summary>

public struct WhaleCallSentEvent
{
    public Vector3 origin;
    public float range;
    /// <summary>Environment quality at the moment the call was fired.</summary>
    public EnvironmentQuality quality;
}

public struct WhaleCallResponseEvent
{
    public Vector3 origin;
    public string whaleName;
}

public struct CallDistortedEvent
{
    public float distortionLevel; // 0 = clear, 1 = fully masked
    public string source;         // "shipping", "submarine", "seismic"
}
