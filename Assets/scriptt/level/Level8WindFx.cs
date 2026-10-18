// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第 8 关墙外加速区：像第三章背景那样画出曲线，但方向改成从上往下的发光丝带。
/// </summary>
public class Level8WindFx : MonoBehaviour
{
    public const string RootName = "Level8Wind";

    const float CellVisual = -0.5f;
    const int Samples = 80;
    const int PoolSize = 14;
    const int LiveTarget = 10;
    const float DrawSeconds = 0.5f;
    const float HoldSeconds = 0.12f;
    const float RetractSeconds = 0.38f;
    const float Width = 0.028f;

    static readonly Color Cyan = new Color(0.45f, 1.6f, 1.7f, 1f);
    static readonly Color Yellow = new Color(1.8f, 1.55f, 0.35f, 1f);
    static readonly Color Pink = new Color(1.7f, 0.5f, 1.15f, 1f);
    static readonly Color White = new Color(1.6f, 1.85f, 2.1f, 1f);

    struct Ribbon
    {
        public LineRenderer lr;
        public Vector3[] pts;
        public float birth;
        public float drawSec;
        public Color color;
        public bool used;
    }

    static Level8WindFx instance;
    Transform windRoot;
    Material lineMat;
    readonly Ribbon[] pool = new Ribbon[PoolSize];
    readonly Vector3[] scratch = new Vector3[Samples + 1];
    float nextSpawnAt;
    int spawnCursor;
    float zoneMinX, zoneMaxX, zoneMinZ, zoneMaxZ, zoneYMin, zoneYMax;
    int zoneRing;
    bool accelLatched;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(Level8WindFx));
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<Level8WindFx>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        Detach();
        if (lineMat != null) Destroy(lineMat);
    }

    void LateUpdate()
    {
        if (!Level8PushWall.Active || Level8PushWall.MatchesLevel7Platform)
        {
            accelLatched = false;
            Detach();
            return;
        }

        Transform g1 = Level8PushWall.GroundRoot;
        if (g1 == null)
            return;

        if (windRoot == null || windRoot.parent != g1)
            Attach(g1);

        windRoot.localPosition = Level8PushWall.VisualFollowLocal;
        windRoot.localRotation = Quaternion.identity;
        windRoot.localScale = Vector3.one;

        bool accel = TryCaptureFallingZone();
        if (accel && !accelLatched)
            Level8AccelSfx.Play();
        accelLatched = accel;
        if (!accel)
        {
            HideAllRibbons();
            return;
        }

        int live = CountLive();
        if (live < LiveTarget && Time.time >= nextSpawnAt)
        {
            SpawnRibbon();
            nextSpawnAt = Time.time + 0.07f;
        }

        UpdateRibbons();
    }

    void Attach(Transform g1)
    {
        Detach();
        if (lineMat == null)
            lineMat = MakeAdditiveMat();

        var go = new GameObject(RootName);
        windRoot = go.transform;
        windRoot.SetParent(g1, false);

        for (int i = 0; i < PoolSize; i++)
        {
            var child = new GameObject("Ribbon");
            child.transform.SetParent(windRoot, false);
            var lr = child.AddComponent<LineRenderer>();
            lr.sharedMaterial = lineMat;
            lr.useWorldSpace = false;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
            lr.positionCount = 2;
            lr.enabled = false;
            lr.widthMultiplier = Width;
            lr.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.45f, 1f),
                new Keyframe(1f, 0.9f));
            pool[i] = new Ribbon { lr = lr, pts = new Vector3[Samples + 1], used = false };
        }

        nextSpawnAt = 0f;
    }

    void Detach()
    {
        if (windRoot != null)
        {
            Destroy(windRoot.gameObject);
            windRoot = null;
        }
        accelLatched = false;
        for (int i = 0; i < PoolSize; i++)
            pool[i].used = false;
    }

    void HideAllRibbons()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            pool[i].used = false;
            if (pool[i].lr != null)
                pool[i].lr.enabled = false;
        }
    }

    bool TryCaptureFallingZone()
    {
        if (windRoot == null)
            return false;
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.clones == null || pc.clones.Count == 0)
            return false;
        if (HintOverlayAudio.IsHolding || HouseSupplyUi.IsOpen || PauseMenuUi.IsOpen || SkillUseOverlayUi.IsOpen)
            return false;
        if (StatusContant.GAMESTATUS != 1)
            return false;
        if (Level8PushWall.MaxOutsideRing(pc.clones) <= 0)
            return false;

        bool any = false;
        float minX = 0f, maxX = 0f, minY = 0f, maxY = 0f, minZ = 0f, maxZ = 0f;
        int maxRing = 0;
        for (int i = 0; i < pc.clones.Count; i++)
        {
            GameObject c = pc.clones[i];
            if (c == null)
                continue;
            EncapsulateBlockLocal(c, ref any, ref minX, ref maxX, ref minY, ref maxY, ref minZ, ref maxZ);
            Vector3 w = c.transform.position;
            Level8PushWall.ToBoard(Mathf.RoundToInt(w.x), Mathf.RoundToInt(w.z), out int bx, out int bz);
            int ring = RingOf(bx, bz);
            if (ring > maxRing)
                maxRing = ring;
        }
        if (!any)
            return false;

        const float pad = 0.12f;
        zoneMinX = minX - pad;
        zoneMaxX = maxX + pad;
        zoneMinZ = minZ - pad;
        zoneMaxZ = maxZ + pad;
        zoneYMin = minY;
        zoneYMax = maxY;
        zoneRing = Mathf.Max(1, maxRing);
        return true;
    }

    void EncapsulateBlockLocal(
        GameObject block,
        ref bool any,
        ref float minX, ref float maxX,
        ref float minY, ref float maxY,
        ref float minZ, ref float maxZ)
    {
        bool used = false;
        Renderer[] rs = GameUtils.GetBlockVisualRenderers(block.transform);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                continue;
            Bounds wb = r.bounds;
            Vector3 c = wb.center;
            Vector3 e = wb.extents;
            for (int k = 0; k < 8; k++)
            {
                Vector3 w = c + new Vector3(
                    (k & 1) == 0 ? -e.x : e.x,
                    (k & 2) == 0 ? -e.y : e.y,
                    (k & 4) == 0 ? -e.z : e.z);
                EncapsulateLocalPoint(windRoot.InverseTransformPoint(w), ref any, ref minX, ref maxX, ref minY, ref maxY, ref minZ, ref maxZ);
            }
            used = true;
        }
        if (used)
            return;

        Vector3 lp = windRoot.InverseTransformPoint(block.transform.position);
        lp.x += CellVisual;
        lp.z += CellVisual;
        EncapsulateLocalPoint(lp, ref any, ref minX, ref maxX, ref minY, ref maxY, ref minZ, ref maxZ);
    }

    static void EncapsulateLocalPoint(
        Vector3 lp,
        ref bool any,
        ref float minX, ref float maxX,
        ref float minY, ref float maxY,
        ref float minZ, ref float maxZ)
    {
        if (!any)
        {
            minX = maxX = lp.x;
            minY = maxY = lp.y;
            minZ = maxZ = lp.z;
            any = true;
            return;
        }
        if (lp.x < minX) minX = lp.x;
        if (lp.x > maxX) maxX = lp.x;
        if (lp.y < minY) minY = lp.y;
        if (lp.y > maxY) maxY = lp.y;
        if (lp.z < minZ) minZ = lp.z;
        if (lp.z > maxZ) maxZ = lp.z;
    }

    int CountLive()
    {
        int n = 0;
        for (int i = 0; i < PoolSize; i++)
        {
            if (pool[i].used) n++;
        }
        return n;
    }

    void SpawnRibbon()
    {
        int slot = -1;
        for (int i = 0; i < PoolSize; i++)
        {
            int idx = (spawnCursor + i) % PoolSize;
            if (!pool[idx].used)
            {
                slot = idx;
                break;
            }
        }
        spawnCursor++;
        if (slot < 0)
            return;

        Vector3 cell = new Vector3(
            Random.Range(zoneMinX, zoneMaxX),
            0f,
            Random.Range(zoneMinZ, zoneMaxZ));
        Color col = Color.Lerp(RingColor(zoneRing), White, Random.Range(0.08f, 0.28f));
        BuildPath(cell, zoneRing, pool[slot].pts);

        Ribbon r = pool[slot];
        r.used = true;
        r.birth = Time.time;
        r.drawSec = DrawSeconds * Random.Range(0.85f, 1.12f);
        r.color = col;
        r.lr.enabled = true;
        ApplyRibbonFade(r.lr, col);
        pool[slot] = r;
        ApplySlice(ref pool[slot], 0f, 0.02f);
    }

    static void ApplyRibbonFade(LineRenderer lr, Color col)
    {
        if (lr == null) return;
        Color head = col;
        head.a = 1f;
        Color tail = col;
        tail.a = 0f;
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(tail, 0f),
                new GradientColorKey(head, 0.62f),
                new GradientColorKey(head, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.12f, 0.22f),
                new GradientAlphaKey(0.7f, 0.55f),
                new GradientAlphaKey(1f, 1f)
            });
        lr.colorGradient = g;
    }

    void UpdateRibbons()
    {
        float now = Time.time;
        for (int i = 0; i < PoolSize; i++)
        {
            if (!pool[i].used)
                continue;

            float age = now - pool[i].birth;
            float draw = pool[i].drawSec;
            float head;
            float tail;

            if (age <= draw)
            {
                head = EaseOutCubic(Mathf.Clamp01(age / draw));
                tail = 0f;
            }
            else if (age <= draw + HoldSeconds)
            {
                head = 1f;
                tail = 0f;
            }
            else
            {
                float rt = Mathf.Clamp01((age - draw - HoldSeconds) / RetractSeconds);
                head = 1f;
                tail = EaseInCubic(rt);
                if (rt >= 1f)
                {
                    pool[i].used = false;
                    if (pool[i].lr != null)
                        pool[i].lr.enabled = false;
                    continue;
                }
            }

            ApplySlice(ref pool[i], tail, head);
        }
    }

    void ApplySlice(ref Ribbon r, float fromT, float toT)
    {
        if (r.lr == null || r.pts == null)
            return;
        fromT = Mathf.Clamp01(fromT);
        toT = Mathf.Clamp01(toT);
        if (toT <= fromT + 0.008f)
        {
            r.lr.positionCount = 2;
            Vector3 p = Sample(r.pts, fromT);
            r.lr.SetPosition(0, p);
            r.lr.SetPosition(1, p);
            return;
        }

        int n = Mathf.Max(2, Mathf.CeilToInt((toT - fromT) * Samples) + 1);
        if (n > scratch.Length)
            n = scratch.Length;
        r.lr.positionCount = n;
        for (int i = 0; i < n; i++)
        {
            float t = Mathf.Lerp(fromT, toT, n == 1 ? 0f : i / (float)(n - 1));
            scratch[i] = Sample(r.pts, t);
        }
        r.lr.SetPositions(scratch);
    }

    void BuildPath(Vector3 cell, int ring, Vector3[] pts)
    {
        float yTop = zoneYMax + 2.4f;
        float yBot = Mathf.Max(FloorLocalY() + 0.12f, zoneYMin - 1.1f);

        Vector3 axis = Outward(cell);
        axis = new Vector3(-axis.z, 0f, axis.x);
        if (axis.sqrMagnitude < 0.01f)
            axis = Vector3.right;
        axis.Normalize();

        float cycles = Random.Range(1.6f, 2.4f);
        float amp = Random.Range(0.32f, 0.55f);
        float phase = Random.Range(0f, Mathf.PI * 2f);

        for (int i = 0; i <= Samples; i++)
        {
            float t = i / (float)Samples;
            float y = Mathf.Lerp(yTop, yBot, t);
            float wave = Mathf.Sin(t * cycles * Mathf.PI * 2f + phase) * amp;
            Vector3 p = new Vector3(cell.x, y, cell.z) + axis * wave;
            ClipToAccel(ref p);
            p.y = y;
            pts[i] = p;
        }
    }

    static Vector3 Outward(Vector3 cell)
    {
        Vector3 d = new Vector3(cell.x, 0f, cell.z);
        if (d.sqrMagnitude < 0.01f)
            d = Vector3.right;
        return d.normalized;
    }

    static void ClipToAccel(ref Vector3 p)
    {
        const float InnerLo = -5f;
        const float InnerHi = 5f;
        const float PlatLo = -8f;
        const float PlatHi = 7f;
        p.x = Mathf.Clamp(p.x, PlatLo, PlatHi);
        p.z = Mathf.Clamp(p.z, PlatLo, PlatHi);
        if (p.x <= InnerLo || p.x >= InnerHi || p.z <= InnerLo || p.z >= InnerHi)
            return;
        float dl = p.x - InnerLo;
        float dr = InnerHi - p.x;
        float db = p.z - InnerLo;
        float dt = InnerHi - p.z;
        float m = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(db, dt));
        if (m == dl) p.x = InnerLo;
        else if (m == dr) p.x = InnerHi;
        else if (m == db) p.z = InnerLo;
        else p.z = InnerHi;
    }

    static Vector3 Sample(Vector3[] pts, float t)
    {
        float f = Mathf.Clamp01(t) * Samples;
        int i = Mathf.FloorToInt(f);
        int j = Mathf.Min(Samples, i + 1);
        return Vector3.Lerp(pts[i], pts[j], f - i);
    }

    static float EaseOutCubic(float x)
    {
        x = Mathf.Clamp01(x);
        float u = 1f - x;
        return 1f - u * u * u;
    }

    static float EaseInCubic(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * x;
    }

    static int RingOf(int x, int z)
    {
        int dx = 0;
        int dz = 0;
        if (x < Level8PushWall.WallMinX) dx = Level8PushWall.WallMinX - x;
        else if (x > Level8PushWall.WallMaxX) dx = x - Level8PushWall.WallMaxX;
        if (z < Level8PushWall.WallMinZ) dz = Level8PushWall.WallMinZ - z;
        else if (z > Level8PushWall.WallMaxZ) dz = z - Level8PushWall.WallMaxZ;
        return dx > dz ? dx : dz;
    }

    float FloorLocalY()
    {
        Transform g1 = Level8PushWall.GroundRoot;
        if (g1 == null)
            return 0f;
        return g1.InverseTransformPoint(new Vector3(0f, Level8PushWall.FloorWorldY, 0f)).y;
    }

    static Color RingColor(int ring)
    {
        if (ring <= 1) return Cyan;
        if (ring == 2) return Yellow;
        return Pink;
    }

    static Material MakeAdditiveMat()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var m = new Material(sh);
        Color hdr = new Color(1.8f, 2f, 2.3f, 1f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", hdr);
        if (m.HasProperty("_Color")) m.SetColor("_Color", hdr);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 1f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3100;
        return m;
    }
}
