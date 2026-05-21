/* Stores data published when an encounter is entered. */
public struct EncounterEnteredEvent
{
    public string encounterID;
    public string displayName;
    public string description;
    public string educationalFact;
    public string dataSource;
    public bool isForced;
}

/* Stores data published when an encounter is exited. */
public struct EncounterExitedEvent
{
    public string encounterID;
}

/* Stores data published when an encounter changes phase. */
public struct EncounterPhaseChangedEvent
{
    public string encounterID;
    public EncounterPhase phase;
}

/* Defines the possible phases of an encounter. */
public enum EncounterPhase
{
    Approaching,
    Active,
    Climax,
    Resolving,
    Complete
}