// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 低模圆角盒：6 面 + 12 边弧 + 8 角瓣，专供第二章外观。
/// </summary>
public static class RoundedBoxMeshFactory
{
    static Mesh cached;

    public static Mesh Shared
    {
        get
        {
                if (cached == null)
                cached = Build(1f, 0.12f, 5);
            return cached;
        }
    }

    public static Mesh Build(float size, float radius, int segments)
    {
        segments = Mathf.Clamp(segments, 2, 8);
        radius = Mathf.Clamp(radius, 0.02f, size * 0.45f * 0.5f);
        float h = size * 0.5f;
        float r = radius;
        float i = h - r;

        var v = new List<Vector3>(1024);
        var n = new List<Vector3>(1024);
        var t = new List<int>(2048);

        // —— 6 个平面 ——
        Quad(v, n, t, new Vector3(-i, -i, h), new Vector3(i, -i, h), new Vector3(i, i, h), new Vector3(-i, i, h), Vector3.forward);
        Quad(v, n, t, new Vector3(i, -i, -h), new Vector3(-i, -i, -h), new Vector3(-i, i, -h), new Vector3(i, i, -h), Vector3.back);
        Quad(v, n, t, new Vector3(h, -i, i), new Vector3(h, -i, -i), new Vector3(h, i, -i), new Vector3(h, i, i), Vector3.right);
        Quad(v, n, t, new Vector3(-h, -i, -i), new Vector3(-h, -i, i), new Vector3(-h, i, i), new Vector3(-h, i, -i), Vector3.left);
        Quad(v, n, t, new Vector3(-i, h, i), new Vector3(i, h, i), new Vector3(i, h, -i), new Vector3(-i, h, -i), Vector3.up);
        Quad(v, n, t, new Vector3(-i, -h, -i), new Vector3(i, -h, -i), new Vector3(i, -h, i), new Vector3(-i, -h, i), Vector3.down);

        // —— 12 条边（四分之一圆柱）——
        // Z = ±h 面上的四边
        Edge(v, n, t, new Vector3(i, i, 0), Vector3.right, Vector3.up, Vector3.forward, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(-i, i, 0), Vector3.up, Vector3.left, Vector3.forward, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(-i, -i, 0), Vector3.left, Vector3.down, Vector3.forward, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(i, -i, 0), Vector3.down, Vector3.right, Vector3.forward, h, i * 2f, r, segments);
        // 翻到背面：沿 -forward，角方向对调
        Edge(v, n, t, new Vector3(i, i, 0), Vector3.up, Vector3.right, Vector3.back, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(-i, i, 0), Vector3.left, Vector3.up, Vector3.back, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(-i, -i, 0), Vector3.down, Vector3.left, Vector3.back, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(i, -i, 0), Vector3.right, Vector3.down, Vector3.back, h, i * 2f, r, segments);
        // X = ±h
        Edge(v, n, t, new Vector3(0, i, i), Vector3.forward, Vector3.up, Vector3.right, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(0, i, -i), Vector3.up, Vector3.back, Vector3.right, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(0, -i, -i), Vector3.back, Vector3.down, Vector3.right, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(0, -i, i), Vector3.down, Vector3.forward, Vector3.right, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(0, i, -i), Vector3.forward, Vector3.up, Vector3.left, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(0, i, i), Vector3.up, Vector3.back, Vector3.left, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(0, -i, i), Vector3.back, Vector3.down, Vector3.left, h, i * 2f, r, segments);
        Edge(v, n, t, new Vector3(0, -i, -i), Vector3.down, Vector3.forward, Vector3.left, h, i * 2f, r, segments);

        // —— 8 角 ——
        Corner(v, n, t, new Vector3(i, i, i), Vector3.right, Vector3.up, Vector3.forward, r, segments);
        Corner(v, n, t, new Vector3(-i, i, i), Vector3.up, Vector3.left, Vector3.forward, r, segments);
        Corner(v, n, t, new Vector3(-i, -i, i), Vector3.left, Vector3.down, Vector3.forward, r, segments);
        Corner(v, n, t, new Vector3(i, -i, i), Vector3.down, Vector3.right, Vector3.forward, r, segments);
        Corner(v, n, t, new Vector3(i, i, -i), Vector3.up, Vector3.right, Vector3.back, r, segments);
        Corner(v, n, t, new Vector3(-i, i, -i), Vector3.left, Vector3.up, Vector3.back, r, segments);
        Corner(v, n, t, new Vector3(-i, -i, -i), Vector3.down, Vector3.left, Vector3.back, r, segments);
        Corner(v, n, t, new Vector3(i, -i, -i), Vector3.right, Vector3.down, Vector3.back, r, segments);

        var mesh = new Mesh { name = "Chapter2RoundedBox" };
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        // 假 UV：用法线主导轴投影，供 SoftCube AO / 渐变使用
        var uvs = new List<Vector2>(v.Count);
        for (int vi = 0; vi < v.Count; vi++)
        {
            Vector3 p = v[vi];
            Vector3 nn = n[vi];
            Vector3 an = new Vector3(Mathf.Abs(nn.x), Mathf.Abs(nn.y), Mathf.Abs(nn.z));
            Vector2 uv;
            if (an.y >= an.x && an.y >= an.z)
                uv = new Vector2(p.x, p.z);
            else if (an.x >= an.z)
                uv = new Vector2(p.z, p.y);
            else
                uv = new Vector2(p.x, p.y);
            uvs.Add(uv * 0.5f + Vector2.one * 0.5f);
        }
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(t, 0, true);
        mesh.RecalculateBounds();
        // 法线已手写，勿 RecalculateNormals 以免破坏圆角
        return mesh;
    }

