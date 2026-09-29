using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 房子补给。第六/七关以及第二章第一节是落位；落到格子上才盖房子。
/// 贴图与效果跟第二章一致：半尺寸房子 + 绿色呼吸辉光圈。
/// </summary>
public static class HouseSupplyPad
{
    public const string FaceRootName = "HouseSupplyFace";
    public const string GlowRootName = "HouseSupplyFaceGlow";
    const string FloorRootName = "HouseSupplyFloor";
    const float CellCenterOffset = -0.5f;
    const float FloorY = 0.12f;
    const float IconLift = 0.08f;
    /// <summary>相对方块面宽：房子贴图约为面宽三分之一；外圈辉光另贴。</summary>
    const float HouseIconSize = 0.333f;
    const float HouseRingSize = 0.573f;
    const int PadX = 5;
    const int PadZ = 0;
    static readonly List<(int x, int z)> pads = new List<(int x, int z)>();
    const int IconVersion = 9;
    const string IconResource = "UI/house_supply_icon";
    const string FaceResource = "UI/house_supply_face";
    static readonly Color HouseInk = new Color(0.14f, 0.14f, 0.14f, 1f);

    static Transform s_floorRoot;
    static Texture2D s_tex;
    static Texture2D s_ringTex;
    static Texture2D s_uiTex;
    static Sprite s_uiSprite;
    static Sprite s_faceSprite;
    static Mesh s_quad;
    static bool s_texFromResource;
    static readonly HashSet<GameObject> popping = new HashSet<GameObject>();
    static readonly HashSet<GameObject> readyToPool = new HashSet<GameObject>();
    const string ClearPopTweenId = "HouseClearPop";
    const float ClearPopScale = 2f;
    const float ClearPopDuration = 0.24f;

    public static bool Active { get; private set; }

    /// <summary>已改为落位，不再开局单独盖块。</summary>
    public static bool TryStampOneInitial(IList<GameObject> blocks)
    {
        return false;
    }

    public static void Begin()
    {
        Clear();
        if (EndlessMode.Active)
            return;
        int n = ChapterUtil.HousePadCount;
        if (n > 0)
        {
            if (ChapterUtil.IsEarlyChapter34SpecialLevel())
                PickPadsFromExistingBoard(n);
            else
                PickScatteredPads(n);
        }
        else if (StatusContant.levelIndex == 6)
            pads.Add((PadX, PadZ));
        else if (StatusContant.levelIndex == 7)
            PickScatteredPads(2);
        else if (ChapterUtil.IsChapter1Level8)
            PickLevel8OuterPads();
        else
            return;
        Active = true;
        SpawnFloor();
        StampExistingBoard();
    }

    public static void Clear()
    {
        Active = false;
        pads.Clear();
        KillClearPops();
        if (s_floorRoot != null)
        {
            Object.Destroy(s_floorRoot.gameObject);
            s_floorRoot = null;
        }
    }

    public static void ShiftWorld(Vector3 delta)
    {
        if (s_floorRoot != null)
            s_floorRoot.position += delta;
    }

    public static bool MatchesPad(Vector3 worldPos)
    {
        if (!Active || pads.Count == 0) return false;
        int x = Mathf.RoundToInt(worldPos.x);
        int z = Mathf.RoundToInt(worldPos.z);
        Level8PushWall.ToBoard(x, z, out x, out z);
        return OccupiesCell(x, z);
    }

    public static bool OccupiesCell(int x, int z)
    {
        if (!Active || pads.Count == 0) return false;
        for (int i = 0; i < pads.Count; i++)
        {
            if (pads[i].x == x && pads[i].z == z)
                return true;
        }
        return false;
    }

    static void PickLevel8OuterPads()
    {
        pads.Clear();
        pads.Add((-7, -2));
        pads.Add((7, 3));
        pads.Add((2, -7));
    }

