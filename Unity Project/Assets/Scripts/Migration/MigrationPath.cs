using UnityEngine;
using System.Collections.Generic;

// Defines the migration route as ordered waypoint transforms that are smoothed into a path.
public class MigrationPath : MonoBehaviour
{
    [Header("Waypoints (ordered children of this object)")]
    public List<Transform> waypoints = new();

    [Header("Debug")]
    public bool drawGizmos = true;
    public Color gizmoColor = Color.cyan;

    // Returns a world position at progress t, where 0 is the start and 1 is the end.
    public Vector3 GetPositionAtProgress(float t)
    {
        if (waypoints.Count == 0) return transform.position;
        if (waypoints.Count == 1) return waypoints[0].position;

        // Clamp t so callers cannot accidentally ask for a point outside the route.
        t = Mathf.Clamp01(t);

        // Convert the 0-1 progress value into a waypoint segment plus a local 0-1 value.
        float totalSegments = waypoints.Count - 1;
        float scaledT = t * totalSegments;
        int segment = Mathf.Min(Mathf.FloorToInt(scaledT), (int)totalSegments - 1);
        float localT = scaledT - segment;

        // Catmull-Rom uses four points so the curve can pass smoothly through p1 and p2.
        Vector3 p0 = waypoints[Mathf.Max(segment - 1, 0)].position;
        Vector3 p1 = waypoints[segment].position;
        Vector3 p2 = waypoints[Mathf.Min(segment + 1, waypoints.Count - 1)].position;
        Vector3 p3 = waypoints[Mathf.Min(segment + 2, waypoints.Count - 1)].position;

        return CatmullRom(p0, p1, p2, p3, localT);
    }

    // Returns the forward direction of the route at progress t.
    public Vector3 GetDirectionAtProgress(float t)
    {
        // Compare two nearby points; the difference between them gives us the direction.
        float delta = 0.001f;
        Vector3 a = GetPositionAtProgress(t - delta);
        Vector3 b = GetPositionAtProgress(t + delta);
        return (b - a).normalized;
    }

    // Finds the closest progress value on the path to a world position.
    public float GetClosestProgress(Vector3 worldPos, int coarseSamples = 100)
    {
        float bestT = 0f;
        float bestDist = float.MaxValue;

        // Coarse pass: sample the whole path cheaply to find the rough closest point.
        for (int i = 0; i <= coarseSamples; i++)
        {
            float t = (float)i / coarseSamples;
            float dist = Vector3.SqrMagnitude(GetPositionAtProgress(t) - worldPos);
            if (dist < bestDist) { bestDist = dist; bestT = t; }
        }

        // Fine pass: only search near the best rough point, which improves accuracy.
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
        // Pre-calculate powers of t because the formula uses them several times.
        float t2 = t * t;
        float t3 = t2 * t;

        // Standard Catmull-Rom spline formula. It gives a smooth curve through the middle points.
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

        // Draw the smoothed path as lots of short straight lines in the Scene view.
        Gizmos.color = gizmoColor;
        Vector3 prev = GetPositionAtProgress(0f);
        for (int i = 1; i <= 100; i++)
        {
            Vector3 next = GetPositionAtProgress(i / 100f);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }

        // Draw waypoint spheres so the editable control points are easy to spot.
        Gizmos.color = Color.yellow;
        foreach (var wp in waypoints)
            if (wp != null) Gizmos.DrawWireSphere(wp.position, 1f);
    }
}
