using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 回收三角：中间实心三角，外面空心辉光三角。
/// 第二章第一节是落位，落到格子上才盖回收贴图。
/// </summary>
public static class GoldRecycleFace
{
    public const string RootName = "GoldRecycleFace";
    public const string GlowRootName = "GoldRecycleFaceGlow";
    public const string SpinRootName = "GoldRecycleFaceSpin";
    const string FloorRootName = "GoldRecycleFloor";
    const float CellCenterOffset = -0.5f;
    const float FloorY = 0.12f;
    const float IconLift = 0.08f;
    const float FloorIconSize = 0.38f;
    const float FloorRingSize = 0.72f;

    const string TexVer = "v9";
    const int StampPx = 256;
    const float BlackSize = 0.38f;
    const float RingSize = 0.82f;
    const float Sqrt3Over2 = 0.8660254f;

    const string PrefPeak = "GoldRecycle.PeakLum";
    const string PrefDim = "GoldRecycle.DimLum";
    const string PrefInnerR = "GoldRecycle.InnerR";
    const string PrefInnerG = "GoldRecycle.InnerG";
    const string PrefInnerB = "GoldRecycle.InnerB";
    const string PrefOuterR = "GoldRecycle.OuterR";
    const string PrefOuterG = "GoldRecycle.OuterG";
    const string PrefOuterB = "GoldRecycle.OuterB";

    public static float PeakLum = 24f;
    public static float DimLum = 1.2f;
    public static Color InnerColor = new Color(0f, 0f, 0f, 1f);
    public static Color OuterColor = new Color(0.45f, 0.92f, 1f, 1f);

    static Texture2D s_coreTex;
    static Texture2D s_glowTex;
    static Sprite s_coreSprite;
    static Sprite s_glowSprite;
    static bool s_prefsLoaded;
    static readonly List<(int x, int z)> pads = new List<(int x, int z)>();
    static Transform s_floorRoot;
    static Mesh s_quad;
    public static bool Active { get; private set; }

    public static void LoadPrefs()
    {
        if (s_prefsLoaded) return;
        s_prefsLoaded = true;
        PeakLum = PlayerPrefs.GetFloat(PrefPeak, PeakLum);
        DimLum = PlayerPrefs.GetFloat(PrefDim, DimLum);
        InnerColor = new Color(
            PlayerPrefs.GetFloat(PrefInnerR, InnerColor.r),
            PlayerPrefs.GetFloat(PrefInnerG, InnerColor.g),
            PlayerPrefs.GetFloat(PrefInnerB, InnerColor.b),
            1f);
        OuterColor = new Color(
            PlayerPrefs.GetFloat(PrefOuterR, OuterColor.r),
            PlayerPrefs.GetFloat(PrefOuterG, OuterColor.g),
            PlayerPrefs.GetFloat(PrefOuterB, OuterColor.b),
            1f);
    }

    public static void SavePrefs()
    {
        PlayerPrefs.SetFloat(PrefPeak, PeakLum);
        PlayerPrefs.SetFloat(PrefDim, DimLum);
        PlayerPrefs.SetFloat(PrefInnerR, InnerColor.r);
        PlayerPrefs.SetFloat(PrefInnerG, InnerColor.g);
        PlayerPrefs.SetFloat(PrefInnerB, InnerColor.b);
        PlayerPrefs.SetFloat(PrefOuterR, OuterColor.r);
        PlayerPrefs.SetFloat(PrefOuterG, OuterColor.g);
        PlayerPrefs.SetFloat(PrefOuterB, OuterColor.b);
        PlayerPrefs.Save();
    }

    public static bool TryStampOneInitial(IList<GameObject> blocks)
    {
        return false;
    }

    public static void Begin()
    {
        Clear();
        if (EndlessMode.Active)
            return;
        int n = ChapterUtil.RecyclePadCount;
        if (n <= 0)
            return;
        LoadPrefs();
        if (ChapterUtil.IsEarlyChapter34SpecialLevel())
            PickPadsFromExistingBoard(n);
        else
            PickScatteredPads(n);
        if (pads.Count == 0)
            return;
        Active = true;
        SpawnFloor();
        StampExistingBoard();
    }

