using UnityEngine;

/// <summary>
/// A single effect that an encounter applies to the player whale
/// while the encounter is active. Stacked in EncounterDefinition.effects[].
/// </summary>
[System.Serializable]
public struct EncounterEffect
{
    public EffectType type;
    public float magnitude;

    [Tooltip("0 = affects player anywhere in the zone. >0 = falls off with distance.")]
    public float radius;
}

public enum EffectType
{
    OxygenDrain,            // increases oxygen drain rate by magnitude
    SpeedReduction,         // multiplies speed by (1 - magnitude)
    CallDistortion,         // sets distortion level to magnitude (0-1)
    PreventSurfacing,       // blocks surfacing while in radius
    NavigationDisrupt,      // fades nav line by magnitude (0-1)
    InstantDamage,          // deals magnitude hearts of damage on entry
    PeriodicStun,           // stuns every magnitude seconds (oil/gas seismic)
    ProximityDamage         // damage scales with closeness (submarine)
}
