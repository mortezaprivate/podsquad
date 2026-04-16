/// <summary>
/// Published by encounters and MigrationManager.
/// Subscribers: NavigationLine, MigrationProgressUI.
/// </summary>

public struct NavLineVisibilityEvent
{
    public float visibility;     // 0 = hidden, 1 = full
}

public struct MigrationSegmentEnteredEvent
{
    public string segmentName;   // "GBR", "Coastal", "OpenOcean", "Antarctic"
    public int segmentIndex;
}

public struct MigrationCompleteEvent
{
    public int companionsSurvived;
    public int totalCompanions;
}