    static void PickScatteredPads(int count)
    {
        pads.Clear();
        var pool = new List<(int x, int z)>(100);
        for (int x = GoldLaneRound.MinCoord; x <= GoldLaneRound.MaxCoord; x++)
        {
            for (int z = GoldLaneRound.MinCoord; z <= GoldLaneRound.MaxCoord; z++)
            {
                if (GoldLaneRound.OccupiesCell(x, z))
                    continue;
                if (GoldRecycleFace.OccupiesCell(x, z))
                    continue;
                pool.Add((x, z));
            }
        }
        count = Mathf.Clamp(count, 1, pool.Count);
        for (int n = 0; n < count && pool.Count > 0; n++)
        {
            int pick = Random.Range(0, pool.Count);
            pads.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    static void PickPadsFromExistingBoard(int count)
    {
        pads.Clear();
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null || pc.blocks.Count == 0)
        {
            PickScatteredPads(count);
            return;
        }

        var pool = new List<(int x, int z)>();
        var seen = new HashSet<(int x, int z)>();
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.y) != 0) continue;
            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);
            if (!seen.Add((x, z))) continue;
            if (GoldLaneRound.OccupiesCell(x, z)) continue;
            if (GoldRecycleFace.OccupiesCell(x, z)) continue;
            pool.Add((x, z));
        }

        if (pool.Count == 0)
        {
            PickScatteredPads(count);
            return;
        }

        count = Mathf.Clamp(count, 1, pool.Count);
        for (int n = 0; n < count; n++)
        {
            int pick = Random.Range(0, pool.Count);
            pads.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null && cube.houseStamped)
            return true;
        Transform root = GameUtils.FindDirectChild(block.transform, FaceRootName);
        return root != null && root.gameObject.activeSelf;
    }

    public static void StampLanded(IList<GameObject> clones)
    {
        if (!Active || clones == null) return;
        var hits = new List<GameObject>();
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null) continue;
            if (!MatchesPad(clone.transform.position)) continue;
            Cube cube = clone.GetComponent<Cube>();
            if (cube != null && cube.HasPassiveSkillStamp)
                continue;
            if (cube != null && cube.goldRecycleStamped)
                continue;
            if (cube != null && cube.houseStamped)
            {
                Transform existing = GameUtils.FindDirectChild(clone.transform, FaceRootName);
                if (existing != null && existing.gameObject.activeSelf)
                    continue;
            }
            hits.Add(clone);
        }
        if (hits.Count == 0) return;

        GameUtils.StampWithFlash(hits, () =>
        {
            for (int i = 0; i < hits.Count; i++)
            {
                GameObject b = hits[i];
                if (b == null) continue;
                if (!MatchesPad(b.transform.position)) continue;
                if (PassiveRangeBlastFace.IsStamped(b) || PassiveOmniClearFace.IsStamped(b)
                    || PassiveBlockMergeFace.IsStamped(b) || PassiveRangeMergeFace.IsStamped(b)
                    || PassiveSmartFillFace.IsStamped(b)) continue;
                ApplyStamp(b.transform);
            }
        });
    }

    static void ApplyStamp(Transform root)
    {
        if (root == null) return;
        Texture2D house = GetHouseTexture();
        Texture2D ring = GetRingTexture();
        if (house == null) return;

        HouseSupplyFacePulse oldPulse = root.GetComponent<HouseSupplyFacePulse>();
        if (oldPulse != null)
            Object.Destroy(oldPulse);
        DestroyNamedChild(root, FaceRootName);
        DestroyNamedChild(root, GlowRootName);

        float span = LocalFaceSpan(root);
        float houseSize = HouseIconSize * span;
        float ringSize = HouseRingSize * span;
        GameUtils.ApplyBlockFaceDecals(root, FaceRootName, house, houseSize, 0.018f);
        ForceDecalScale(root, FaceRootName, houseSize);
        TintHouseFaceInk(root);
        if (ring != null)
        {
            GameUtils.ApplyBlockFaceDecals(root, GlowRootName, ring, ringSize, 0.028f);
            ForceDecalScale(root, GlowRootName, ringSize);
        }
        Cube cube = root.GetComponent<Cube>();
        if (cube != null)
        {
            cube.houseStamped = true;
            cube.goldCoinStamped = false;
        }
        GoldLaneRound.ClearFromBlock(root.gameObject);

        Transform glow = GameUtils.FindDirectChild(root, GlowRootName);
        if (glow != null)
        {
            HouseSupplyFacePulse pulse = glow.GetComponent<HouseSupplyFacePulse>();
            if (pulse == null) pulse = glow.gameObject.AddComponent<HouseSupplyFacePulse>();
            pulse.Bind(glow, ring);
        }
    }

    static void DestroyNamedChild(Transform parent, string name)
    {
        Transform t = GameUtils.FindDirectChild(parent, name);
        if (t == null) return;
        t.name = name + "_old";
        Object.Destroy(t.gameObject);
    }

    static void ForceDecalScale(Transform block, string rootName, float size)
    {
        Transform t = GameUtils.FindDirectChild(block, rootName);
        if (t == null) return;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform face = t.GetChild(i);
            if (face == null) continue;
            face.localScale = new Vector3(size, size, size);
        }
    }

    static float LocalFaceSpan(Transform block)
    {
        Renderer[] rs = GameUtils.GetBlockVisualRenderers(block);
        float max = 0f;
        if (rs != null)
        {
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Vector3 e = mf.sharedMesh.bounds.extents;
                Vector3 lossy = r.transform.lossyScale;
                Vector3 blockLossy = block.lossyScale;
                float world = Mathf.Max(
                    e.x * 2f * Mathf.Abs(lossy.x),
                    e.y * 2f * Mathf.Abs(lossy.y),
                    e.z * 2f * Mathf.Abs(lossy.z));
                float local = world / Mathf.Max(0.001f, Mathf.Abs(blockLossy.x));
                if (local > max)
                    max = local;
            }
        }
        return max > 0.2f ? max : 1f;
    }

    public static void StampExistingBoard()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null) return;
        StampLanded(pc.blocks);
    }

    public static bool IsClearPopping(GameObject block)
    {
        return block != null && popping.Contains(block);
    }

    public static bool IsHouseClearBlock(GameObject block)
    {
        return IsStamped(block) || IsClearPopping(block);
    }

    public static void PlayClearPopVisual(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
            TryBeginClearPop(blocks[i]);
    }

    public static void ReturnClearedBlock(GameObject block)
    {
        if (block == null) return;
        if (popping.Contains(block))
        {
            readyToPool.Add(block);
            return;
        }
        if (TryBeginClearPop(block))
        {
            readyToPool.Add(block);
            return;
        }
        PlayBlockPool.ReturnCube(block);
    }

    static bool TryBeginClearPop(GameObject block)
    {
        if (block == null || popping.Contains(block)) return false;
        if (!IsStamped(block)) return false;
        popping.Add(block);
        DOTween.Kill(block.transform, ClearPopTweenId);
        block.transform.DOScale(ClearPopScale, ClearPopDuration)
            .SetEase(Ease.OutBack)
            .SetId(ClearPopTweenId)
            .SetUpdate(true)
            .SetTarget(block.transform)
            .OnComplete(() => FinishClearPop(block));
        return true;
    }

    static void FinishClearPop(GameObject block)
    {
        popping.Remove(block);
        if (!readyToPool.Remove(block))
            return;
        if (block == null) return;
        DOTween.Kill(block.transform, ClearPopTweenId);
        block.transform.localScale = Vector3.one;
        PlayBlockPool.ReturnCube(block);
    }

    static void KillClearPops()
    {
        var list = new List<GameObject>(popping);
        popping.Clear();
        for (int i = 0; i < list.Count; i++)
        {
            GameObject b = list[i];
            if (b == null) continue;
            DOTween.Kill(b.transform, ClearPopTweenId);
            b.transform.localScale = Vector3.one;
            if (readyToPool.Contains(b))
                PlayBlockPool.ReturnCube(b);
        }
        readyToPool.Clear();
    }

    public static void ClearFromBlock(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.houseStamped = false;
        HouseSupplyFacePulse pulse = block.GetComponent<HouseSupplyFacePulse>();
        if (pulse != null)
            Object.Destroy(pulse);
        Transform glowPulse = GameUtils.FindDirectChild(block.transform, GlowRootName);
        if (glowPulse != null)
        {
            HouseSupplyFacePulse gp = glowPulse.GetComponent<HouseSupplyFacePulse>();
            if (gp != null)
                Object.Destroy(gp);
        }
        Transform root = GameUtils.FindDirectChild(block.transform, FaceRootName);
        if (root != null)
            root.gameObject.SetActive(false);
        Transform glow = GameUtils.FindDirectChild(block.transform, GlowRootName);
        if (glow != null)
            glow.gameObject.SetActive(false);
    }

    public static void ConsumeStamped(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube != null && cube.houseStamped)
                cube.houseStamped = false;
        }
    }

    public static Vector3 HudFlyWorld(GameObject block)
    {
        if (block == null) return Vector3.zero;
        Camera cam = Camera.main;
        Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
        Transform house = block.transform.Find(FaceRootName);
        if (house != null && house.gameObject.activeInHierarchy)
        {
            Vector3 best = house.position;
            float bestD = float.MaxValue;
            bool any = false;
            for (int i = 0; i < house.childCount; i++)
            {
                Transform c = house.GetChild(i);
                if (c == null || !c.gameObject.activeSelf) continue;
                float d = (c.position - camPos).sqrMagnitude;
                if (!any || d < bestD)
                {
                    bestD = d;
                    best = c.position;
                    any = true;
                }
            }
            if (any) return best;
        }
        return GoldLaneRound.HudFlyWorld(block);
    }

    public static Sprite GetHouseSprite()
    {
        Texture2D tex = GetUiTexture();
        if (tex == null) return null;
        if (s_uiSprite != null && s_uiSprite.texture == tex)
            return s_uiSprite;
        if (s_uiSprite != null)
            Object.Destroy(s_uiSprite);
        s_uiSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s_uiSprite.name = "HouseSupplyUiIcon_v" + IconVersion;
        return s_uiSprite;
    }

    public static void Prewarm()
    {
        GetHouseSprite();
        GetHouseFaceSprite();
        GetRingTexture();
    }

    public static IEnumerator CoPrewarm()
    {
        GetHouseSprite();
        GetHouseFaceSprite();
        GetRingTexture();
        yield break;
    }

    public static Sprite GetHouseFaceSprite()
    {
        Texture2D tex = GetHouseTexture();
        if (tex == null) return null;
        if (s_faceSprite != null && s_faceSprite.texture == tex)
            return s_faceSprite;
        if (s_faceSprite != null)
            Object.Destroy(s_faceSprite);
        s_faceSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s_faceSprite.name = "HouseSupplyFaceIcon_v" + IconVersion;
        return s_faceSprite;
    }

    public static Texture2D GetHouseTexture()
    {
        string bakedName = "HouseSupplyFaceInk_v" + IconVersion;
        if (s_tex != null && s_tex.name == bakedName)
            return s_tex;
        if (s_tex != null && !s_texFromResource)
            Object.Destroy(s_tex);
        if (s_faceSprite != null)
        {
            Object.Destroy(s_faceSprite);
            s_faceSprite = null;
        }

        Texture2D src = Resources.Load<Texture2D>(FaceResource);
        if (src == null)
            src = Resources.Load<Texture2D>(IconResource);
        if (src == null)
        {
            Debug.LogWarning("[HouseSupplyPad] 找不到贴图 Resources/" + FaceResource);
            s_tex = null;
            s_texFromResource = false;
            return null;
        }

        Texture2D baked = BakeHouseInk(src, bakedName);
        if (baked == null)
        {
            src.wrapMode = TextureWrapMode.Clamp;
            src.filterMode = FilterMode.Bilinear;
            s_tex = src;
            s_texFromResource = true;
            return s_tex;
        }

        s_tex = baked;
        s_texFromResource = false;
        return s_tex;
    }

    static Texture2D BakeHouseInk(Texture2D src, string name)
    {
        if (src == null) return null;
        Color32[] srcPx;
        try
        {
            srcPx = src.GetPixels32();
        }
        catch (UnityException)
        {
            return null;
        }

        int w = src.width;
        int h = src.height;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[srcPx.Length];
        byte ink = (byte)Mathf.RoundToInt(HouseInk.r * 255f);
        for (int i = 0; i < srcPx.Length; i++)
        {
            byte a = srcPx[i].a;
            px[i] = a > 8 ? new Color32(ink, ink, ink, a) : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return tex;
    }

    static void TintHouseFaceInk(Transform blockRoot)
    {
        Transform face = GameUtils.FindDirectChild(blockRoot, FaceRootName);
        if (face == null) return;
        MeshRenderer[] mrs = face.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < mrs.Length; i++)
        {
            Material m = mrs[i] != null ? mrs[i].sharedMaterial : null;
            if (m == null) continue;
            if (m.HasProperty("_Color")) m.SetColor("_Color", HouseInk);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", HouseInk);
            m.color = HouseInk;
        }
    }

    static Texture2D GetUiTexture()
    {
        if (s_uiTex != null)
            return s_uiTex;
        Texture2D src = Resources.Load<Texture2D>(IconResource);
        if (src == null)
        {
            Debug.LogWarning("[HouseSupplyPad] 找不到 UI 贴图 Resources/" + IconResource);
            return null;
        }
        src.wrapMode = TextureWrapMode.Clamp;
        src.filterMode = FilterMode.Bilinear;
        s_uiTex = src;
        return s_uiTex;
    }

    static Texture2D GetRingTexture()
    {
        if (s_ringTex != null)
            return s_ringTex;
        const int px = 256;
        s_ringTex = new Texture2D(px, px, TextureFormat.RGBA32, false)
        {
            name = "HouseSupplyRing_v1",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color32[] cols = new Color32[px * px];
        for (int y = 0; y < px; y++)
        {
            float v = (y + 0.5f) / px;
            for (int x = 0; x < px; x++)
            {
                float u = (x + 0.5f) / px;
                float dx = u - 0.5f;
                float dy = v - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                const float mid = 0.40f;
                float dist = Mathf.Abs(d - mid);
                if (d > 0.50f || d < 0.24f)
                {
                    cols[y * px + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float stroke = 1f - Smooth01(dist / 0.028f);
                float halo = 1f - Smooth01(dist / 0.11f);
                float a = Mathf.Max(stroke, halo * 0.55f);
                if (a < 0.02f)
                    cols[y * px + x] = new Color32(0, 0, 0, 0);
                else
                {
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                    cols[y * px + x] = new Color32(b, b, b, b);
                }
            }
        }
        s_ringTex.SetPixels32(cols);
        s_ringTex.Apply(false, false);
        return s_ringTex;
    }

    static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    static Mesh GetQuadMesh()
    {
        if (s_quad != null) return s_quad;
        s_quad = new Mesh { name = "HouseSupplyQuad" };
        s_quad.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f)
        };
        s_quad.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        };
        s_quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        s_quad.RecalculateNormals();
        s_quad.RecalculateBounds();
        return s_quad;
    }

    static void SpawnFloor()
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
        Sprite sprite = GetHouseFaceSprite();
        Texture2D ring = GetRingTexture();
        if (sprite == null) return;
        for (int i = 0; i < pads.Count; i++)
        {
            Vector3 pos = new Vector3(pads[i].x + CellCenterOffset, FloorY, pads[i].z + CellCenterOffset);
            if (ring != null)
            {
                var ringGo = new GameObject("HouseRing");
                ringGo.layer = layer;
                ringGo.transform.SetParent(s_floorRoot, false);
                ringGo.transform.position = pos + Vector3.up * (IconLift - 0.004f);
                ringGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                ringGo.transform.localScale = new Vector3(HouseRingSize, HouseRingSize, 1f);
                var mf = ringGo.AddComponent<MeshFilter>();
                mf.sharedMesh = GetQuadMesh();
                var mr = ringGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = CubeParticleBurstFx.MakeBloomStampMat(ring);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sortingOrder = 119;
                ringGo.AddComponent<HouseSupplyFloorPulse>().Bind(mr);
            }

            var icon = new GameObject("HouseIcon");
            icon.layer = layer;
            icon.transform.SetParent(s_floorRoot, false);
            icon.transform.position = pos + Vector3.up * IconLift;
            icon.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float w = sprite.rect.width / Mathf.Max(1f, sprite.pixelsPerUnit);
            float s = HouseIconSize / Mathf.Max(0.01f, w);
            icon.transform.localScale = new Vector3(s, s, s);
            var sr = icon.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = HouseInk;
            sr.sortingOrder = 120;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
        }
    }
}

