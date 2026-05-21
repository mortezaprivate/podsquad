using UnityEngine;

/* Builds a curved line-renderer net visual that drapes over a whale. */
public class DrapedNetVisual : MonoBehaviour
{
    [Header("Net Size")]

    // Overall width of the net.
    public float width = 7f;

    // Overall length of the net.
    public float length = 10f;

    [Header("Curve / Draping")]

    // Height of the centre arch over the whale.
    public float archHeight = 1.2f;

    // Amount of sag toward the front and back edges.
    public float sagAmount = 0.8f;

    // Amount the sides droop down.
    public float sideDropAmount = 1.4f;

    [Header("Grid")]

    // Number of lines running along the net length.
    public int lengthLineCount = 7;

    // Number of lines running across the net width.
    public int widthLineCount = 9;

    // Number of points used per line.
    public int pointsPerLine = 16;

    [Header("Irregularity")]

    // Random wobble applied across the net.
    public float wobbleAmount = 0.25f;

    // Stronger random wobble applied near the edges.
    public float edgeWobbleAmount = 0.45f;

    [Header("Appearance")]

    // Material used by the line renderers.
    public Material lineMaterial;

    // Colour of the net lines.
    public Color lineColor = new Color(0.12f, 0.14f, 0.13f, 0.85f);

    // Width of the net lines.
    public float lineWidth = 0.055f;

    [Header("Build")]

    // Whether the net should rebuild automatically on start.
    public bool rebuildOnStart = true;

    /* Builds the net when the scene starts if enabled. */
    void Start()
    {
        if (rebuildOnStart)
            BuildNet();
    }

    [ContextMenu("Build Draped Net")]
    /* Rebuilds the full draped net visual. */
    public void BuildNet()
    {
        ClearChildren();

        BuildLengthLines();
        BuildWidthLines();
    }

    /* Builds all lines running along the net length. */
    void BuildLengthLines()
    {
        for (int i = 0; i < lengthLineCount; i++)
        {
            // Evenly space the line across the net width.
            float x01 = lengthLineCount == 1 ? 0.5f : i / (float)(lengthLineCount - 1);
            float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, x01);

            CreateCurvedLine($"LengthLine_{i}", true, x);
        }
    }

    /* Builds all lines running across the net width. */
    void BuildWidthLines()
    {
        for (int i = 0; i < widthLineCount; i++)
        {
            // Evenly space the line across the net length.
            float z01 = widthLineCount == 1 ? 0.5f : i / (float)(widthLineCount - 1);
            float z = Mathf.Lerp(-length * 0.5f, length * 0.5f, z01);

            CreateCurvedLine($"WidthLine_{i}", false, z);
        }
    }

    /* Creates a single curved net line using a LineRenderer. */
    void CreateCurvedLine(string lineName, bool alongLength, float fixedValue)
    {
        GameObject go = new GameObject(lineName);

        go.transform.SetParent(transform, false);

        LineRenderer lr = go.AddComponent<LineRenderer>();

        ConfigureLineRenderer(lr);

        lr.positionCount = pointsPerLine;

        for (int p = 0; p < pointsPerLine; p++)
        {
            // Normalised position along the line.
            float t = pointsPerLine == 1 ? 0.5f : p / (float)(pointsPerLine - 1);

            Vector3 point;

            if (alongLength)
            {
                float z = Mathf.Lerp(-length * 0.5f, length * 0.5f, t);

                point = GetDrapedPoint(fixedValue, z);
            }
            else
            {
                float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, t);

                point = GetDrapedPoint(x, fixedValue);
            }

            lr.SetPosition(p, point);
        }
    }

    /* Calculates a curved and imperfect local-space point on the net. */
    Vector3 GetDrapedPoint(float x, float z)
    {
        float x01 = Mathf.InverseLerp(-width * 0.5f, width * 0.5f, x);
        float z01 = Mathf.InverseLerp(-length * 0.5f, length * 0.5f, z);

        // Calculate how close the point is to the side edges.
        float sideDistance = Mathf.Abs(x01 - 0.5f) * 2f;

        // Make the centre higher to sit over the whale's body.
        float arch = Mathf.Cos((x01 - 0.5f) * Mathf.PI) * archHeight;

        // Drop the side edges down to create a blanket-like shape.
        float sideDrop = sideDistance * sideDistance * sideDropAmount;

        // Add subtle sag toward the front and back edges.
        float endDistance = Mathf.Abs(z01 - 0.5f) * 2f;
        float endSag = endDistance * endDistance * sagAmount * 0.35f;

        float y = arch - sideDrop - endSag;

        // Increase wobble near edges so the net looks less uniform.
        float wobbleStrength = Mathf.Lerp(wobbleAmount, edgeWobbleAmount, sideDistance);

        Vector3 wobble = new Vector3(
            Random.Range(-wobbleStrength, wobbleStrength),
            Random.Range(-wobbleStrength * 0.45f, wobbleStrength * 0.45f),
            Random.Range(-wobbleStrength, wobbleStrength)
        );

        return new Vector3(x, y, z) + wobble;
    }

    /* Configures the visual settings for a LineRenderer. */
    void ConfigureLineRenderer(LineRenderer lr)
    {
        lr.useWorldSpace = false;
        lr.widthMultiplier = lineWidth;
        lr.numCapVertices = 3;
        lr.numCornerVertices = 3;

        // Use assigned material or create a fallback sprite material.
        if (lineMaterial != null)
        {
            lr.material = lineMaterial;
        }
        else
        {
            lr.material = new Material(Shader.Find("Sprites/Default"));
        }

        lr.startColor = lineColor;
        lr.endColor = lineColor;
    }

    /* Removes all previously generated net line objects. */
    void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            // Use runtime-safe or editor-safe destruction depending on play mode.
            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
    }
}