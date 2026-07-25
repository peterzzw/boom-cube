using UnityEngine;
using UnityEngine.Rendering;

public class GridLineRenderer : MonoBehaviour
{
    [Header("Grid Settings")]
    public int gridSize = 10;          // 格子数量 (10×10)
    public float cellSize = 1f;        // 每格大小
    public float lineWidth = 0.2f;     // 线条粗细

    [Header("Position Offset")]
    public Vector3 offset = Vector3.zero;

    [Header("Centering")]
    public bool centerGrid = false;

    [Header("Anti Z-Fighting")]
    public float yOffset = 0.01f;      // 抬高一点点

    [Header("Line Appearance")]
    public Color lineColor = Color.white;

    [Header("Black / White Style")]
    [Tooltip("运行时强制：白线 + 平台黑底")]
    public bool forceBlackWhiteStyle = true;

    private LineRenderer[] lines;

    void Start()
    {
        if (forceBlackWhiteStyle)
            lineColor = Color.white;

        CreateGrid();

        if (forceBlackWhiteStyle)
            ApplyBlackPlatformBase();
    }

    void CreateGrid()
    {
        int lineCount = (gridSize + 1) * 2;
        lines = new LineRenderer[lineCount];

        for (int i = 0; i < lineCount; i++)
        {
            GameObject lineObj = new GameObject("Line_" + i);
            lineObj.transform.SetParent(transform, false);

            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = lr.endColor = lineColor;
            lr.startWidth = lr.endWidth = lineWidth;
            lr.positionCount = 2;
            lr.useWorldSpace = false;

            lines[i] = lr;
        }

        float size = gridSize * cellSize;
        Vector3 centerOffset = centerGrid
            ? new Vector3(-size / 2f, 0, -size / 2f)
            : Vector3.zero;

        int index = 0;

        // 垂直线
        for (int x = 0; x <= gridSize; x++)
        {
            float px = x * cellSize;
            Vector3 p0 = new Vector3(px, yOffset, 0);
            Vector3 p1 = new Vector3(px, yOffset, size);

            p0 += centerOffset + offset;
            p1 += centerOffset + offset;

            lines[index].SetPosition(0, p0);
            lines[index].SetPosition(1, p1);
            index++;
        }

        // 水平线
        for (int z = 0; z <= gridSize; z++)
        {
            float pz = z * cellSize;
            Vector3 p0 = new Vector3(0, yOffset, pz);
            Vector3 p1 = new Vector3(size, yOffset, pz);

            p0 += centerOffset + offset;
            p1 += centerOffset + offset;

            lines[index].SetPosition(0, p0);
            lines[index].SetPosition(1, p1);
            index++;
        }
    }

    /// <summary>把 g1/tai 平台底改成不透明黑，衬托白线。</summary>
    void ApplyBlackPlatformBase()
    {
        Transform tai = transform.Find("tai");
        if (tai == null)
            return;

        Renderer rend = tai.GetComponent<Renderer>();
        if (rend == null)
            return;

        Material mat = rend.material;
        Color black = Color.black;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", black);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", black);
        if (mat.HasProperty("_EmissionColor"))
            mat.SetColor("_EmissionColor", Color.black);

        // 透明 URP 材质改为不透明黑底
        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 0f);
        if (mat.HasProperty("_SrcBlend"))
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
        if (mat.HasProperty("_DstBlend"))
            mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
        if (mat.HasProperty("_ZWrite"))
            mat.SetFloat("_ZWrite", 1f);
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Geometry;
        mat.SetOverrideTag("RenderType", "Opaque");
    }

    // 外部调节透明度
    public void SetAlpha(float a)
    {
        if (lines == null)
            return;

        foreach (var line in lines)
        {
            if (line == null)
                continue;
            Color c = line.startColor;
            c.a = a;
            line.startColor = line.endColor = c;
        }
    }
}
