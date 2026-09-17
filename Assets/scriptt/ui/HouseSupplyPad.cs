using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 房子补给。第六/七关是落位；第二章第一节开局直接盖 1 个补给块。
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
    const int IconVersion = 6;
    const string IconResource = "UI/house_supply_icon";

    static Transform s_floorRoot;
    static Texture2D s_tex;
    static Texture2D s_ringTex;
    static Sprite s_sprite;
    static Mesh s_quad;
    static bool s_texFromResource;
    static readonly HashSet<GameObject> popping = new HashSet<GameObject>();
    static readonly HashSet<GameObject> readyToPool = new HashSet<GameObject>();
    const string ClearPopTweenId = "HouseClearPop";
    const float ClearPopScale = 2f;
    const float ClearPopDuration = 0.24f;

    public static bool Active { get; private set; }

    /// <summary>第二章第一节：在开局盘面上盖 1 个技能补给块，不是落位。</summary>
    public static bool TryStampOneInitial(IList<GameObject> blocks)
    {
        if (!ChapterUtil.IsChapter2Section1)
            return false;
        if (blocks == null || blocks.Count == 0) return false;

        List<GameObject> pool = new List<GameObject>(blocks.Count);
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Cube c = b.GetComponent<Cube>();
            if (c == null) continue;
            if (c.goldCoinStamped || c.goldRecycleStamped || c.houseStamped)
                continue;
            pool.Add(b);
        }
        if (pool.Count == 0) return false;

        GameObject pick = pool[Random.Range(0, pool.Count)];
        var hits = new List<GameObject> { pick };
        GameUtils.StampWithFlash(hits, () =>
        {
            if (pick == null) return;
            ApplyStamp(pick.transform);
        });
        return true;
    }

    public static void Begin()
    {
        Clear();
        if (EndlessMode.Active)
            return;
        if (StatusContant.levelIndex == 6)
            pads.Add((PadX, PadZ));
        else if (StatusContant.levelIndex == 7)
            PickLevel7Pads(2);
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

    public static bool MatchesPad(Vector3 worldPos)
    {
        if (!Active || pads.Count == 0) return false;
        int x = Mathf.RoundToInt(worldPos.x);
        int z = Mathf.RoundToInt(worldPos.z);
        for (int i = 0; i < pads.Count; i++)
        {
            if (pads[i].x == x && pads[i].z == z)
                return true;
        }
        return false;
    }

    static void PickLevel7Pads(int count)
    {
        pads.Clear();
        var pool = new List<(int x, int z)>(100);
        for (int x = GoldLaneRound.MinCoord; x <= GoldLaneRound.MaxCoord; x++)
        {
            for (int z = GoldLaneRound.MinCoord; z <= GoldLaneRound.MaxCoord; z++)
            {
                if (GoldLaneRound.OccupiesCell(x, z))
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
        if (ring != null)
        {
            GameUtils.ApplyBlockFaceDecals(root, GlowRootName, ring, ringSize, 0.028f);
            ForceDecalScale(root, GlowRootName, ringSize);
        }
        Cube cube = root.GetComponent<Cube>();
        if (cube != null)
            cube.houseStamped = true;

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
        Texture2D tex = GetHouseTexture();
        if (tex == null) return null;
        if (s_sprite != null && s_sprite.texture == tex)
            return s_sprite;
        if (s_sprite != null)
            Object.Destroy(s_sprite);
        s_sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s_sprite.name = "HouseSupplyIcon_v" + IconVersion;
        return s_sprite;
    }

    public static void Prewarm()
    {
        GetHouseSprite();
        GetRingTexture();
    }

    public static IEnumerator CoPrewarm()
    {
        GetHouseSprite();
        GetRingTexture();
        yield break;
    }

    public static Texture2D GetHouseTexture()
    {
        if (s_tex != null && s_texFromResource)
            return s_tex;
        if (s_tex != null && !s_texFromResource)
            Object.Destroy(s_tex);
        if (s_sprite != null)
        {
            Object.Destroy(s_sprite);
            s_sprite = null;
        }

        Texture2D src = Resources.Load<Texture2D>(IconResource);
        if (src == null)
        {
            Debug.LogWarning("[HouseSupplyPad] 找不到贴图 Resources/" + IconResource);
            s_tex = null;
            s_texFromResource = false;
            return null;
        }

        src.wrapMode = TextureWrapMode.Clamp;
        src.filterMode = FilterMode.Bilinear;
        s_tex = src;
        s_texFromResource = true;
        return s_tex;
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
        Sprite sprite = GetHouseSprite();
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
            sr.color = Color.white;
            sr.sortingOrder = 120;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
        }
    }
}

public sealed class HouseSupplyFacePulse : MonoBehaviour
{
    static readonly Color RingGreen = new Color(0.18f, 1f, 0.32f, 1f);
    const float PeakLum = 18f;
    const float DimLum = 1.4f;

    readonly List<MeshRenderer> rings = new List<MeshRenderer>(8);
    readonly List<Transform> faces = new List<Transform>(8);
    readonly List<Vector3> baseScale = new List<Vector3>(8);
    Material glowMat;

    public void Bind(Transform glowRoot, Texture ringTex)
    {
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

        float s = 0.94f + 0.10f * breath;
        for (int i = 0; i < faces.Count; i++)
        {
            if (faces[i] == null) continue;
            faces[i].localScale = baseScale[i] * s;
        }
    }
}

public sealed class HouseSupplyFloorPulse : MonoBehaviour
{
    static readonly Color RingGreen = new Color(0.18f, 1f, 0.32f, 1f);
    const float PeakLum = 18f;
    const float DimLum = 1.4f;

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