    static void Quad(List<Vector3> v, List<Vector3> n, List<int> t,
        Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
    {
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        n.Add(normal); n.Add(normal); n.Add(normal); n.Add(normal);
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
        t.Add(i); t.Add(i + 2); t.Add(i + 3);
    }

    /// <summary>
    /// center 在边的中心（未加 radius），axisA/axisB 为从平面到边的两个正交方向，
    /// along 为边延伸方向（单位），halfExtentAlong 为沿边半长外的半径偏移用 halfFace。
    /// </summary>
    static void Edge(List<Vector3> v, List<Vector3> n, List<int> t,
        Vector3 faceCenter, Vector3 axisA, Vector3 axisB, Vector3 along,
        float halfOut, float edgeLength, float radius, int segments)
    {
        axisA = axisA.normalized;
        axisB = axisB.normalized;
        along = along.normalized;
        Vector3 origin = along * halfOut; // 把截面推到外侧面
        // faceCenter 已在内角线；边位于 outer face
        // 重新定义：边中心 = along * halfOut + faceCenter projected on plane perp to along
        Vector3 mid = Vector3.ProjectOnPlane(faceCenter, along) + along * halfOut;

        int s = segments;
        int start = v.Count;
        for (int i = 0; i <= s; i++)
        {
            float ang = (i / (float)s) * Mathf.PI * 0.5f;
            Vector3 nrm = (axisA * Mathf.Cos(ang) + axisB * Mathf.Sin(ang)).normalized;
            Vector3 p0 = mid - along * (edgeLength * 0.5f) + nrm * radius;
            Vector3 p1 = mid + along * (edgeLength * 0.5f) + nrm * radius;
            v.Add(p0); v.Add(p1);
            n.Add(nrm); n.Add(nrm);
        }
        for (int i = 0; i < s; i++)
        {
            int i0 = start + i * 2;
            t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
            t.Add(i0); t.Add(i0 + 3); t.Add(i0 + 1);
        }
    }

    static void Corner(List<Vector3> v, List<Vector3> n, List<int> t,
        Vector3 center, Vector3 ax, Vector3 ay, Vector3 az, float radius, int segments)
    {
        ax = ax.normalized; ay = ay.normalized; az = az.normalized;
        int s = segments;
        int[,] id = new int[s + 1, s + 1];
        for (int j = 0; j <= s; j++)
        {
            float vAng = j / (float)s * Mathf.PI * 0.5f;
            for (int i = 0; i <= s; i++)
            {
                float uAng = i / (float)s * Mathf.PI * 0.5f;
                Vector3 nrm = (ax * (Mathf.Cos(uAng) * Mathf.Cos(vAng))
                             + ay * (Mathf.Sin(uAng) * Mathf.Cos(vAng))
                             + az * Mathf.Sin(vAng)).normalized;
                id[i, j] = v.Count;
                v.Add(center + nrm * radius);
                n.Add(nrm);
            }
        }
        for (int j = 0; j < s; j++)
        for (int i = 0; i < s; i++)
        {
            int a = id[i, j], b = id[i + 1, j], c = id[i + 1, j + 1], d = id[i, j + 1];
            t.Add(a); t.Add(b); t.Add(c);
            t.Add(a); t.Add(c); t.Add(d);
        }
    }
}
