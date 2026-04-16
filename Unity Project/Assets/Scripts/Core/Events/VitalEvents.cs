/// <summary>
/// Published by WhaleVitals when oxygen or health changes.
/// Subscribers: OxygenBarUI, HealthHeartsUI, AudioManager, HealthVignette.
/// </summary>

public struct OxygenChangedEvent
{
    public float oxygen;
    public float maxOxygen;
}

public struct HealthChangedEvent
{
    public int health;
    public int maxHealth;
}

public struct WhaleKilledEvent
{
    public string cause;
}

public struct SurfacedEvent { }

public struct SubmergedEvent { }
