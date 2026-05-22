using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
/* Draws curved whale call ready lines as a custom UI graphic. */
public class WhaleCallReadyLinesUI : MaskableGraphic
{
    [Header("Arc Shape")]

    // Number of curved lines to draw.
    [SerializeField] private int lineCount = 3;

    // Radius of the first arc line.
    [SerializeField] private float startRadius = 14f;

    // Spacing between each arc line.
    [SerializeField] private float radiusSpacing = 12f;

    // Thickness of each arc line.
    [SerializeField] private float thickness = 4f;

    [Header("Arc Angle")]

    // Total angle covered by each arc.
    [SerializeField] private float arcDegrees = 80f;

    // Number of segments used to draw each arc.
    [SerializeField] private int segmentsPerArc = 18;

    [Header("Direction")]
    [Tooltip("0 = right, 90 = up, 180 = left, -90 = down")]

    // Direction the arcs face.
    [SerializeField] private float directionDegrees = 0f;

    /* Builds the ready-line mesh whenever the UI graphic is redrawn. */
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        float halfArc = arcDegrees * 0.5f;

        // Draw each arc line at increasing radii.
        for (int lineIndex = 0; lineIndex < lineCount; lineIndex++)
        {
            float radius = startRadius + lineIndex * radiusSpacing;

            DrawArc(vh, radius, thickness, directionDegrees - halfArc, directionDegrees + halfArc);
        }
    }

    /* Draws a single thick arc into the UI mesh. */
    private void DrawArc(VertexHelper vh, float radius, float lineThickness, float startAngle, float endAngle)
    {
        int startVertexIndex = vh.currentVertCount;

        // Create pairs of inner and outer vertices along the arc.
        for (int i = 0; i <= segmentsPerArc; i++)
        {
            float t = i / (float)segmentsPerArc;
            float angle = Mathf.Lerp(startAngle, endAngle, t) * Mathf.Deg2Rad;

            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            Vector2 innerPoint = direction * (radius - lineThickness * 0.5f);
            Vector2 outerPoint = direction * (radius + lineThickness * 0.5f);

            vh.AddVert(innerPoint, color, Vector2.zero);
            vh.AddVert(outerPoint, color, Vector2.zero);
        }

        // Connect vertex pairs into quads using triangles.
        for (int i = 0; i < segmentsPerArc; i++)
        {
            int index = startVertexIndex + i * 2;

            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index + 1, index + 3, index + 2);
        }
    }

#if UNITY_EDITOR
    /* Keeps inspector values valid and refreshes the mesh in the editor. */
    protected override void OnValidate()
    {
        base.OnValidate();

        lineCount = Mathf.Max(1, lineCount);
        startRadius = Mathf.Max(1f, startRadius);
        radiusSpacing = Mathf.Max(1f, radiusSpacing);
        thickness = Mathf.Max(0.5f, thickness);
        segmentsPerArc = Mathf.Max(3, segmentsPerArc);

        SetVerticesDirty();
    }
#endif
}