public sealed class HouseSupplyFacePulse : MonoBehaviour
{
    static readonly Color RingGreen = new Color(0.04f, 1f, 0.12f, 1f);
    const float PeakLum = 22f;
    const float DimLum = 4.2f;

    readonly List<MeshRenderer> rings = new List<MeshRenderer>(8);
    readonly List<Transform> faces = new List<Transform>(8);
    readonly List<Vector3> baseScale = new List<Vector3>(8);
    Material glowMat;

    Color tint = RingGreen;
    bool scalePulse = true;

    public void Bind(Transform glowRoot, Texture ringTex)
    {
        Bind(glowRoot, ringTex, RingGreen, true);
    }

    public void Bind(Transform glowRoot, Texture ringTex, Color color)
    {
        Bind(glowRoot, ringTex, color, true);
    }

    public void Bind(Transform glowRoot, Texture ringTex, Color color, bool pulseScale)
    {
        tint = color;
        scalePulse = pulseScale;
        rings.Clear();
        faces.Clear();
        baseScale.Clear();
        if (glowMat != null)
        {
            Destroy(glowMat);
            glowMat = null;
        }
        if (glowRoot == null || ringTex == null) return;

        glowMat = CubeParticleBurstFx.MakeBloomStampMat(ringTex);
        ApplyRingColor(glowMat, tint, DimLum);
        glowRoot.GetComponentsInChildren(true, rings);
        for (int i = 0; i < rings.Count; i++)
        {
            MeshRenderer mr = rings[i];
            if (mr == null) continue;
            mr.sharedMaterial = glowMat;
            mr.enabled = true;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        for (int i = 0; i < glowRoot.childCount; i++)
        {
            Transform face = glowRoot.GetChild(i);
            if (face == null) continue;
            faces.Add(face);
            baseScale.Add(face.localScale);
        }
    }

    void OnDestroy()
    {
        if (glowMat != null)
        {
            Destroy(glowMat);
            glowMat = null;
        }
    }

    void LateUpdate()
    {
        if (glowMat == null) return;

        float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        float flash = breath * breath;

        Color c = tint;
        float targetLum = Mathf.Lerp(DimLum, PeakLum, flash);
        ApplyRingColor(glowMat, c, targetLum);

        if (!scalePulse) return;
        float s = 0.94f + 0.10f * breath;
        for (int i = 0; i < faces.Count; i++)
        {
            if (faces[i] == null) continue;
            faces[i].localScale = baseScale[i] * s;
        }
    }

    static void ApplyRingColor(Material mat, Color c, float targetLum)
    {
        if (mat == null) return;
        c.a = 1f;
        float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        if (lum < 0.04f) lum = 0.04f;
        float scale = targetLum / lum;
        c.r *= scale;
        c.g *= scale;
        c.b *= scale;
        mat.SetColor("_Color", c);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        mat.color = c;
    }
}

public sealed class HouseSupplyFloorPulse : MonoBehaviour
{
    static readonly Color RingGreen = new Color(0.04f, 1f, 0.12f, 1f);
    const float PeakLum = 22f;
    const float DimLum = 4.2f;

    MeshRenderer ring;
    Material glowMat;
    Vector3 baseScale = Vector3.one;

    public void Bind(MeshRenderer mr)
    {
        ring = mr;
        if (ring == null) return;
        glowMat = ring.sharedMaterial;
        baseScale = transform.localScale;
    }

    void LateUpdate()
    {
        if (glowMat == null) return;
        float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        float flash = breath * breath;
        Color c = RingGreen;
        c.a = 1f;
        float targetLum = Mathf.Lerp(DimLum, PeakLum, flash);
        float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        if (lum < 0.04f) lum = 0.04f;
        float scale = targetLum / lum;
        c.r *= scale;
        c.g *= scale;
        c.b *= scale;
        glowMat.SetColor("_Color", c);
        if (glowMat.HasProperty("_BaseColor")) glowMat.SetColor("_BaseColor", c);
        glowMat.color = c;
        transform.localScale = baseScale * (0.94f + 0.10f * breath);
    }
}
