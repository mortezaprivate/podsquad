using System.Collections.Generic;
using UnityEngine;

public class PodManager : MonoBehaviour
{
    public static PodManager Instance { get; private set; }

    [Header("Player")]
    public Transform playerWhale;

    [Header("Follow Radius")]
    public float normalFollowRadius = 6f;
    public float disturbedFollowRadius = 14f;

    [Header("Current State")]
    [Range(0f, 1f)]
    public float disturbanceLevel = 0f;

    [Header("Formation")]
    [Tooltip("Keep this 0 if you do not want pod whales assigned different heights.")]
    public float verticalSpread = 0f;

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

    public float GetCurrentFollowRadius()
    {
        return Mathf.Lerp(normalFollowRadius, disturbedFollowRadius, disturbanceLevel);
    }

    void ReassignFollowOffsets()
    {
        float radius = GetCurrentFollowRadius();

        for (int i = 0; i < podWhales.Count; i++)
        {
            NPCWhale whale = podWhales[i];

            if (whale == null)
                continue;

            NPCWhaleFollower follower = whale.GetComponent<NPCWhaleFollower>();

            if (follower == null)
                continue;

            int row = i / 2;
            bool leftSide = i % 2 == 0;

            float side = leftSide ? -1f : 1f;

            float sideOffset = side * radius * (0.7f + row * 0.15f);
            float verticalOffset = verticalSpread > 0f
                ? Random.Range(-verticalSpread, verticalSpread)
                : 0f;

            float backOffset = -radius * (1.0f + row * 0.7f);

            Vector3 offset = new Vector3(
                sideOffset,
                verticalOffset,
                backOffset
            );

            follower.SetFollowOffset(offset);
        }
    }
}