using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 每局在平台最底层随机铺 1–2 列或 1–2 排金币。
/// 开局已在金币区的方块、以及之后落到该列/排的方块，表面贴金币。
/// </summary>
public static class GoldLaneRound
{
    public const string FaceRootName = "GoldCoinFace";
    public const int MinCoord = -4;
    public const int MaxCoord = 5;

    const string FloorRootName = "GoldLaneFloor";
    /// <summary>逻辑格是整数，方块外观在 xz 上偏 -0.5，金币贴在格子中心。</summary>
    const float CellCenterOffset = -0.5f;
    const float FloorY = 0.12f;
    const float CoinLift = 0.08f;
    const float PlateSize = 0.92f;
    const float FloorCoinSize = 0.7f;
    const float FaceCoinSize = 0.56f;

    static readonly HashSet<int> selected = new HashSet<int>();
    static readonly Color PlateGold = new Color(1f, 0.78f, 0.18f, 1f);

    static Material s_plateMat;
    static Mesh s_quad;
    static Transform s_floorRoot;

    static bool s_stampQueued;

    /// <summary>true = 竖列（同 X）；false = 横排（同 Z）。</summary>
    public static bool IsColumnMode { get; private set; }
    public static bool Active { get; private set; }

    public static void BeginNewRound()
    {
        Clear();
        if (EndlessMode.Active)
            return;
        if (StatusContant.levelIndex == 2)
            return;

        Active = true;
        if (StatusContant.levelIndex == 3)
            PickLevel3GoldZone();
        else
        {
            IsColumnMode = Random.value < 0.5f;
            int count = Random.Range(1, 3);
            PickLanes(count);
        }
        SpawnFloorDecals();
        StampExistingBoard();
        Debug.Log("[GoldLaneRound] " + (IsColumnMode ? "列" : "排")
                  + " n=" + selected.Count + " ids=" + string.Join(",", selected));
    }

    public static void Clear()
    {
        Active = false;
        s_stampQueued = false;
        selected.Clear();
        DOTween.Kill(GameUtils.GoldStampDelayId);
        if (s_floorRoot != null)
        {
            Object.Destroy(s_floorRoot.gameObject);
            s_floorRoot = null;
        }
    }

    public static bool MatchesLane(Vector3 worldPos)
    {
        if (!Active || selected.Count == 0)
            return false;
        int v = IsColumnMode ? Mathf.RoundToInt(worldPos.x) : Mathf.RoundToInt(worldPos.z);
        return selected.Contains(v);
    }

