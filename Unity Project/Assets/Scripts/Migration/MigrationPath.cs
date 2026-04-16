using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Defines the migration corridor as an ordered list of waypoints.
/// Place empty GameObjects in the scene as children of this object.
/// The spline interpolates between them.
///
/// Usage:
///   var pos = migrationPath.GetPositionAtProgress(0.5f); // halfway point
///   var dir = migrationPath.GetDirectionAtProgress(0.5f);
/// </summary>
public class MigrationPath : MonoBehaviour
{
    [Header("Waypoints (ordered children of this object)")]
    public List<Transform> waypoints = new();

    [Header("Debug")]
    public bool drawGizmos = true;
    public Color gizmoColor = Color.cyan;

    /// <summary>
    /// Returns world position at progress t (0 = start, 1 = end).
    /// Uses Catmull-Rom interpolation between waypoints.
    /// </summary>
    public Vector3 GetPositionAtProgress(float t)
    {
        if (waypoints.Count == 0) return transform.position;
        if (waypoints.Count == 1) return waypoints[0].position;

        t = Mathf.Clamp01(t);
        float totalSegments = waypoints.Count - 1;
        float scaledT = t * totalSegments;
        int segment = Mathf.Min(Mathf.FloorToInt(scaledT), (int)totalSegments - 1);
        float localT = scaledT - segment;

        // Catmull-Rom control points
        Vector3 p0 = waypoints[Mathf.Max(segment - 1, 0)].position;
        Vector3 p1 = waypoints[segment].position;
        Vector3 p2 = waypoints[Mathf.Min(segment + 1, waypoints.Count - 1)].position;
        Vector3 p3 = waypoints[Mathf.Min(segment + 2, waypoints.Count - 1)].position;

        return CatmullRom(p0, p1, p2, p3, localT);
    }

    /// <summary>
    /// Returns forward direction at progress t.
    /// </summary>
    public Vector3 GetDirectionAtProgress(float t)
    {
        float delta = 0.001f;
        Vector3 a = GetPositionAtProgress(t - delta);
        Vector3 b = GetPositionAtProgress(t + delta);
        return (b - a).normalized;
    }

    /// <summary>
    /// Finds the closest progress value (0-1) to a world position.
    /// Uses a coarse-then-fine search.
    /// </summary>
    public float GetClosestProgress(Vector3 worldPos, int coarseSamples = 100)
    {
        float bestT = 0f;
        float bestDist = float.MaxValue;

        // Coarse pass
        for (int i = 0; i <= coarseSamples; i++)
        {
            float t = (float)i / coarseSamples;
            float dist = Vector3.SqrMagnitude(GetPositionAtProgress(t) - worldPos);
            if (dist < bestDist) { bestDist = dist; bestT = t; }
        }

        // Fine pass around best
        float range = 1f / coarseSamples;
        for (int i = 0; i <= 20; i++)
        {
            float t = bestT - range + (range * 2f * i / 20f);
            t = Mathf.Clamp01(t);
            float dist = Vector3.SqrMagnitude(GetPositionAtProgress(t) - worldPos);
            if (dist < bestDist) { bestDist = dist; bestT = t; }
        }

        return bestT;
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            2f * p1 +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    void OnDrawGizmos()
    {
        if (!drawGizmos || waypoints.Count < 2) return;

        Gizmos.color = gizmoColor;
        Vector3 prev = GetPositionAtProgress(0f);
        for (int i = 1; i <= 100; i++)
        {
            Vector3 next = GetPositionAtProgress(i / 100f);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }

        // Draw waypoint spheres
        Gizmos.color = Color.yellow;
        foreach (var wp in waypoints)
            if (wp != null) Gizmos.DrawWireSphere(wp.position, 1f);
    }
}
