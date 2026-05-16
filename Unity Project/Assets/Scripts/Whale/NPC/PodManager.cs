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
    [Tooltip("Extra random variation added to side spacing.")]
    public float sideRandomness = 1.2f;

    [Tooltip("Extra random variation added to follow distance.")]
    public float distanceRandomness = 1.5f;

    [Tooltip("Keep this small unless you want whales at noticeably different heights.")]
    public float verticalSpread = 0.5f;

    [Header("Current State")]
    [Range(0f, 1f)]
    public float disturbanceLevel = 0f;

    private readonly List<NPCWhale> podWhales = new List<NPCWhale>();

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

    public void SetDisturbanceLevel(float level)
    {
        disturbanceLevel = Mathf.Clamp01(level);
        ReassignFollowOffsets();
    }

    void ReassignFollowOffsets()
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

    Vector3 GeneratePodOffset(int index)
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

        // This spaces whales further back by row, but also varies each individual whale.
        float rowDistanceBoost = row * 2.5f;
        float followDistance = Random.Range(minDistance, maxDistance)
                               + rowDistanceBoost
                               + Random.Range(-distanceRandomness, distanceRandomness);

        followDistance = Mathf.Max(2f, followDistance);

        // Side offset grows by row so whales don't stack beside each other.
        float sideOffset = Random.Range(minSideOffset, maxSideOffset)
                           + row * sideSpacingPerRow
                           + Random.Range(-sideRandomness, sideRandomness);

        sideOffset = Mathf.Max(2f, sideOffset);

        float verticalOffset = verticalSpread > 0f
            ? Random.Range(-verticalSpread, 0f)
            : 0f;

        return new Vector3(
            sideSign * sideOffset,
            verticalOffset,
            -followDistance
        );
    }
}