/// <summary>
/// Published by EncounterTriggerZone / EncounterManager.
/// Subscribers: UIManager (fact cards, threat indicators), AudioManager, NavigationLine.
/// </summary>

public struct EncounterEnteredEvent
{
    public string encounterID;
    public string displayName;
    public string description;
    public string educationalFact;
    public string dataSource;
    public bool isForced;
}

public struct EncounterExitedEvent
{
    public string encounterID;
}

public struct EncounterPhaseChangedEvent
{
    public string encounterID;
    public EncounterPhase phase;
}

public enum EncounterPhase
{
    Approaching,
    Active,
    Climax,
    Resolving,
    Complete
}
