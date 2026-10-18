// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第 2 关：前排空着，其余每一排一块贴格的矩形墙。
/// 解锁：墙先略抬再往下砸落，出画面后消失。
/// </summary>
public static class Level2RowWalls
{
    const int BoardMin = -4;
    const int BoardMax = 5;
    const float Cell = 1f;
    const float CellCenterOffset = -0.5f;
    const float WallHeight = 10f;
    const float HopUp = 0.55f;
    const float HighlightSec = 0.22f;
    const float HoldSec = 0.2f;
    const float DropSec = 0.48f;
    const float DropY = -18f;
    const string TweenId = "Level2RowWalls";
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    static readonly List<GameObject> walls = new List<GameObject>();
    static readonly List<int> wallRows = new List<int>();
    static readonly HashSet<GameObject> wallSet = new HashSet<GameObject>();
    static readonly HashSet<GameObject> dropping = new HashSet<GameObject>();
    static readonly Dictionary<GameObject, Color> baseColors = new Dictionary<GameObject, Color>();

    public static bool IsWall(GameObject go) => go != null && wallSet.Contains(go);

    public static void AddToSkip(HashSet<GameObject> skip)
    {
        if (skip == null) return;
        AddSkipList(skip, walls);
        AddSkipSet(skip, dropping);
    }

