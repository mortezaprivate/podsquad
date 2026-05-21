using System.Collections.Generic;
using UnityEngine;

/* Manages pod whale formations and disturbance-based behaviour changes. */
public class PodManager : MonoBehaviour
{
    // Singleton instance for global access.
    public static PodManager Instance { get; private set; }

    [Header("Player")]

    // Reference to the player whale transform.
    public Transform playerWhale;

    [Header("Follow Distance")]
    [Tooltip("Closest normal distance behind the player whale.")]

    // Minimum follow distance during calm behaviour.
    public float normalMinFollowDistance = 8f;

    [Tooltip("Furthest normal distance behind the player whale.")]

    // Maximum follow distance during calm behaviour.
    public float normalMaxFollowDistance = 12f;

    [Tooltip("Closest disturbed distance behind the player whale.")]

    // Minimum follow distance during disturbed behaviour.
    public float disturbedMinFollowDistance = 14f;

    [Tooltip("Furthest disturbed distance behind the player whale.")]

    // Maximum follow distance during disturbed behaviour.
    public float disturbedMaxFollowDistance = 22f;

    [Header("Side Spacing")]
    [Tooltip("Minimum side offset from the player whale.")]

    // Minimum horizontal spacing from the player whale.
    public float minSideOffset = 4f;

    [Tooltip("Maximum side offset from the player whale.")]

    // Maximum horizontal spacing from the player whale.
    public float maxSideOffset = 10f;

    [Tooltip("Extra side spacing per row of whales.")]

    // Additional spacing added for whales further back in the formation.
    public float sideSpacingPerRow = 1.5f;

    [Header("Formation Variation")]
    [Tooltip("Extra stable variation added to side spacing.")]

    // Stable random variation added to side spacing.
    public float sideRandomness = 1.2f;

    [Tooltip("Extra stable variation added to follow distance.")]

    // Stable random variation added to follow distance.
    public float distanceRandomness = 1.5f;

    [Tooltip("Keep this small unless you want whales at noticeably different heights.")]

    // Vertical offset variation for pod whales.
    public float verticalSpread = 0.5f;

    [Header("Current State")]

    // Current disturbance level affecting the pod formation.
    [Range(0f, 1f)]
    public float disturbanceLevel = 0f;

    // List of whales currently in the pod.
    private readonly List<NPCWhale> podWhales = new List<NPCWhale>();

    // Stores all active disturbance sources and their intensity values.
    // Example: ship = 0.6, submarine = 0.9.
    private readonly Dictionary<object, float> activeDisturbanceSources = new Dictionary<object, float>();

    /* Sets up the singleton instance. */
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    /* Adds a whale to the pod and updates formation positions. */
    public void RegisterPodWhale(NPCWhale whale)
    {
        if (whale == null)
            return;

        if (!podWhales.Contains(whale))
        {
            podWhales.Add(whale);

            ReassignFollowOffsets();
        }
    }

    /* Removes a whale from the pod and updates formation positions. */
    public void UnregisterPodWhale(NPCWhale whale)
    {
        if (whale == null)
            return;

        if (podWhales.Contains(whale))
        {
            podWhales.Remove(whale);

            ReassignFollowOffsets();
        }
    }

    /* Adds or updates a disturbance source affecting the pod. */
    public void AddDisturbanceSource(object source, float level)
    {
        if (source == null)
            return;

        activeDisturbanceSources[source] = Mathf.Clamp01(level);

        UpdateDisturbanceFromSources();
    }

    /* Removes a disturbance source from the pod. */
    public void RemoveDisturbanceSource(object source)
    {
        if (source == null)
            return;

        if (activeDisturbanceSources.ContainsKey(source))
        {
            activeDisturbanceSources.Remove(source);

            UpdateDisturbanceFromSources();
        }
    }

    /* Directly sets the pod disturbance level. */
    public void SetDisturbanceLevel(float level)
    {
        disturbanceLevel = Mathf.Clamp01(level);

        ReassignFollowOffsets();
    }

    /* Calculates the highest active disturbance level from all sources. */
    private void UpdateDisturbanceFromSources()
    {
        float highestDisturbance = 0f;

        foreach (float sourceLevel in activeDisturbanceSources.Values)
        {
            if (sourceLevel > highestDisturbance)
            {
                highestDisturbance = sourceLevel;
            }
        }

        SetDisturbanceLevel(highestDisturbance);
    }

    /* Reassigns formation offsets for every whale in the pod. */
    private void ReassignFollowOffsets()
    {
        for (int i = 0; i < podWhales.Count; i++)
        {
            NPCWhale whale = podWhales[i];

            if (whale == null)
                continue;

            NPCWhaleFollower follower = whale.GetComponent<NPCWhaleFollower>();

            if (follower == null)
                continue;

            Vector3 offset = GeneratePodOffset(i);

            follower.SetFollowOffset(offset);
        }
    }

    /* Generates a stable formation offset for a whale in the pod. */
    private Vector3 GeneratePodOffset(int index)
    {
        int row = index / 2;

        bool leftSide = index % 2 == 0;

        float sideSign = leftSide ? -1f : 1f;

        // Blend between calm and disturbed follow distances.
        float minDistance = Mathf.Lerp(
            normalMinFollowDistance,
            disturbedMinFollowDistance,
            disturbanceLevel
        );

        float maxDistance = Mathf.Lerp(
            normalMaxFollowDistance,
            disturbedMaxFollowDistance,
            disturbanceLevel
        );

        // Stable random-ish distance per whale.
        // This means the whale does not reshuffle randomly every time disturbance changes.
        float baseFollowDistance = StableRange(index, 10, minDistance, maxDistance);

        float distanceVariation = StableRange(index, 11, -distanceRandomness, distanceRandomness);

        float rowDistanceBoost = row * 2.5f;

        float followDistance = baseFollowDistance
                               + rowDistanceBoost
                               + distanceVariation;

        followDistance = Mathf.Max(2f, followDistance);

        // Stable random-ish side spacing per whale.
        float baseSideOffset = StableRange(index, 20, minSideOffset, maxSideOffset);

        float sideVariation = StableRange(index, 21, -sideRandomness, sideRandomness);

        float sideOffset = baseSideOffset
                           + row * sideSpacingPerRow
                           + sideVariation;

        sideOffset = Mathf.Max(2f, sideOffset);

        // Negative-to-zero only, so pod whales do not go above the player whale.
        float verticalOffset = verticalSpread > 0f
            ? StableRange(index, 30, -verticalSpread, 0f)
            : 0f;

        return new Vector3(
            sideSign * sideOffset,
            verticalOffset,
            -followDistance
        );
    }

    /* Returns a stable random value within a specified range. */
    private float StableRange(int index, int salt, float min, float max)
    {
        float value01 = Stable01(index, salt);

        return Mathf.Lerp(min, max, value01);
    }

    /* Generates a deterministic value between 0 and 1. */
    private float Stable01(int index, int salt)
    {
        // Good enough for stable formation variation without using Random.Range.
        float value = Mathf.Sin((index + 1) * 12.9898f + salt * 78.233f) * 43758.5453f;

        return value - Mathf.Floor(value);
    }
}