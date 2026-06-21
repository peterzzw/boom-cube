using DG.Tweening;
using UnityEngine;

public class DrawHighlightLines : MonoBehaviour
{
    Color[] bongColors11 = new Color[] 
        {
            new Color(0, 0, 0),
            new Color(0, 1, 0),         // 红色
            new Color(0, 0, 0),         // 蓝色
            new Color(1, 0, 0), // 黄色
            new Color(0, 0, 0), // 品红

            new Color(1, 1, 1),  // 青色
            new Color(1,0, 1),  // 青色
            new Color(1/255f,5/255f, 152/255f),  // 青色
            new Color(0,149/255f, 216/255f),  // 青色
            new Color(1, 0, 0), // 黄色
            new Color(0,0, 0)  // 青色
        };
    Color[] bongColors1 = new Color[] 
        {
            new Color(0, 226/255f, 1),         // 红色
            new Color(1, 229/255f, 0),         // 蓝色
            new Color(0, 88 / 255f, 1), // 黄色
            new Color(246 / 255f, 1, 0), // 品红
            new Color(1, 0, 0)  // 青色
        };
    Color[] bongColors2 = new Color[] 
        {
            new Color(0, 89/255f, 101/255f),         // 红色
            new Color(99/255f, 89/255f, 0),         // 蓝色
            new Color(0, 37 / 255f,106/255f), // 黄色
            new Color(109 / 255f, 98/255f, 1), // 品红
            new Color(110/255f, 0, 0)  // 青色
        };
    public int index = 0;
    public Material lineMaterial; // 基础材质
    public float lineWidth = 0.1f;
    public int gridLineCount = 100;
    public float spacing = 10f;

    private GameObject gridParent;

    void Start()
    {
        GenerateGrid();
        
    }
    void Update()
    {
        // UpdateLineColor(bongColors11[8]);
    }
    void GenerateGrid()
    {
        float totalSpan = gridLineCount * spacing;
        float offset = totalSpan / 2f;

        gridParent = new GameObject("Grid");
        gridParent.transform.SetParent(this.transform);

        for (int i = 0; i <= gridLineCount; i++)
        {
            float z = i * spacing - offset;
            CreateLine(new Vector3(-offset, -0.1f, z), new Vector3(offset, -0.1f, z));
        }

        for (int i = 0; i <= gridLineCount; i++)
        {
            float x = i * spacing - offset;
            CreateLine(new Vector3(x, -0.1f, -offset), new Vector3(x, -0.1f, offset));
        }
    }

    void CreateLine(Vector3 start, Vector3 end)
    {
        GameObject lineObj = new GameObject("Line");
        lineObj.transform.SetParent(gridParent.transform);

        Vector3 midPoint = (start + end) * 0.5f;
        lineObj.transform.localPosition = midPoint;

        Vector3 direction = end - start;
        float length = direction.magnitude;
        lineObj.transform.localRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = false;
        lr.SetPosition(0, new Vector3(0, 0, -length / 2));
        lr.SetPosition(1, new Vector3(0, 0, length / 2));
        lr.material = new Material(lineMaterial); // 拷贝新材质，防止引用共享
        lr.startWidth = lineWidth;
        lr.endWidth = lineWidth;
    }

    /// <summary>
    /// ✅ 调用这个方法动态改变所有线的颜色
    /// </summary>
    public void UpdateLineColor(Color newColor)
    {
        if (gridParent == null) return;

        foreach (Transform child in gridParent.transform)
        {
            LineRenderer lr = child.GetComponent<LineRenderer>();
            if (lr != null)
            {
                lr.startColor = newColor;
                lr.endColor = newColor;
                if (lr.material != null)
                {
                    lr.material.color = newColor;
                }
            }
        }
    }
    
    public void LightBong(){
        // index++;
        var i = index % 5;
        Color randomCol1 = bongColors1[i];
        Color randomCol2 = bongColors2[i];
        UpdateLineColor(randomCol1);
        FadeToColor(randomCol2, .3f);
    }
    public void changeMusColor(float eventId){
        
        var i = index % 100;
        Color randomCol1 = bongColors11[i];
        // UpdateLineColor(new Color(0,0,0));
        FadeToColor(randomCol1,eventId);
        index++;
        
    }
    public void FadeToColor(Color targetColor, float duration)
    {
        if (gridParent == null) return;

        foreach (Transform child in gridParent.transform)
        {
            LineRenderer lr = child.GetComponent<LineRenderer>();
            if (lr != null)
            {
                // 使用 DOColor 使颜色过渡
                lr.material.DOColor(targetColor, duration);
            }
        }
    }

    
}
