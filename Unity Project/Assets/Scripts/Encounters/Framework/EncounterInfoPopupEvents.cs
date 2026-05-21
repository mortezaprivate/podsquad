using System.Collections.Generic;

public static class EncounterInfoPopupEvents
{
    static readonly Dictionary<string, int> activeCounts = new();

    public static void Show(
        string encounterID,
        string displayName,
        string description,
        string educationalFact,
        string dataSource = "",
        bool isForced = false)
    {
        if (string.IsNullOrWhiteSpace(encounterID))
            encounterID = displayName;

        activeCounts.TryGetValue(encounterID, out int count);
        activeCounts[encounterID] = count + 1;

        PublishShow(encounterID, displayName, description, educationalFact, dataSource, isForced);
    }

    public static void Refresh(
        string encounterID,
        string displayName,
        string description,
        string educationalFact,
        string dataSource = "",
        bool isForced = false)
    {
        if (string.IsNullOrWhiteSpace(encounterID))
            encounterID = displayName;

        if (!activeCounts.ContainsKey(encounterID))
            return;

        PublishShow(encounterID, displayName, description, educationalFact, dataSource, isForced);
    }

    public static void Hide(string encounterID)
    {
        if (string.IsNullOrWhiteSpace(encounterID))
            return;

        if (!activeCounts.TryGetValue(encounterID, out int count))
            return;

        count--;
        if (count > 0)
        {
            activeCounts[encounterID] = count;
            return;
        }

        activeCounts.Remove(encounterID);

        EventBus.Publish(new EncounterExitedEvent
        {
            encounterID = encounterID
        });
    }

    static void PublishShow(
        string encounterID,
        string displayName,
        string description,
        string educationalFact,
        string dataSource,
        bool isForced)
    {
        EventBus.Publish(new EncounterEnteredEvent
        {
            encounterID = encounterID,
            displayName = displayName,
            description = description,
            educationalFact = educationalFact,
            dataSource = dataSource,
            isForced = isForced
        });
    }
}
