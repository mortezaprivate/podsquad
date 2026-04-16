using UnityEngine;

/// <summary>
/// Data asset for one segment of the migration journey.
/// Create one per act (Assets > Create > PodSquad > Migration Segment).
/// </summary>
[CreateAssetMenu(fileName = "NewSegment", menuName = "PodSquad/Migration Segment")]
public class MigrationSegment : ScriptableObject
{
    public string segmentName;          // "GBR", "Coastal", "OpenOcean", "Antarctic"
    public int segmentIndex;

    [Header("Path")]
    public float startProgress;         // 0.0 to 1.0 on main path
    public float endProgress;

    [Header("Scene")]
    public string sceneName;            // additive scene to load

    [Header("Environment")]
    public Color waterShallowTint;
    public Color waterDeepTint;
    public float fogDensity = 0.03f;
    public float waterTemperature = 25f; // visual reference, drives colour

    [Header("Encounters in this Segment")]
    public EncounterDefinition[] encounters;
}
