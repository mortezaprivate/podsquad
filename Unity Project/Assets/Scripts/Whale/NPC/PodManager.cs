using System.Collections.Generic;
using UnityEngine;

public class PodManager : MonoBehaviour
{
    public static PodManager Instance { get; private set; }

    [Header("Player")]
    public Transform playerWhale;

    [Header("Follow Distance")]
    [Tooltip("Closest normal distance behind the player whale.")]
    public float normalMinFollowDistance = 8f;

    [Tooltip("Furthest normal distance behind the player whale.")]
    public float normalMaxFollowDistance = 12f;

    [Tooltip("Closest disturbed distance behind the player whale.")]
    public float disturbedMinFollowDistance = 14f;

    [Tooltip("Furthest disturbed distance behind the player whale.")]
    public float disturbedMaxFollowDistance = 22f;

    [Header("Side Spacing")]
    [Tooltip("Minimum side offset from the player whale.")]
    public float minSideOffset = 4f;

    [Tooltip("Maximum side offset from the player whale.")]
    public float maxSideOffset = 10f;

    [Tooltip("Extra side spacing per row of whales.")]
    public float sideSpacingPerRow = 1.5f;

    [Header("Formation Variation")]
    [Tooltip("Extra stable variation added to side spacing.")]
    public float sideRandomness = 1.2f;

    [Tooltip("Extra stable variation added to follow distance.")]
    public float distanceRandomness = 1.5f;

    [Tooltip("Keep this small unless you want whales at noticeably different heights.")]
    public float verticalSpread = 0.5f;

    [Header("Current State")]
    [Range(0f, 1f)]
    public float disturbanceLevel = 0f;

    private readonly List<NPCWhale> podWhales = new List<NPCWhale>();

    // Each active encounter/source stores its fixed disturbance value here.
    // Example: ship = 0.6, submarine = 0.9.
    private readonly Dictionary<object, float> activeDisturbanceSources = new Dictionary<object, float>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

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

    public void AddDisturbanceSource(object source, float level)
    {
        if (source == null)
            return;

        activeDisturbanceSources[source] = Mathf.Clamp01(level);
        UpdateDisturbanceFromSources();
    }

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

    public void SetDisturbanceLevel(float level)
    {
        disturbanceLevel = Mathf.Clamp01(level);
        ReassignFollowOffsets();
    }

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

    private Vector3 GeneratePodOffset(int index)
    {
        int row = index / 2;
        bool leftSide = index % 2 == 0;
        float sideSign = leftSide ? -1f : 1f;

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

    private float StableRange(int index, int salt, float min, float max)
    {
        float value01 = Stable01(index, salt);
        return Mathf.Lerp(min, max, value01);
    }

    private float Stable01(int index, int salt)
    {
        // Deterministic value between 0 and 1.
        // Good enough for stable formation variation without using Random.Range.
        float value = Mathf.Sin((index + 1) * 12.9898f + salt * 78.233f) * 43758.5453f;
        return value - Mathf.Floor(value);
    }
}