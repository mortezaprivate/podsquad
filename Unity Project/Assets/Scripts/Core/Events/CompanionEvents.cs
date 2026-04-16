/// <summary>
/// Published by GameManager when companions join or die.
/// Subscribers: CompanionCountUI, AudioManager, VictoryUI.
/// </summary>

public struct CompanionAddedEvent
{
    public string whaleName;
    public string whaleType;     // "adult", "calf", "rescued"
}

public struct CompanionLostEvent
{
    public string whaleName;
    public string cause;         // "fishing_net", "ship_collision", "submarine"
}
