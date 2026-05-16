using UnityEngine;

public class DrapedNetVisual : MonoBehaviour
{
    [Header("Net Size")]
    public float width = 7f;
    public float length = 10f;

    [Header("Curve / Draping")]
    public float archHeight = 1.2f;
    public float sagAmount = 0.8f;
    public float sideDropAmount = 1.4f;

    [Header("Grid")]
    public int lengthLineCount = 7;
    public int widthLineCount = 9;
    public int pointsPerLine = 16;

    [Header("Irregularity")]
    public float wobbleAmount = 0.25f;
    public float edgeWobbleAmount = 0.45f;

    [Header("Appearance")]
    public Material lineMaterial;
    public Color lineColor = new Color(0.12f, 0.14f, 0.13f, 0.85f);
    public float lineWidth = 0.055f;

    [Header("Build")]
    public bool rebuildOnStart = true;

    void Start()
    {
        if (rebuildOnStart)
            BuildNet();
    }

    [ContextMenu("Build Draped Net")]
    public void BuildNet()
    {
        ClearChildren();

        BuildLengthLines();
        BuildWidthLines();
    }

    void BuildLengthLines()
    {
        for (int i = 0; i < lengthLineCount; i++)
        {
            float x01 = lengthLineCount == 1 ? 0.5f : i / (float)(lengthLineCount - 1);
            float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, x01);

            CreateCurvedLine($"LengthLine_{i}", true, x);
        }
    }

    void BuildWidthLines()
    {
        for (int i = 0; i < widthLineCount; i++)
        {
            float z01 = widthLineCount == 1 ? 0.5f : i / (float)(widthLineCount - 1);
            float z = Mathf.Lerp(-length * 0.5f, length * 0.5f, z01);

            CreateCurvedLine($"WidthLine_{i}", false, z);
        }
    }

    void CreateCurvedLine(string lineName, bool alongLength, float fixedValue)
    {
        GameObject go = new GameObject(lineName);
        go.transform.SetParent(transform, false);

        LineRenderer lr = go.AddComponent<LineRenderer>();
        ConfigureLineRenderer(lr);

        lr.positionCount = pointsPerLine;

        for (int p = 0; p < pointsPerLine; p++)
        {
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

    Vector3 GetDrapedPoint(float x, float z)
    {
        float x01 = Mathf.InverseLerp(-width * 0.5f, width * 0.5f, x);
        float z01 = Mathf.InverseLerp(-length * 0.5f, length * 0.5f, z);

        // 0 at centre, 1 near left/right edges.
        float sideDistance = Mathf.Abs(x01 - 0.5f) * 2f;

        // Top of the whale/back arch is highest in the centre.
        float arch = Mathf.Cos((x01 - 0.5f) * Mathf.PI) * archHeight;

        // Edges droop down like a blanket.
        float sideDrop = sideDistance * sideDistance * sideDropAmount;

        // The front/back can sag slightly too, so it does not look flat.
        float endDistance = Mathf.Abs(z01 - 0.5f) * 2f;
        float endSag = endDistance * endDistance * sagAmount * 0.35f;

        float y = arch - sideDrop - endSag;

        // Make the net imperfect, especially around edges.
        float wobbleStrength = Mathf.Lerp(wobbleAmount, edgeWobbleAmount, sideDistance);

        Vector3 wobble = new Vector3(
            Random.Range(-wobbleStrength, wobbleStrength),
            Random.Range(-wobbleStrength * 0.45f, wobbleStrength * 0.45f),
            Random.Range(-wobbleStrength, wobbleStrength)
        );

        return new Vector3(x, y, z) + wobble;
    }

    void ConfigureLineRenderer(LineRenderer lr)
    {
        lr.useWorldSpace = false;
        lr.widthMultiplier = lineWidth;
        lr.numCapVertices = 3;
        lr.numCornerVertices = 3;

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

    void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
    }
}