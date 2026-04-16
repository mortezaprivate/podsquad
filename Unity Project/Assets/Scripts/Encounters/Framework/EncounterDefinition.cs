using UnityEngine;

/// <summary>
/// Data asset for a single encounter. Create one per encounter type
/// (Assets > Create > PodSquad > Encounter Definition).
/// Drop into an EncounterTriggerZone in the scene.
/// </summary>
[CreateAssetMenu(fileName = "NewEncounter", menuName = "PodSquad/Encounter Definition")]
public class EncounterDefinition : ScriptableObject
{
    [Header("Identity")]
    public string encounterID;
    public string displayName;
    [TextArea(2, 4)]
    public string description;

    [Header("Type")]
    public EncounterType encounterType;
    public bool isForced = true;       // false = optional detour

    [Header("Effects (applied while encounter is active)")]
    public EncounterEffect[] effects;

    [Header("Timing")]
    public float duration = 0f;         // 0 = until player leaves zone

    [Header("Prefab")]
    public GameObject encounterPrefab;  // instantiated on activation

    [Header("Audio")]
    public AudioClip ambientAudio;
    public AudioClip approachCue;       // heard before entering (whale call, horn, etc.)

    [Header("Educational Content")]
    [TextArea(3, 8)]
    public string educationalFact;
    public string dataSource;           // URL or citation
    public Sprite factImage;            // optional image for fact card

    [Header("Navigation")]
    public bool blocksNavLine = false;
    public float navLineFadeRadius = 30f;

    [Header("Companion Impact")]
    public bool canKillCompanion = false;
    public string companionDeathCause;  // shown in companion lost event
}

public enum EncounterType
{
    StoryBeat,      // 1.0 Meet Pod, 1.1 Breeding, 3.4 Arrival
    Observation,    // 1.2 Whale Watchers
    Threat,         // 2.1 Fishing, 2.2 Rubbish, 2.3 Shipping, 3.2 Oil, 3.3 Submarine
    Rescue          // 3.1 Rescue Whale
}
