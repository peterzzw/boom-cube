using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TishilLine : MonoBehaviour
{
    private LineRenderer line;

    void Start()
    {
        LineRenderer line = GetComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = 4;

        // 设置矩形顶点（顺时针），在XZ平面，中心在(0,0,0)，大小1x1
        Vector3[] corners = new Vector3[]
        {
            new Vector3(-0.5f, 0f, -0.5f), // 左下
            new Vector3(-0.5f, 0f,  0.5f), // 左上
            new Vector3( 0.5f, 0f,  0.5f), // 右上
            new Vector3( 0.5f, 0f, -0.5f), // 右下
        };

        line.SetPositions(corners);

        // 设置外观
        line.startWidth = 0.1f;
        line.endWidth = 0.1f;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = Color.red;
        line.endColor = Color.red;
    }
    
}
