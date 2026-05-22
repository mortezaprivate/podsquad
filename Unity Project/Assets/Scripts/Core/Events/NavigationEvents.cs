/* Stores navigation line visibility information. */
public struct NavLineVisibilityEvent
{
    // 0 = hidden, 1 = fully visible.
    public float visibility;
}

/* Stores data when a migration segment is entered. */
public struct MigrationSegmentEnteredEvent
{
    // Migration region name.
    public string segmentName;

    // Index of the migration segment.
    public int segmentIndex;
}

/* Stores data when the migration journey is completed. */
public struct MigrationCompleteEvent
{
    // Number of surviving companion whales.
    public int companionsSurvived;

    // Total number of companion whales.
    public int totalCompanions;
}