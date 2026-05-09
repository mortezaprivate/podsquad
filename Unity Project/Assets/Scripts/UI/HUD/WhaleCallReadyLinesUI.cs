using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class WhaleCallReadyLinesUI : MaskableGraphic
{
    [Header("Arc Shape")]
    [SerializeField] private int lineCount = 3;
    [SerializeField] private float startRadius = 14f;
    [SerializeField] private float radiusSpacing = 12f;
    [SerializeField] private float thickness = 4f;

    [Header("Arc Angle")]
    [SerializeField] private float arcDegrees = 80f;
    [SerializeField] private int segmentsPerArc = 18;

    [Header("Direction")]
    [Tooltip("0 = right, 90 = up, 180 = left, -90 = down")]
    [SerializeField] private float directionDegrees = 0f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        float halfArc = arcDegrees * 0.5f;

        for (int lineIndex = 0; lineIndex < lineCount; lineIndex++)
        {
            float radius = startRadius + lineIndex * radiusSpacing;
            DrawArc(vh, radius, thickness, directionDegrees - halfArc, directionDegrees + halfArc);
        }
    }

    private void DrawArc(VertexHelper vh, float radius, float lineThickness, float startAngle, float endAngle)
    {
        int startVertexIndex = vh.currentVertCount;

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

        for (int i = 0; i < segmentsPerArc; i++)
        {
            int index = startVertexIndex + i * 2;

            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index + 1, index + 3, index + 2);
        }
    }

#if UNITY_EDITOR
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