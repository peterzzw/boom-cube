// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.UI;

/// <summary>UI 三角片，采样整屏截图 UV。</summary>
public class ShatterTriGraphic : MaskableGraphic
{
    Texture _tex;
    Vector2 _a, _b, _c;
    Vector2 _uva, _uvb, _uvc;
    bool _solid;

    public override Texture mainTexture => _tex != null ? _tex : s_WhiteTexture;

    public void Setup(Texture tex, Vector2 a, Vector2 b, Vector2 c, Vector2 uva, Vector2 uvb, Vector2 uvc)
    {
        _tex = tex;
        _a = a;
        _b = b;
        _c = c;
        _uva = uva;
        _uvb = uvb;
        _uvc = uvc;
        _solid = false;
        SetMaterialDirty();
        SetVerticesDirty();
    }

    public void SetupSolid(Vector2 a, Vector2 b, Vector2 c)
    {
        _tex = null;
        _a = a;
        _b = b;
        _c = c;
        _uva = _uvb = _uvc = Vector2.zero;
        _solid = true;
        SetMaterialDirty();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Color32 col = color;
        AddVert(vh, _a, _solid ? Vector2.zero : _uva, col);
        AddVert(vh, _b, _solid ? Vector2.zero : _uvb, col);
        AddVert(vh, _c, _solid ? Vector2.zero : _uvc, col);
        vh.AddTriangle(0, 1, 2);
    }

    static void AddVert(VertexHelper vh, Vector2 pos, Vector2 uv, Color32 col)
    {
        var v = UIVertex.simpleVert;
        v.position = pos;
        v.uv0 = uv;
        v.color = col;
        vh.AddVert(v);
    }
}
