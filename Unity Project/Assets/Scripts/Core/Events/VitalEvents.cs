/// <summary>
/// Published when oxygen or health changes.
/// Subscribers: HUD, audio, and screen effect feedback.
/// </summary>

public struct OxygenChangedEvent
{
    public float oxygen;
    public float maxOxygen;
}

public struct HealthChangedEvent
{
    public float health;
    public float maxHealth;
}

public struct WhaleKilledEvent
{
    public string cause;
}

public struct SurfacedEvent { }

public struct SubmergedEvent { }
