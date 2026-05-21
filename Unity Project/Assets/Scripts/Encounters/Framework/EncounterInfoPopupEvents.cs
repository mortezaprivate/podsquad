using System.Collections.Generic;

// Helper API for code-driven encounters that want to show the shared info popup.
public static class EncounterInfoPopupEvents
{
    // Tracks how many things are currently showing the same encounter popup.
    static readonly Dictionary<string, int> activeCounts = new();

    // Show a popup and remember that this encounter is now active.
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

        // Multiple colliders can ask for the same popup, so we count them.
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

        // Refresh only makes sense if this popup is already being shown.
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

        // Decrease the active count; only publish hide when the last source leaves.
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
        // The UI listens for this event and handles the actual drawing.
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