    public static void StampLanded(IList<GameObject> clones)
    {
        if (!Active || clones == null)
            return;
        var hits = new List<GameObject>();
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null) continue;
            if (!MatchesLane(clone.transform.position)) continue;
            Cube cube = clone.GetComponent<Cube>();
            if (cube != null && cube.goldCoinStamped)
            {
                Transform existing = GameUtils.FindDirectChild(clone.transform, FaceRootName);
                if (existing != null && existing.gameObject.activeSelf)
                    continue;
            }
            hits.Add(clone);
        }
        if (hits.Count == 0)
            return;

        GameUtils.StampWithFlash(hits, () =>
        {
            for (int i = 0; i < hits.Count; i++)
            {
                GameObject b = hits[i];
                if (b == null) continue;
                if (!MatchesLane(b.transform.position)) continue;
                ApplyCoinFaces(b);
            }
        });
    }

    /// <summary>金币区划定后，给已经停在盘面上的方块补贴金币。</summary>
    public static void StampExistingBoard()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null || pc.blocks.Count == 0)
            return;
        StampLanded(pc.blocks);
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.goldCoinStamped;
    }

    public static Vector3 VisualCenter(Vector3 logicPos)
    {
        return new Vector3(logicPos.x + CellCenterOffset, logicPos.y, logicPos.z + CellCenterOffset);
    }

    /// <summary>飞金币用：朝向镜头的数字面/金币面世界坐标，对上玩家看到的那一面。</summary>
    public static Vector3 HudFlyWorld(GameObject block)
    {
        if (block == null) return Vector3.zero;
        Camera cam = Camera.main;
        Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;

        Transform digit = block.transform.Find(BlockFaceDigit.RootName);
        if (digit != null && digit.gameObject.activeInHierarchy
            && TryClosestActiveChildWorld(digit, camPos, out Vector3 digitWorld))
            return digitWorld;

        Transform gold = block.transform.Find(FaceRootName);
        if (gold != null && gold.gameObject.activeInHierarchy
            && TryClosestActiveChildWorld(gold, camPos, out Vector3 goldWorld))
            return goldWorld;

        return VisualCenter(block.transform.position);
    }

    static bool TryClosestActiveChildWorld(Transform root, Vector3 camPos, out Vector3 world)
    {
        world = root.position;
        float best = float.MaxValue;
        bool any = false;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform c = root.GetChild(i);
            if (c == null || !c.gameObject.activeSelf) continue;
            float d = (c.position - camPos).sqrMagnitude;
            if (!any || d < best)
            {
                best = d;
                world = c.position;
                any = true;
            }
        }
        return any;
    }

    /// <summary>地板金币格的世界包围盒，供开局引导镂空。</summary>
    public static bool TryGetWorldBounds(out Bounds bounds)
    {
        bounds = default;
        if (!Active || selected.Count == 0)
            return false;

        bool any = false;
        foreach (int lane in selected)
        {
            for (int other = MinCoord; other <= MaxCoord; other++)
            {
                float x = (IsColumnMode ? lane : other) + CellCenterOffset;
                float z = (IsColumnMode ? other : lane) + CellCenterOffset;
                var cell = new Bounds(
                    new Vector3(x, FloorY, z),
                    new Vector3(PlateSize, 0.4f, PlateSize));
                if (!any)
                {
                    bounds = cell;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(cell);
                }
            }
        }
        return any;
    }

    public static void ClearFromBlock(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.goldCoinStamped = false;
        Transform root = GameUtils.FindDirectChild(block.transform, FaceRootName);
        if (root != null)
            root.gameObject.SetActive(false);
    }

    static void PickLanes(int count)
    {
        selected.Clear();
        var pool = new List<int>(MaxCoord - MinCoord + 1);
        for (int i = MinCoord; i <= MaxCoord; i++)
            pool.Add(i);
        count = Mathf.Clamp(count, 1, pool.Count);
        for (int n = 0; n < count; n++)
        {
            int pick = Random.Range(0, pool.Count);
            selected.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    /// <summary>第 3 关：靠近镜头的两排（负 Z）作为金币区。</summary>
    static void PickLevel3GoldZone()
    {
        IsColumnMode = false;
        selected.Clear();
        selected.Add(MinCoord);
        selected.Add(MinCoord + 1);
    }

    static void SpawnFloorDecals()
    {
        var go = new GameObject(FloorRootName);
        s_floorRoot = go.transform;

        int layer = 0;
        PlayerController pc = PlayerController.Instance;
        if (pc != null && pc.blocks != null)
        {
            for (int i = 0; i < pc.blocks.Count; i++)
            {
                if (pc.blocks[i] == null) continue;
                layer = pc.blocks[i].layer;
                break;
            }
        }

        foreach (int lane in selected)
        {
            for (int other = MinCoord; other <= MaxCoord; other++)
            {
                float x = (IsColumnMode ? lane : other) + CellCenterOffset;
                float z = (IsColumnMode ? other : lane) + CellCenterOffset;
                CreateFloorCell(s_floorRoot, new Vector3(x, FloorY, z), layer);
            }
        }
    }

    static void CreateFloorCell(Transform parent, Vector3 pos, int layer)
    {
        var plate = new GameObject("GoldPlate");
        plate.layer = layer;
        plate.transform.SetParent(parent, false);
        plate.transform.position = pos;
        plate.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        plate.transform.localScale = new Vector3(PlateSize, PlateSize, 1f);
        var mf = plate.AddComponent<MeshFilter>();
        mf.sharedMesh = GetQuadMesh();
        var mr = plate.AddComponent<MeshRenderer>();
        mr.sharedMaterial = ResolvePlateMaterial();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.sortingOrder = GameUtils.FaceDecalSortOrder;

        Sprite sprite = GoldWallet.GetCoinSprite();
        if (sprite == null)
            return;

        var coin = new GameObject("GoldCoin");
        coin.layer = layer;
        coin.transform.SetParent(parent, false);
        coin.transform.position = pos + Vector3.up * CoinLift;
        coin.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        FitSpriteScale(coin.transform, sprite, FloorCoinSize);
        var sr = coin.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.sortingOrder = GameUtils.FaceDecalSortOrder;
        sr.shadowCastingMode = ShadowCastingMode.Off;
        sr.receiveShadows = false;
    }

    static void ApplyCoinFaces(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null && cube.goldCoinStamped)
        {
            Transform existing = GameUtils.FindDirectChild(block.transform, FaceRootName);
            if (existing != null && existing.gameObject.activeSelf)
                return;
        }

        Sprite sprite = GoldWallet.GetCoinSprite();
        if (sprite == null)
            return;

        Transform root = EnsureFaceRoot(block.transform);
        GetFaceLayout(block.transform, out Vector3 center, out Vector3 ext);
        const float eps = 0.03f;
        PlaceSpriteFace(root, "Z+", sprite, center + new Vector3(0f, 0f, ext.z + eps), Quaternion.LookRotation(Vector3.forward));
        PlaceSpriteFace(root, "Z-", sprite, center + new Vector3(0f, 0f, -ext.z - eps), Quaternion.LookRotation(Vector3.back));
        PlaceSpriteFace(root, "X+", sprite, center + new Vector3(ext.x + eps, 0f, 0f), Quaternion.LookRotation(Vector3.right));
        PlaceSpriteFace(root, "X-", sprite, center + new Vector3(-ext.x - eps, 0f, 0f), Quaternion.LookRotation(Vector3.left));
        PlaceSpriteFace(root, "Y+", sprite, center + new Vector3(0f, ext.y + eps, 0f), Quaternion.LookRotation(Vector3.up));

        if (cube != null)
            cube.goldCoinStamped = true;
        BlockFaceDigit.RestackAboveGold(block);
    }

    static Transform EnsureFaceRoot(Transform blockRoot)
    {
        Transform root = GameUtils.FindDirectChild(blockRoot, FaceRootName);
        if (root != null)
        {
            root.gameObject.SetActive(true);
            return root;
        }
        var go = new GameObject(FaceRootName);
        go.layer = blockRoot.gameObject.layer;
        go.transform.SetParent(blockRoot, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }

    static void PlaceSpriteFace(Transform root, string faceName, Sprite sprite, Vector3 localPos, Quaternion localRot)
    {
        Transform face = GameUtils.FindDirectChild(root, faceName);
        SpriteRenderer sr;
        if (face == null)
        {
            var go = new GameObject(faceName);
            go.layer = root.gameObject.layer;
            face = go.transform;
            face.SetParent(root, false);
            sr = go.AddComponent<SpriteRenderer>();
        }
        else
        {
            sr = face.GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = face.gameObject.AddComponent<SpriteRenderer>();
            face.gameObject.SetActive(true);
        }

        face.localPosition = localPos;
        face.localRotation = localRot;
        FitSpriteScale(face, sprite, FaceCoinSize);
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.sortingOrder = GameUtils.FaceDecalSortOrder;
        sr.shadowCastingMode = ShadowCastingMode.Off;
        sr.receiveShadows = false;
    }

    static void FitSpriteScale(Transform t, Sprite sprite, float worldSize)
    {
        if (t == null || sprite == null) return;
        float w = sprite.rect.width / Mathf.Max(1f, sprite.pixelsPerUnit);
        if (w < 0.01f) w = 1f;
        float s = worldSize / w;
        t.localScale = new Vector3(s, s, s);
    }

    static void GetFaceLayout(Transform blockRoot, out Vector3 center, out Vector3 ext)
    {
        center = Vector3.zero;
        ext = new Vector3(0.5f, 0.5f, 0.5f);
        Renderer[] rs = GameUtils.GetBlockVisualRenderers(blockRoot);
        bool any = false;
        Bounds localBounds = new Bounds(Vector3.zero, Vector3.one);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || r is SpriteRenderer) continue;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Transform tr = r.transform;
            Vector3 e = mb.extents;
            Vector3[] corners =
            {
                mb.center + new Vector3( e.x,  e.y,  e.z),
                mb.center + new Vector3( e.x,  e.y, -e.z),
                mb.center + new Vector3( e.x, -e.y,  e.z),
                mb.center + new Vector3( e.x, -e.y, -e.z),
                mb.center + new Vector3(-e.x,  e.y,  e.z),
                mb.center + new Vector3(-e.x,  e.y, -e.z),
                mb.center + new Vector3(-e.x, -e.y,  e.z),
                mb.center + new Vector3(-e.x, -e.y, -e.z),
            };
            for (int c = 0; c < corners.Length; c++)
            {
                Vector3 local = blockRoot.InverseTransformPoint(tr.TransformPoint(corners[c]));
                if (!any)
                {
                    localBounds = new Bounds(local, Vector3.zero);
                    any = true;
                }
                else
                {
                    localBounds.Encapsulate(local);
                }
            }
        }

        if (!any) return;
        center = localBounds.center;
        ext = localBounds.extents;
        if (ext.x < 0.05f) ext.x = 0.5f;
        if (ext.y < 0.05f) ext.y = 0.5f;
        if (ext.z < 0.05f) ext.z = 0.5f;
    }

    static Material ResolvePlateMaterial()
    {
        if (s_plateMat != null)
            return s_plateMat;

        Shader shader = Shader.Find("Custom/UnlitTextureNoFog");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        s_plateMat = new Material(shader) { name = "GoldLanePlate" };
        Texture2D white = Texture2D.whiteTexture;
        if (s_plateMat.HasProperty("_MainTex"))
            s_plateMat.SetTexture("_MainTex", white);
        if (s_plateMat.HasProperty("_BaseMap"))
            s_plateMat.SetTexture("_BaseMap", white);
        s_plateMat.mainTexture = white;
        if (s_plateMat.HasProperty("_Color"))
            s_plateMat.SetColor("_Color", PlateGold);
        if (s_plateMat.HasProperty("_BaseColor"))
            s_plateMat.SetColor("_BaseColor", PlateGold);
        s_plateMat.color = PlateGold;
        s_plateMat.renderQueue = 2500;
        return s_plateMat;
    }

    static Mesh GetQuadMesh()
    {
        if (s_quad != null)
            return s_quad;
        var mesh = new Mesh { name = "GoldLaneQuad" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f),
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
        };
        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        s_quad = mesh;
        return s_quad;
    }
}