    static void AddSkipList(HashSet<GameObject> skip, List<GameObject> list)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
            AddSkipGo(skip, list[i]);
    }

    static void AddSkipSet(HashSet<GameObject> skip, HashSet<GameObject> set)
    {
        if (set == null) return;
        foreach (GameObject w in set)
            AddSkipGo(skip, w);
    }

    static void AddSkipGo(HashSet<GameObject> skip, GameObject w)
    {
        if (w == null) return;
        skip.Add(w);
        for (int c = 0; c < w.transform.childCount; c++)
        {
            Transform ch = w.transform.GetChild(c);
            if (ch != null)
                skip.Add(ch.gameObject);
        }
    }

    public static void Clear()
    {
        DOTween.Kill(TweenId);
        DestroyAll(walls);
        DestroyAll(dropping);
        walls.Clear();
        wallRows.Clear();
        wallSet.Clear();
        dropping.Clear();
        baseColors.Clear();
    }

    static void DestroyAll(IEnumerable<GameObject> list)
    {
        if (list == null) return;
        foreach (GameObject w in list)
        {
            if (w == null) continue;
            DOTween.Kill(w.transform);
            wallSet.Remove(w);
            UnityEngine.Object.Destroy(w);
        }
    }

    public static void Spawn()
    {
        Clear();
        if (!ChapterUtil.IsChapter1Level2)
            return;
        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector3 front = PlanarForward(cam);
        bool alongZ = Mathf.Abs(front.z) >= Mathf.Abs(front.x);
        Color paint = Color.Lerp(GameUtils.GetActivePlayColor(), new Color(0.16f, 0.2f, 0.24f, 1f), 0.35f);
        // 方块落在 y=0、底贴地面；墙中心抬半高，避免再沉半格。
        float y = WallHeight * 0.5f;
        float span = (BoardMax - BoardMin + 1) * Cell;
        float mid = (BoardMin + BoardMax) * 0.5f + CellCenterOffset;

        if (alongZ)
        {
            int frontZ = FrontCoord(cam, front, true);
            for (int z = BoardMin; z <= BoardMax; z++)
            {
                int row = Mathf.Abs(z - frontZ);
                if (row <= 0)
                    continue;
                CreateSlab(
                    new Vector3(mid, y, z + CellCenterOffset),
                    new Vector3(span, WallHeight, Cell),
                    row,
                    paint);
            }
        }
        else
        {
            int frontX = FrontCoord(cam, front, false);
            for (int x = BoardMin; x <= BoardMax; x++)
            {
                int row = Mathf.Abs(x - frontX);
                if (row <= 0)
                    continue;
                CreateSlab(
                    new Vector3(x + CellCenterOffset, y, mid),
                    new Vector3(Cell, WallHeight, span),
                    row,
                    paint);
            }
        }
    }

    /// <summary>
    /// 解锁指定排的墙（1=前排后面第一堵）：略抬再往下砸，出画面后消失。
    /// </summary>
    public static void ExplodeRow(int row)
    {
        DropRow(row);
    }

    public static bool HasRemaining()
    {
        return HasAnyIn(walls) || HasAnyIn(dropping);
    }

    static bool HasAnyIn(IEnumerable<GameObject> list)
    {
        if (list == null)
            return false;
        foreach (GameObject w in list)
        {
            if (w != null)
                return true;
        }
        return false;
    }

    public static bool HasRow(int row)
    {
        for (int i = 0; i < walls.Count; i++)
        {
            if (wallRows[i] == row && walls[i] != null)
                return true;
        }
        return false;
    }

    public static void DropRow(int row, Action onDone = null)
    {
        if (row <= 0)
        {
            onDone?.Invoke();
            return;
        }
        GameObject wall = null;
        for (int i = 0; i < walls.Count; i++)
        {
            if (wallRows[i] == row && walls[i] != null)
            {
                wall = walls[i];
                break;
            }
        }
        if (wall == null)
        {
            onDone?.Invoke();
            return;
        }

        Color rest = baseColors.TryGetValue(wall, out Color c)
            ? c
            : GameUtils.GetActivePlayColor();
        Detach(wall);
        dropping.Add(wall);
        DOTween.Kill(wall.transform);
        PlayHighlightThenDrop(wall, rest, onDone);
    }

    public static void PlaySecondRowUnlock(Action onDone)
    {
        DropRow(1, onDone);
    }

    static void PlayHighlightThenDrop(GameObject wall, Color rest, Action onDone)
    {
        Transform t = wall.transform;
        float y0 = t.position.y;
        Renderer rend = wall.GetComponent<Renderer>();
        Color lit = Color.Lerp(rest, Color.white, 0.78f);

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(TweenId);
        seq.AppendCallback(() =>
        {
            try { MitBitSfxRuntime.PlayRowUnlock(); }
            catch { /* ignore */ }
        });
        seq.Append(t.DOMoveY(y0 + HopUp, HighlightSec).SetEase(Ease.OutQuad));
        seq.Join(DOTween.To(
            () => 0f,
            x => PaintLook(rend, Color.Lerp(rest, lit, x), x),
            1f,
            HighlightSec).SetEase(Ease.OutQuad));
        seq.AppendInterval(HoldSec);
        seq.Append(t.DOMoveY(DropY, DropSec).SetEase(Ease.InQuart));
        seq.Join(DOTween.To(
            () => 1f,
            x => PaintLook(rend, Color.Lerp(rest, lit, x), x),
            0.15f,
            DropSec).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            FinishDrop(wall);
            onDone?.Invoke();
        });
    }

    static void PaintLook(Renderer rend, Color baseCol, float glow)
    {
        if (rend == null) return;
        Material mat = rend.material;
        if (mat == null) return;
        baseCol.a = 1f;
        Color emis = baseCol * (2.4f * glow);
        if (mat.HasProperty(BaseColorId))
            mat.SetColor(BaseColorId, baseCol);
        if (mat.HasProperty(ColorId))
            mat.SetColor(ColorId, baseCol);
        if (mat.HasProperty(EmissionId))
        {
            mat.SetColor(EmissionId, emis);
            if (glow > 0.02f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }
    }

    static void Detach(GameObject wall)
    {
        if (wall == null) return;
        int idx = walls.IndexOf(wall);
        if (idx >= 0)
        {
            walls.RemoveAt(idx);
            wallRows.RemoveAt(idx);
        }
        wallSet.Remove(wall);
        for (int c = 0; c < wall.transform.childCount; c++)
        {
            Transform ch = wall.transform.GetChild(c);
            if (ch != null)
                wallSet.Remove(ch.gameObject);
        }
        baseColors.Remove(wall);
    }

    static void FinishDrop(GameObject wall)
    {
        if (wall == null)
            return;
        dropping.Remove(wall);
        Detach(wall);
        DOTween.Kill(wall.transform);
        UnityEngine.Object.Destroy(wall);
    }

    static void CreateSlab(Vector3 pos, Vector3 scale, int row, Color paint)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Level2RowWall_" + row;
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = scale;

        Collider col = go.GetComponent<Collider>();
        if (col != null)
            UnityEngine.Object.Destroy(col);

        var rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.shadowCastingMode = ShadowCastingMode.On;
            rend.receiveShadows = true;
            rend.sharedMaterial = MakeWallMat(paint);
        }

        walls.Add(go);
        wallRows.Add(row);
        wallSet.Add(go);
        baseColors[go] = paint;
    }

    static Material MakeWallMat(Color paint)
    {
        Shader sh = PlayerShaderUtil.GetUrpLit();
        Material mat = sh != null ? new Material(sh) : new Material(Shader.Find("Sprites/Default"));
        mat.name = "Level2RowWall";
        if (mat.HasProperty("_BaseMap"))
            mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", paint);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", paint);
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", 0.08f);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.42f);
        return mat;
    }

    static int FrontCoord(Camera cam, Vector3 front, bool zAxis)
    {
        float best = float.PositiveInfinity;
        int coord = zAxis ? BoardMin : BoardMin;
        for (int x = BoardMin; x <= BoardMax; x++)
        {
            for (int z = BoardMin; z <= BoardMax; z++)
            {
                float d = PlanarCamDepth(cam, new Vector3(x, 0f, z), front);
                if (d < best)
                {
                    best = d;
                    coord = zAxis ? z : x;
                }
            }
        }
        return coord;
    }

    static Vector3 PlanarForward(Camera cam)
    {
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f)
            fwd = cam.transform.forward;
        else
            fwd.Normalize();
        return fwd;
    }

    static float PlanarCamDepth(Camera cam, Vector3 world, Vector3 front)
    {
        Vector3 origin = cam.transform.position;
        Vector3 planar = new Vector3(world.x - origin.x, 0f, world.z - origin.z);
        return Vector3.Dot(planar, front);
    }
}