    public static void Clear()
    {
        Active = false;
        pads.Clear();
        if (s_floorRoot != null)
        {
            Object.Destroy(s_floorRoot.gameObject);
            s_floorRoot = null;
        }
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

    public static bool MatchesPad(Vector3 worldPos)
    {
        return OccupiesCell(Mathf.RoundToInt(worldPos.x), Mathf.RoundToInt(worldPos.z));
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
                if (HouseSupplyPad.OccupiesCell(x, z))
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
            if (HouseSupplyPad.OccupiesCell(x, z)) continue;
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
            if (cube != null && (cube.goldCoinStamped || cube.houseStamped))
                continue;
            if (cube != null && cube.goldRecycleStamped)
                continue;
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
                ApplyToBlock(b.GetComponent<Cube>());
            }
        });
    }

    public static void StampExistingBoard()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null) return;
        StampLanded(pc.blocks);
    }

    public static bool AnyStamped(IList<GameObject> blocks)
    {
        if (blocks == null) return false;
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] == null) continue;
            Cube c = blocks[i].GetComponent<Cube>();
            if (c != null && c.goldRecycleStamped) return true;
        }
        return false;
    }

    public static void ApplyToBlock(Cube cube)
    {
        if (cube == null) return;
        LoadPrefs();
        EnsureTextures();
        if (s_coreTex == null || s_glowTex == null) return;

        Transform root = cube.transform;
        cube.goldRecycleStamped = true;
        cube.goldCoinStamped = false;

        DestroyNamedChild(root, RootName);
        DestroyNamedChild(root, GlowRootName);
        DestroyNamedChild(root, SpinRootName);

        GameUtils.ApplyBlockFaceDecals(root, RootName, s_coreTex, BlackSize, 0.018f);
        GameUtils.ApplyBlockFaceDecals(root, GlowRootName, s_glowTex, RingSize, 0.028f);

        GoldRecycleFacePulse pulse = root.GetComponent<GoldRecycleFacePulse>();
        if (pulse == null) pulse = root.gameObject.AddComponent<GoldRecycleFacePulse>();
        pulse.Bind(
            GameUtils.FindDirectChild(root, RootName),
            GameUtils.FindDirectChild(root, GlowRootName),
            s_glowTex);
    }

    public static void ClearFromBlock(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.goldRecycleStamped = false;
        ClearFromBlock(block.transform);
    }

    public static void ClearFromBlock(Transform blockRoot)
    {
        if (blockRoot == null) return;
        GoldRecycleFacePulse pulse = blockRoot.GetComponent<GoldRecycleFacePulse>();
        if (pulse != null) Object.Destroy(pulse);
        DestroyNamedChild(blockRoot, RootName);
        DestroyNamedChild(blockRoot, GlowRootName);
        DestroyNamedChild(blockRoot, SpinRootName);
    }

    static void DestroyNamedChild(Transform parent, string name)
    {
        Transform t = GameUtils.FindDirectChild(parent, name);
        if (t == null) return;
        t.name = name + "_old";
        Object.Destroy(t.gameObject);
    }

    static void EnsureTextures()
    {
        if (s_coreTex != null && s_coreTex.name == "GoldRecycleCore_" + TexVer
            && s_glowTex != null && s_glowTex.name == "GoldRecycleTri_" + TexVer)
            return;
        s_coreTex = BuildTex("GoldRecycleCore_" + TexVer, SampleCore);
        s_glowTex = BuildTex("GoldRecycleTri_" + TexVer, SampleOutline);
    }

    static Texture2D BuildTex(string name, System.Func<float, float, Color32> sample)
    {
        Texture2D tex = new Texture2D(StampPx, StampPx, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color32[] px = new Color32[StampPx * StampPx];
        for (int y = 0; y < StampPx; y++)
        {
            float v = (y + 0.5f) / StampPx;
            for (int x = 0; x < StampPx; x++)
            {
                float u = (x + 0.5f) / StampPx;
                px[y * StampPx + x] = sample(u, v);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return tex;
    }

    public static Sprite GetCoreSprite()
    {
        LoadPrefs();
        EnsureTextures();
        if (s_coreSprite == null && s_coreTex != null)
            s_coreSprite = Sprite.Create(
                s_coreTex,
                new Rect(0f, 0f, s_coreTex.width, s_coreTex.height),
                new Vector2(0.5f, 0.5f),
                100f);
        return s_coreSprite;
    }

    public static Sprite GetGlowSprite()
    {
        LoadPrefs();
        EnsureTextures();
        if (s_glowSprite == null && s_glowTex != null)
            s_glowSprite = Sprite.Create(
                s_glowTex,
                new Rect(0f, 0f, s_glowTex.width, s_glowTex.height),
                new Vector2(0.5f, 0.5f),
                100f);
        return s_glowSprite;
    }

    static Color32 SampleCore(float u, float v)
    {
        float d = SdEquilateral(u, v, 0.44f);
        if (d > 0.04f) return new Color32(0, 0, 0, 0);
        float a = 1f - Smooth01(d / 0.04f);
        return new Color(1f, 1f, 1f, a);
    }

    static Color32 SampleOutline(float u, float v)
    {
        float d = SdEquilateral(u, v, 0.46f);
        const float mid = -0.055f;
        float dist = Mathf.Abs(d - mid);
        if (d > 0.08f || d < -0.18f) return new Color32(0, 0, 0, 0);
        float stroke = 1f - Smooth01(dist / 0.038f);
        float halo = 1f - Smooth01(dist / 0.12f);
        float a = Mathf.Max(stroke, halo * 0.55f);
        if (a < 0.02f) return new Color32(0, 0, 0, 0);
        return new Color(a, a, a, a);
    }

    static float SdEquilateral(float u, float v, float radius)
    {
        const float cx = 0.5f;
        const float cy = 0.48f;
        Vector2 a = new Vector2(cx, cy + radius);
        Vector2 b = new Vector2(cx - radius * Sqrt3Over2, cy - radius * 0.5f);
        Vector2 c = new Vector2(cx + radius * Sqrt3Over2, cy - radius * 0.5f);
        return SdTriangle(u, v, a, b, c);
    }

    static float SdTriangle(float px, float py, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0;
        Vector2 e1 = p2 - p1;
        Vector2 e2 = p0 - p2;
        Vector2 v0 = new Vector2(px, py) - p0;
        Vector2 v1 = new Vector2(px, py) - p1;
        Vector2 v2 = new Vector2(px, py) - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        float dx = Mathf.Min(Mathf.Min(Vector2.Dot(pq0, pq0), Vector2.Dot(pq1, pq1)), Vector2.Dot(pq2, pq2));
        float dy = Mathf.Min(
            Mathf.Min(s * (v0.x * e0.y - v0.y * e0.x), s * (v1.x * e1.y - v1.y * e1.x)),
            s * (v2.x * e2.y - v2.y * e2.x));
        return -Mathf.Sqrt(dx) * Mathf.Sign(dy);
    }

    static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    static Mesh GetQuadMesh()
    {
        if (s_quad != null) return s_quad;
        s_quad = new Mesh { name = "GoldRecycleQuad" };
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
        EnsureTextures();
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
        Sprite core = GetCoreSprite();
        Texture2D ring = s_glowTex;
        if (core == null && ring == null) return;
        for (int i = 0; i < pads.Count; i++)
        {
            Vector3 pos = new Vector3(pads[i].x + CellCenterOffset, FloorY, pads[i].z + CellCenterOffset);
            if (ring != null)
            {
                var ringGo = new GameObject("RecycleRing");
                ringGo.layer = layer;
                ringGo.transform.SetParent(s_floorRoot, false);
                ringGo.transform.position = pos + Vector3.up * (IconLift - 0.004f);
                ringGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                ringGo.transform.localScale = new Vector3(FloorRingSize, FloorRingSize, 1f);
                var mf = ringGo.AddComponent<MeshFilter>();
                mf.sharedMesh = GetQuadMesh();
                var mr = ringGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = CubeParticleBurstFx.MakeBloomStampMat(ring);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sortingOrder = 119;
                ringGo.AddComponent<GoldRecycleFloorPulse>().Bind(mr);
            }
            if (core == null) continue;
            var icon = new GameObject("RecycleIcon");
            icon.layer = layer;
            icon.transform.SetParent(s_floorRoot, false);
            icon.transform.position = pos + Vector3.up * IconLift;
            icon.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float w = core.rect.width / Mathf.Max(1f, core.pixelsPerUnit);
            float s = FloorIconSize / Mathf.Max(0.01f, w);
            icon.transform.localScale = new Vector3(s, s, s);
            var sr = icon.AddComponent<SpriteRenderer>();
            sr.sprite = core;
            sr.color = Color.white;
            sr.sortingOrder = 120;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
        }
    }
}

public sealed class GoldRecycleFacePulse : MonoBehaviour
{
    readonly List<MeshRenderer> cores = new List<MeshRenderer>(8);
    readonly List<MeshRenderer> rings = new List<MeshRenderer>(8);
    readonly List<Transform> faces = new List<Transform>(8);
    readonly List<Vector3> baseScale = new List<Vector3>(8);
    Material glowMat;
    Material coreMat;

    public void Bind(Transform coreRoot, Transform glowRoot, Texture ringTex)
    {
        cores.Clear();
        rings.Clear();
        faces.Clear();
        baseScale.Clear();
        if (glowMat != null)
        {
            Destroy(glowMat);
            glowMat = null;
        }
        if (coreMat != null)
        {
            Destroy(coreMat);
            coreMat = null;
        }
        if (glowRoot == null || ringTex == null) return;

        if (coreRoot != null)
            coreRoot.GetComponentsInChildren(true, cores);
        BindCoreTint();

        glowMat = CubeParticleBurstFx.MakeBloomStampMat(ringTex);
        glowRoot.GetComponentsInChildren(true, rings);
        for (int i = 0; i < rings.Count; i++)
        {
            MeshRenderer mr = rings[i];
            if (mr == null) continue;
            mr.sharedMaterial = glowMat;
            mr.enabled = true;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
        if (coreMat != null)
        {
            Destroy(coreMat);
            coreMat = null;
        }
    }

    void BindCoreTint()
    {
        Material src = null;
        for (int i = 0; i < cores.Count; i++)
        {
            if (cores[i] != null && cores[i].sharedMaterial != null)
            {
                src = cores[i].sharedMaterial;
                break;
            }
        }
        if (src == null) return;
        coreMat = new Material(src) { name = "GoldRecycleCoreTint" };
        ApplyInnerColor();
        for (int i = 0; i < cores.Count; i++)
        {
            MeshRenderer mr = cores[i];
            if (mr == null) continue;
            mr.sharedMaterial = coreMat;
        }
    }

    void ApplyInnerColor()
    {
        if (coreMat == null) return;
        Color inner = GoldRecycleFace.InnerColor;
        inner.a = 1f;
        if (coreMat.HasProperty("_Color")) coreMat.SetColor("_Color", inner);
        if (coreMat.HasProperty("_BaseColor")) coreMat.SetColor("_BaseColor", inner);
        coreMat.color = inner;
    }

    void LateUpdate()
    {
        if (glowMat == null) return;

        ApplyInnerColor();

        float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        float flash = breath * breath;

        Color c = GoldRecycleFace.OuterColor;
        c.a = 1f;
        float flashLum = Mathf.Max(0.1f, GoldRecycleFace.PeakLum);
        float dimLum = Mathf.Max(0f, GoldRecycleFace.DimLum);
        float targetLum = Mathf.Lerp(dimLum, flashLum, flash);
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

public sealed class GoldRecycleFloorPulse : MonoBehaviour
{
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
        Color c = GoldRecycleFace.OuterColor;
        c.a = 1f;
        float flashLum = Mathf.Max(0.1f, GoldRecycleFace.PeakLum);
        float dimLum = Mathf.Max(0f, GoldRecycleFace.DimLum);
        float targetLum = Mathf.Lerp(dimLum, flashLum, flash);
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
