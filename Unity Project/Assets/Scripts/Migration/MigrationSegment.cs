using UnityEngine;

// ScriptableObject data for one section of the migration journey.
[CreateAssetMenu(fileName = "NewSegment", menuName = "PodSquad/Migration Segment")]
public class MigrationSegment : ScriptableObject
{
    // Human-readable name used by managers and UI.
    public string segmentName;          // "GBR", "Coastal", "OpenOcean", "Antarctic"

    // Numeric order in the migration path.
    public int segmentIndex;

    [Header("Path")]
    // These values describe where this segment begins and ends along the 0-1 path.
    public float startProgress;         // 0.0 to 1.0 on main path
    public float endProgress;

    [Header("Scene")]
    // Optional additive scene that loads while this segment is active.
    public string sceneName;            // additive scene to load

    [Header("Environment")]
    // Water and fog settings the segment can use to shift the ocean mood.
    public Color waterShallowTint;
    public Color waterDeepTint;
    public float fogDensity = 0.03f;
    public float waterTemperature = 25f; // visual reference, drives colour

    [Header("Encounters in this Segment")]
    // Encounter data that belongs to this part of the journey.
    public EncounterDefinition[] encounters;
}
